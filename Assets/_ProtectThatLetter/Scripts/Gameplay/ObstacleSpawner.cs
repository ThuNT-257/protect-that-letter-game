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
        [SerializeField] private float referenceWorldWidth = 10f;     // Reference width for pacing scaling
        [SerializeField] private float extraTopBuffer = 2.5f;         // Extra Y offset above screen top
        #endregion

        #region Private Fields
        private float minX, maxX, screenTopY;    // Cached spawn bounds
        private bool isSpawning = false;         // True while spawning is active
        private Coroutine spawnCoroutine;        // Reference to spawn loop
        private LevelConfig currentConfig;       // Level configuration
        private float dynamicSpawnInterval;      // Adjusted interval based on screen width

        // Active obstacles (fast lookup + cleanup)
        private readonly HashSet<GameObject> activeSpawnedObstacles = new HashSet<GameObject>();

        // Cache of prefab's Y offset (based on sprite/collider extents)
        private readonly Dictionary<GameObject, float> prefabHeightOffsetCache = new Dictionary<GameObject, float>();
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
            if (prefabHeightOffsetCache.TryGetValue(prefab, out float cachedOffset))
            {
                return screenTopY + cachedOffset + extraTopBuffer;
            }

            float objectHeightOffset = 0f;
            SpriteRenderer sr = prefab.GetComponentInChildren<SpriteRenderer>();
            Collider2D col = prefab.GetComponentInChildren<Collider2D>();

            if (sr != null)
            {
                objectHeightOffset = sr.bounds.extents.y;
            }
            else if (col != null)
            {
                objectHeightOffset = col.bounds.extents.y;
            }

            prefabHeightOffsetCache[prefab] = objectHeightOffset;
            return screenTopY + objectHeightOffset + extraTopBuffer;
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
        #endregion

        #region Coroutines
        private IEnumerator SpawnRoutine()
        {
            float elapsedTime = 0f;
            float levelDuration = currentConfig.duration > 0 ? currentConfig.duration : float.MaxValue;

            while (isSpawning && elapsedTime < levelDuration)
            {
                if (currentConfig.obstaclePrefabs == null || currentConfig.obstaclePrefabs.Length == 0) yield break;

                float interval = dynamicSpawnInterval > 0f ? dynamicSpawnInterval : currentConfig.spawnInterval;
                yield return new WaitForSeconds(interval);
                elapsedTime += interval;

                if (!isSpawning) yield break;

                int randomIndex = Random.Range(0, currentConfig.obstaclePrefabs.Length);
                GameObject prefabToSpawn = currentConfig.obstaclePrefabs[randomIndex];

                if (prefabToSpawn != null)
                {
                    float spawnY = GetSpawnYForPrefab(prefabToSpawn);
                    float randomX;
                    float roll = Random.value;

                    float midLeftBound = minX + (maxX - minX) * 0.25f;
                    float midRightBound = maxX - (maxX - minX) * 0.25f;

                    if (roll < 0.5f)
                    {
                        randomX = Random.Range(midLeftBound, midRightBound);  // 50% center
                    }
                    else if (roll < 0.75f)
                    {
                        randomX = Random.Range(minX, midLeftBound);            // 25% left
                    }
                    else
                    {
                        randomX = Random.Range(midRightBound, maxX);           // 25% right
                    }

                    Vector3 spawnPos = new Vector3(randomX, spawnY, 0f);
                    Quaternion randomRotation = Quaternion.Euler(0, 0, Random.Range(-45f, 45f));

                    GameObject spawnedObj = ObjectPool.Instance.GetPooledObject(prefabToSpawn, spawnPos, randomRotation);
                    RegisterAndInitializeObstacle(spawnedObj);
                }
            }

            isSpawning = false;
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