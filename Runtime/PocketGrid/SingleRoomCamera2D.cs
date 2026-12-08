using TappyTale.GameEditor.Data;
using UnityEngine;

namespace TappyTale.Runtime.PocketGrid
{
    /// <summary>
    /// Pure Orthographic Top-Down camera that frames an entire single-screen dungeon room
    /// cleanly (classic Zelda / PICO-8 style) with crisp trauma-based micro screen shake.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class SingleRoomCamera2D : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private FeedbackEventChannel feedbackChannel;
        [SerializeField] private float paddingCells = 0.85f;
        [SerializeField] private float cameraHeight = 16f;
        [SerializeField] private float shakeDecay = 5.5f;
        [SerializeField] private float maxShakeOffset = 0.45f;

        private Camera cam;
        private Vector3 basePosition;
        private float trauma;

        public void ConfigureReferences(GameManager manager, FeedbackEventChannel feedback)
        {
            Unsubscribe();
            gameManager = manager;
            feedbackChannel = feedback;
            if (isActiveAndEnabled) Subscribe();
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private void OnEnable()
        {
            if (cam == null) cam = GetComponent<Camera>();
            Subscribe();
            if (gameManager != null && gameManager.CurrentLevel != null)
            {
                FrameLevel(gameManager.CurrentLevel);
            }
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Subscribe()
        {
            if (!Application.IsPlaying(gameObject)) return;
            if (gameManager != null) gameManager.LevelLoaded += FrameLevel;
            if (feedbackChannel != null) feedbackChannel.CameraShakeRequested += HandleShake;
        }

        private void Unsubscribe()
        {
            if (gameManager != null) gameManager.LevelLoaded -= FrameLevel;
            if (feedbackChannel != null) feedbackChannel.CameraShakeRequested -= HandleShake;
        }

        public void FrameLevel(LevelDefinition level)
        {
            if (level == null || cam == null) return;

            float width = (level.columns + paddingCells * 2f) * level.cellSize;
            float height = (level.rows + paddingCells * 2f) * level.cellSize;
            Vector3 center = level.origin + new Vector3(
                (level.columns - 1) * level.cellSize * 0.5f,
                0f,
                (level.rows - 1) * level.cellSize * 0.5f);

            basePosition = new Vector3(center.x, center.y + cameraHeight, center.z);
            transform.position = basePosition;
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            float aspect = Mathf.Max(0.5f, cam.aspect);
            float halfH = height * 0.5f;
            float halfW = (width * 0.5f) / aspect;
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max(halfH, halfW);
        }

        private void HandleShake(float intensity)
        {
            trauma = Mathf.Clamp01(trauma + intensity * 1.15f);
        }

        private void LateUpdate()
        {
            if (trauma > 0.001f)
            {
                float shake = trauma * trauma * maxShakeOffset;
                float ox = (Mathf.PerlinNoise(Time.unscaledTime * 55f, 1.3f) - 0.5f) * 2f * shake;
                float oz = (Mathf.PerlinNoise(7.1f, Time.unscaledTime * 55f) - 0.5f) * 2f * shake;
                transform.position = basePosition + new Vector3(ox, 0f, oz);
                trauma = Mathf.MoveTowards(trauma, 0f, shakeDecay * Time.unscaledDeltaTime);
            }
            else if ((transform.position - basePosition).sqrMagnitude > 0.0001f)
            {
                transform.position = basePosition;
            }
        }
    }
}
