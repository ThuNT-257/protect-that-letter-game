using System.Collections.Generic;
using UnityEngine;

namespace ProtectThatLetter.Managers
{
    [DisallowMultipleComponent]
    /// <summary>
    /// Prefab-based object pool for reusing instances without runtime instantiation spikes.
    /// </summary>
    public class ObjectPool : MonoBehaviour
    {
        #region Instance
        public static ObjectPool Instance { get; private set; }
        #endregion

        #region Private Fields
        private readonly Dictionary<GameObject, Queue<GameObject>> poolDictionary
            = new Dictionary<GameObject, Queue<GameObject>>();

        private readonly Dictionary<GameObject, GameObject> instanceToPrefabMap
            = new Dictionary<GameObject, GameObject>();

        private readonly HashSet<GameObject> availableInPool
            = new HashSet<GameObject>();
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
        #endregion

        #region Public Methods
        public GameObject GetPooledObject(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;

            if (!poolDictionary.TryGetValue(prefab, out Queue<GameObject> poolQueue))
            {
                poolQueue = new Queue<GameObject>();
                poolDictionary[prefab] = poolQueue;
            }

            GameObject objToUse = null;

            while (poolQueue.Count > 0)
            {
                GameObject candidate = poolQueue.Dequeue();
                if (candidate != null)
                {
                    availableInPool.Remove(candidate);
                    objToUse = candidate;
                    break;
                }
            }

            if (objToUse == null)
            {
                objToUse = Instantiate(prefab, transform);
                instanceToPrefabMap[objToUse] = prefab;
            }

            objToUse.transform.SetPositionAndRotation(position, rotation);
            objToUse.SetActive(true);

            return objToUse;
        }

        public void ReturnToPool(GameObject obj)
        {
            if (obj == null) return;

            obj.SetActive(false);

            if (availableInPool.Contains(obj)) return;

            if (instanceToPrefabMap.TryGetValue(obj, out GameObject prefab) &&
                poolDictionary.TryGetValue(prefab, out Queue<GameObject> poolQueue))
            {
                availableInPool.Add(obj);
                poolQueue.Enqueue(obj);
            }
        }

        public void Prewarm(GameObject prefab, int count)
        {
            if (prefab == null || count <= 0) return;

            if (!poolDictionary.TryGetValue(prefab, out Queue<GameObject> poolQueue))
            {
                poolQueue = new Queue<GameObject>();
                poolDictionary[prefab] = poolQueue;
            }

            for (int i = 0; i < count; i++)
            {
                GameObject instance = Instantiate(prefab, transform);
                instance.SetActive(false);
                instanceToPrefabMap[instance] = prefab;

                if (availableInPool.Add(instance))
                {
                    poolQueue.Enqueue(instance);
                }
            }
        }
        #endregion
    }
}