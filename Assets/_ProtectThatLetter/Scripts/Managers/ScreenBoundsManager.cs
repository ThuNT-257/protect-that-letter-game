using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProtectThatLetter.Managers
{
    [DisallowMultipleComponent]
    public class ScreenBoundsManager : MonoBehaviour
    {
        #region Instance
        private static ScreenBoundsManager instance;
        public static ScreenBoundsManager Instance => instance;

        public static ScreenBoundsManager EnsureInstance()
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<ScreenBoundsManager>();

                if (instance == null)
                {
                    GameObject go = new GameObject("[Auto-Created] ScreenBoundsManager");
                    instance = go.AddComponent<ScreenBoundsManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return instance;
        }
        #endregion

        #region Serialized Fields
        [Header("References")]
        [SerializeField] private Camera mainCamera;

        [Header("Bound Settings")]
        [SerializeField] private float spawnPadding = 2f;
        [SerializeField] private float despawnBuffer = 2.0f;
        #endregion

        #region Properties
        public float MinX { get; private set; }
        public float MaxX { get; private set; }
        public float ScreenTopY { get; private set; }
        public float DespawnBottomY { get; private set; }
        public float DespawnSideX { get; private set; }
        #endregion

        #region Events
        public event Action OnBoundsChanged;
        #endregion

        #region Private Fields
        private int lastScreenWidth;
        private int lastScreenHeight;
        private float lastOrthoSize;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            RefreshCameraAndBounds(invokeEvent: false);
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void Update()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            if (Screen.width != lastScreenWidth
                || Screen.height != lastScreenHeight
                || (mainCamera != null && mainCamera.orthographicSize != lastOrthoSize))
            {
                CalculateBounds();
                OnBoundsChanged?.Invoke();
            }
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }
        #endregion

        #region Private Methods
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            mainCamera = Camera.main;
            RefreshCameraAndBounds(invokeEvent: true);
        }

        private void RefreshCameraAndBounds(bool invokeEvent)
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            CalculateBounds();

            if (invokeEvent)
            {
                OnBoundsChanged?.Invoke();
            }
        }

        private void CalculateBounds()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null) return;

            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            lastOrthoSize = mainCamera.orthographicSize;

            if (mainCamera.orthographic)
            {
                float vertExtent = mainCamera.orthographicSize;
                float horizExtent = vertExtent * mainCamera.aspect;
                Vector3 camPos = mainCamera.transform.position;

                MinX = (camPos.x - horizExtent) + spawnPadding;
                MaxX = (camPos.x + horizExtent) - spawnPadding;
                ScreenTopY = camPos.y + vertExtent;

                DespawnBottomY = camPos.y - vertExtent - despawnBuffer;
                DespawnSideX = horizExtent + despawnBuffer;
            }
        }
        #endregion
    }
}