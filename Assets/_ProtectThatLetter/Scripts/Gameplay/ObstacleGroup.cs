using System.Collections.Generic;
using ProtectThatLetter.Managers;
using UnityEngine;

namespace ProtectThatLetter.Gameplay
{
    [DisallowMultipleComponent]
    //This class is used for initilizing and settings for group of obstacles moving normally
    public class ObstacleGroup : MonoBehaviour
    {
        private struct ChildSnapshot
        {
            public Transform child;
            public Vector3 localPos;
            public Quaternion localRot;
            public Vector3 localScale;
            public Rigidbody2D rb;
        }

        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private float fallbackDespawnY = -10f;

        private readonly List<ChildSnapshot> childSnapshots = new List<ChildSnapshot>();
        private bool isMoving = false;

        private void Awake()
        {
            CacheChildren();
        }

        //Used for copying the first state of the group, for reset process later
        private void CacheChildren()
        {
            childSnapshots.Clear();

            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                childSnapshots.Add(new ChildSnapshot
                {
                    child = child,
                    localPos = child.localPosition,
                    localRot = child.localRotation,
                    localScale = child.localScale,
                    rb = child.GetComponent<Rigidbody2D>()
                });
            }
        }

        //reset the form of group based on first state info
        private void ResetFormation()
        {
            for (int i = 0; i < childSnapshots.Count; i++)
            {
                ChildSnapshot snap = childSnapshots[i];
                if (snap.child == null) continue;

                if (snap.child.parent != transform)
                {
                    snap.child.SetParent(transform, false);
                }

                snap.child.localPosition = snap.localPos;
                snap.child.localRotation = snap.localRot;
                snap.child.localScale = snap.localScale;

                if (snap.rb != null)
                {
                    snap.rb.linearVelocity = Vector2.zero;
                    snap.rb.angularVelocity = 0f;
                }

                if (!snap.child.gameObject.activeSelf)
                {
                    snap.child.gameObject.SetActive(true);
                }
            }
        }

        private void Update()
        {
            if (!isMoving) return;

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
            {
                return;
            }

            transform.Translate(Vector3.down * moveSpeed * Time.deltaTime);

            float despawnY = ScreenBoundsManager.Instance != null
                ? ScreenBoundsManager.Instance.DespawnBottomY
                : fallbackDespawnY;

            bool hasActiveChildAboveDespawn = false;
            bool hasAnyChild = false;

            for (int i = 0; i < childSnapshots.Count; i++)
            {
                Transform child = childSnapshots[i].child;
                if (child == null) continue;

                hasAnyChild = true;
                if (child.gameObject.activeInHierarchy && child.position.y >= despawnY)
                {
                    hasActiveChildAboveDespawn = true;
                    break;
                }
            }

            if (!hasAnyChild || !hasActiveChildAboveDespawn)
            {
                RecycleToPool();
            }
        }

        public void InitGroup(float speed)
        {
            moveSpeed = speed;
            ResetFormation();
            isMoving = true;
        }

        private void OnDisable()
        {
            isMoving = false;
        }

        private void RecycleToPool()
        {
            isMoving = false;
            ObjectPool.Instance.ReturnToPool(gameObject);
        }
    }
}