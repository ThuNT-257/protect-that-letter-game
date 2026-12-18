using ProtectThatLetter.Definitions;
using ProtectThatLetter.Managers;
using UnityEngine;

namespace ProtectThatLetter.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class Obstacle : MonoBehaviour
    {
        #region Serialized Fields
        [SerializeField] private ObstacleData obstacleData;
        [SerializeField] private float knockbackPauseDuration = 0.25f; 
        #endregion

        #region Private Fields
        private Rigidbody2D rb;
        private SpriteRenderer spriteRenderer;
        private Collider2D col;

        private float currentSpeed;
        private float spawnTime;
        private float startX;
        private float defaultGravityScale;
        private float knockbackTimer;

        private Transform targetTransform;
        private Vector2 moveDirection;
        private bool useDirectMove = false;
        #endregion

        #region Properties
        public ObstacleData Data => obstacleData;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            col = GetComponent<Collider2D>();

            defaultGravityScale = rb.gravityScale;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Discrete;
        }

        private void FixedUpdate()
        {
            if (obstacleData == null) return;

            CheckDespawnBounds();

            if (knockbackTimer > 0f)
            {
                knockbackTimer -= Time.fixedDeltaTime;
                return;
            }

            Vector2 vel = rb.linearVelocity;

            switch (obstacleData.obstacleType)
            {
                case ObstacleType.Normal:
                    if (useDirectMove)
                    {
                        vel = moveDirection * currentSpeed;
                    }
                    else
                    {
                        vel.y = -currentSpeed;
                    }
                    break;

                case ObstacleType.Swaying:
                    vel.y = -currentSpeed;
                    float timeElapsed = Time.time - spawnTime;
                    float targetX = startX + Mathf.Sin(timeElapsed * obstacleData.swayFrequency) * obstacleData.swayAmplitude;
                    vel.x = (targetX - rb.position.x) / Time.fixedDeltaTime;
                    break;

                case ObstacleType.Tackle:
                    if (targetTransform != null)
                    {
                        Vector2 dir = ((Vector2)targetTransform.position - rb.position).normalized;
                        vel = dir * obstacleData.tackleSpeed;
                    }
                    else
                    {
                        vel.y = -currentSpeed;
                    }
                    break;

                case ObstacleType.Boss:
                    vel.y = -currentSpeed;
                    break;
            }

            rb.linearVelocity = vel;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            knockbackTimer = knockbackPauseDuration;
        }
        #endregion

        #region Public Methods
        public void Initialize(ObstacleData data, Transform target = null)
        {
            obstacleData = data;
            targetTransform = target;

            if (obstacleData == null) return;

            if (spriteRenderer != null && obstacleData.obstacleSprite != null)
            {
                spriteRenderer.sprite = obstacleData.obstacleSprite;
            }

            if (col != null && obstacleData.physicsMaterial != null)
            {
                col.sharedMaterial = obstacleData.physicsMaterial;
            }

            currentSpeed = Random.Range(obstacleData.minFallSpeed, obstacleData.maxFallSpeed);
            startX = transform.position.x;
            spawnTime = Time.time;

            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.gravityScale = (obstacleData.obstacleType == ObstacleType.Tackle) ? 0f : defaultGravityScale;
            knockbackTimer = 0f;
            useDirectMove = false;

            if (data.obstacleType == ObstacleType.Normal)
            {
                InitializeNormalObstacleData();
            }

            gameObject.SetActive(true);
        }
        #endregion

        #region Private Methods
        private void InitializeNormalObstacleData()
        {
            float randomSpawnPos = Random.value;

            if (randomSpawnPos < 0.5f && targetTransform != null)
            {
                useDirectMove = true;
                moveDirection = ((Vector2)targetTransform.position - (Vector2)transform.position).normalized;
            }
            else
            {
                useDirectMove = false;
                moveDirection = Vector2.down;
            }
        }

        private void CheckDespawnBounds()
        {
            var boundsManager = ScreenBoundsManager.Instance;
            if (boundsManager == null) return;

            if (transform.position.y < boundsManager.DespawnBottomY ||
                Mathf.Abs(transform.position.x) > boundsManager.DespawnSideX)
            {
                RecycleToPool();
            }
        }

        private void RecycleToPool()
        {
            useDirectMove = false;
            targetTransform = null;
            knockbackTimer = 0f;

            ObjectPool.Instance.ReturnToPool(gameObject);
        }
        #endregion
    }
}