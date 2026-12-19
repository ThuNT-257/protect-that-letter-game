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
        [SerializeField] private float knockbackImpulse = 6f;
        [SerializeField] private float knockbackDecay = 12f;
        #endregion

        #region Private Fields
        private Rigidbody2D rb;
        private SpriteRenderer spriteRenderer;
        private Collider2D col;

        private float currentSpeed;
        private float spawnTime;
        private float startX;
        private float defaultGravityScale;
        private Vector2 knockbackVelocity;

        private Transform targetTransform;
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

            if (obstacleData.obstacleType == ObstacleType.Normal)
            {
                knockbackVelocity = Vector2.zero;
                return;
            }

            Vector2 baseVel = Vector2.zero;

            switch (obstacleData.obstacleType)
            {
                case ObstacleType.Swaying:
                    float timeElapsed = Time.time - spawnTime;
                    float targetX = startX + Mathf.Sin(timeElapsed * obstacleData.swayFrequency) * obstacleData.swayAmplitude;
                    float velX = (targetX - rb.position.x) / Time.fixedDeltaTime;
                    baseVel = new Vector2(velX, -currentSpeed);
                    break;

                case ObstacleType.Tackle:
                    baseVel = targetTransform != null
                        ? ((Vector2)targetTransform.position - rb.position).normalized * obstacleData.tackleSpeed
                        : new Vector2(0f, -currentSpeed);
                    break;

                case ObstacleType.Boss:
                    baseVel = new Vector2(0f, -currentSpeed);
                    break;
            }

            knockbackVelocity = Vector2.MoveTowards(
                knockbackVelocity,
                Vector2.zero,
                knockbackDecay * Time.fixedDeltaTime
            );

            rb.linearVelocity = baseVel + knockbackVelocity;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (obstacleData == null || obstacleData.obstacleType == ObstacleType.Normal) return;
            if (collision.contactCount == 0) return;

            Vector2 normal = collision.GetContact(0).normal;
            knockbackVelocity = normal * knockbackImpulse;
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
            knockbackVelocity = Vector2.zero;

            gameObject.SetActive(true);
        }
        #endregion

        #region Private Methods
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
            targetTransform = null;
            knockbackVelocity = Vector2.zero;

            ObjectPool.Instance.ReturnToPool(gameObject);
        }
        #endregion
    }
}