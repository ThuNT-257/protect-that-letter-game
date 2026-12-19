using System.Collections;
using System.Collections.Generic;
using ProtectThatLetter.Definitions;
using ProtectThatLetter.Managers;
using UnityEngine;

namespace ProtectThatLetter.Gameplay
{
    /// <summary>
    /// Manages obstacle spawning logic, screen bounds calculation, and wave pacing.
    /// </summary>
    [DisallowMultipleComponent]
    public class ObstacleSpawner : MonoBehaviour
    {
        public static ObstacleSpawner Instance { get; private set; }

        #region Serialized Fields
        [Header("References")]
        [SerializeField] private Transform targetTransform; // Target for aiming obstacles

        [Header("Settings")]
        [SerializeField] private float referenceWorldWidth = 10f;
        [SerializeField] private float extraTopBuffer = 0.5f;
        [SerializeField] private float minSpawnSpacing = 2.0f;
        [SerializeField] private float birdTargetJitterX = 0.35f;
        #endregion

        #region Private Fields
        private float minX, maxX, screenTopY;    // Cached spawn bounds
        private bool isSpawning = false;         // True while spawning is active
        private Coroutine spawnCoroutine;        // Reference to spawn loop
        private LevelConfig currentConfig;       // Level configuration
        private float dynamicSpawnInterval;      // Adjusted interval based on screen width

        private struct VerticalExtents
        {
            public float bottomOffset;
            public float topOffset;
        }

        // Active obstacles (fast lookup + cleanup)
        private readonly HashSet<GameObject> activeSpawnedObstacles = new HashSet<GameObject>();

        // Cache of prefab's vertical extents from pivot
        private readonly Dictionary<GameObject, VerticalExtents> prefabVerticalCache = new Dictionary<GameObject, VerticalExtents>();
        #endregion

        #region Properties
        public int ActiveObstacleCount
        {
            get
            {
                activeSpawnedObstacles.RemoveWhere(obj => obj == null || !obj.activeInHierarchy);
                return activeSpawnedObstacles.Count;
            }
        }
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        private void OnEnable()
        {
            if (ScreenBoundsManager.Instance != null)
            {
                ScreenBoundsManager.Instance.OnBoundsChanged += HandleBoundsChanged;
            }
        }

        private void Start()
        {
            UpdateSpawnBoundsFromManager();
        }

        private void OnDisable()
        {
            if (ScreenBoundsManager.Instance != null)
            {
                ScreenBoundsManager.Instance.OnBoundsChanged -= HandleBoundsChanged;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
        #endregion

        #region Public Methods
        public void StartLevel(LevelConfig config)
        {
            currentConfig = config;
            isSpawning = true;

            UpdateSpawnBoundsFromManager();

            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
            }

            if (currentConfig.spawnType == LevelSpawnType.StaticGroup)
            {
                SpawnStaticGroup();
            }
            else
            {
                spawnCoroutine = StartCoroutine(SpawnRoutine());
            }
        }

        public void StopSpawning()
        {
            isSpawning = false;
            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
                spawnCoroutine = null;
            }
        }

        public void ResetSpawner()
        {
            StopSpawning();
            ClearAllActiveObstacles();
        }

        public HashSet<GameObject> GetActiveObstacles()
        {
            activeSpawnedObstacles.RemoveWhere(obj => obj == null || !obj.activeInHierarchy);
            return activeSpawnedObstacles;
        }

        public void ClearAllActiveObstacles()
        {
            StopSpawning();

            List<GameObject> activeList = new List<GameObject>(activeSpawnedObstacles);
            foreach (var obstacle in activeList)
            {
                if (obstacle != null && obstacle.activeSelf)
                {
                    ObjectPool.Instance.ReturnToPool(obstacle);
                }
            }
            activeSpawnedObstacles.Clear();
        }
        #endregion

        #region Private Methods
        /// <summary>
        /// Pulls fresh screen bounds directly from the centralized ScreenBoundsManager.
        /// </summary>
        private void UpdateSpawnBoundsFromManager()
        {
            var boundsManager = ScreenBoundsManager.Instance;
            if (boundsManager == null) return;

            minX = boundsManager.MinX;
            maxX = boundsManager.MaxX;
            screenTopY = boundsManager.ScreenTopY;

            float currentWorldWidth = maxX - minX;
            if (currentConfig != null && referenceWorldWidth > 0f)
            {
                float widthRatio = currentWorldWidth / referenceWorldWidth;
                float intervalMultiplier = Mathf.Clamp(1f / widthRatio, 0.5f, 2.0f);
                dynamicSpawnInterval = currentConfig.spawnInterval * intervalMultiplier;
            }
            else if (currentConfig != null)
            {
                dynamicSpawnInterval = currentConfig.spawnInterval;
            }
        }

        private void HandleBoundsChanged()
        {
            UpdateSpawnBoundsFromManager();
        }

        private float GetSpawnYForPrefab(GameObject prefab)
        {
            VerticalExtents extents = GetPrefabVerticalExtents(prefab);
            return screenTopY + extraTopBuffer + extents.bottomOffset;
        }

        private void SpawnStaticGroup()
        {
            if (currentConfig == null || currentConfig.staticGroupPrefab == null) return;

            float spawnY = GetSpawnYForPrefab(currentConfig.staticGroupPrefab);
            Vector3 spawnPos = new Vector3(0f, spawnY, 0f);

            GameObject spawnedObj = ObjectPool.Instance.GetPooledObject(
                currentConfig.staticGroupPrefab, spawnPos, Quaternion.identity);

            if (spawnedObj == null) return;

            activeSpawnedObstacles.Add(spawnedObj);

            ObstacleGroup groupComponent = spawnedObj.GetComponent<ObstacleGroup>();
            if (groupComponent != null)
            {
                groupComponent.InitGroup(2f);
            }
        }

        private void RegisterAndInitializeObstacle(GameObject spawnedObj)
        {
            if (spawnedObj == null) return;

            activeSpawnedObstacles.Add(spawnedObj);

            Obstacle obstacleComponent = spawnedObj.GetComponent<Obstacle>();
            if (obstacleComponent != null)
            {
                obstacleComponent.Initialize(obstacleComponent.Data, targetTransform);
            }
        }

        private VerticalExtents GetPrefabVerticalExtents(GameObject prefab)
        {
            if (prefabVerticalCache.TryGetValue(prefab, out VerticalExtents cached))
            {
                return cached;
            }

            bool hasBounds = false;
            float minY = 0f;
            float maxY = 0f;

            var renderers = prefab.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].sprite == null) continue;
                Bounds b = renderers[i].bounds;
                if (!hasBounds)
                {
                    minY = b.min.y;
                    maxY = b.max.y;
                    hasBounds = true;
                }
                else
                {
                    if (b.min.y < minY) minY = b.min.y;
                    if (b.max.y > maxY) maxY = b.max.y;
                }
            }

            var colliders = prefab.GetComponentsInChildren<Collider2D>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Bounds b = colliders[i].bounds;
                if (!hasBounds)
                {
                    minY = b.min.y;
                    maxY = b.max.y;
                    hasBounds = true;
                }
                else
                {
                    if (b.min.y < minY) minY = b.min.y;
                    if (b.max.y > maxY) maxY = b.max.y;
                }
            }

            float pivotY = prefab.transform.position.y;
            VerticalExtents extents = hasBounds
                ? new VerticalExtents
                {
                    bottomOffset = Mathf.Max(0f, pivotY - minY),
                    topOffset = Mathf.Max(0f, maxY - pivotY)
                }
                : new VerticalExtents { bottomOffset = 0.5f, topOffset = 0.5f };

            prefabVerticalCache[prefab] = extents;
            return extents;
        }

        /// <summary>
        /// Returns true if any active obstacle is still too close to or above the spawn zone.
        /// </summary>
        private bool HasObstacleBlockingSpawnZone(float desiredSpawnY)
        {
            activeSpawnedObstacles.RemoveWhere(obj => obj == null || !obj.activeInHierarchy);

            foreach (GameObject obj in activeSpawnedObstacles)
            {
                if (obj.transform.position.y > desiredSpawnY - minSpawnSpacing)
                {
                    return true;
                }
            }

            return false;
        }
        #endregion

        #region Coroutines
        private IEnumerator SpawnRoutine()
        {
            if (currentConfig == null || currentConfig.obstaclePrefabs == null || currentConfig.obstaclePrefabs.Length == 0)
            {
                isSpawning = false;
                yield break;
            }

            float elapsedTime = 0f;
            float levelDuration = currentConfig.duration > 0 ? currentConfig.duration : float.MaxValue;

            while (isSpawning && elapsedTime < levelDuration)
            {
                float interval = dynamicSpawnInterval > 0f ? dynamicSpawnInterval : currentConfig.spawnInterval;
                yield return new WaitForSeconds(interval);
                elapsedTime += interval;

                if (!isSpawning) yield break;

                int randomIndex = Random.Range(0, currentConfig.obstaclePrefabs.Length);
                GameObject prefabToSpawn = currentConfig.obstaclePrefabs[randomIndex];

                if (prefabToSpawn != null)
                {
                    float spawnY = GetSpawnYForPrefab(prefabToSpawn);

                    // Wait if an active obstacle hasn't moved far enough down from the top spawn zone
                    while (isSpawning && HasObstacleBlockingSpawnZone(spawnY))
                    {
                        yield return null;
                    }

                    if (!isSpawning) yield break;

                    float randomX = PickSpawnX(prefabToSpawn);

                    Vector3 spawnPos = new Vector3(randomX, spawnY, 0f);
                    Quaternion randomRotation = Quaternion.Euler(0, 0, Random.Range(-45f, 45f));

                    GameObject spawnedObj = ObjectPool.Instance.GetPooledObject(prefabToSpawn, spawnPos, randomRotation);
                    RegisterAndInitializeObstacle(spawnedObj);
                }
            }

            isSpawning = false;
        }

        private float PickSpawnX(GameObject prefab)
        {
            bool isNormal = prefab.TryGetComponent<Obstacle>(out var obs)
                            && obs.Data != null
                            && obs.Data.obstacleType == ObstacleType.Normal;

            if (isNormal && targetTransform != null && Random.value < 0.5f)
            {
                float targetX = targetTransform.position.x + Random.Range(-birdTargetJitterX, birdTargetJitterX);
                return Mathf.Clamp(targetX, minX, maxX);
            }

            float roll = Random.value;
            float midLeftBound = minX + (maxX - minX) * 0.25f;
            float midRightBound = maxX - (maxX - minX) * 0.25f;

            if (roll < 0.5f)
                return Random.Range(midLeftBound, midRightBound);
            if (roll < 0.75f)
                return Random.Range(minX, midLeftBound);
            return Random.Range(midRightBound, maxX);
        }
        #endregion
    }
}

#region Configuration Classes
public enum LevelSpawnType
{
    DynamicLoop,
    StaticGroup
}

[System.Serializable]
public class LevelConfig
{
    public string levelName = "Level 0";
    public LevelSpawnType spawnType = LevelSpawnType.DynamicLoop;
    public float duration = 10f;

    public GameObject staticGroupPrefab;

    public float spawnInterval = 0.8f;
    public GameObject[] obstaclePrefabs;
}
#endregion