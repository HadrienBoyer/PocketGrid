using TappyTale.GameEditor.Data;
using UnityEngine;

namespace TappyTale.Runtime.PocketGrid
{
    /// <summary>
    /// Juicy 3D Dungeon Crawler camera for PocketGrid's 3D Remix cartridge.
    /// Follows the 3D Hero across the shared grid room with heavier multi-axis trauma screen shake,
    /// subtle impact FOV punch, and smooth look-ahead.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class DungeonCamera3D : MonoBehaviour
    {
        [SerializeField] private HotspotRuntimeSet activeHotspots;
        [SerializeField] private FeedbackEventChannel feedbackChannel;
        [SerializeField] private Vector3 offset = new Vector3(0f, 13.5f, -9.2f);
        [SerializeField] private float followSmoothTime = 0.14f;
        [SerializeField] private float lookAheadDistance = 1.25f;
        [SerializeField] private float shakeDecay = 3.2f;
        [SerializeField] private float maxShakeTranslation = 0.95f;
        [SerializeField] private float maxShakeRollDegrees = 3.5f;
        [SerializeField] private float fovPunchDegrees = 3.2f;

        private Camera cam;
        private Transform target;
        private Vector3 velocity;
        private float baseFov = 46f;
        private float trauma;

        public void ConfigureReferences(HotspotRuntimeSet set, FeedbackEventChannel feedback)
        {
            Unsubscribe();
            activeHotspots = set;
            feedbackChannel = feedback;
            if (isActiveAndEnabled) Subscribe();
        }

        private void Awake()
        {
            cam = GetComponent<Camera>();
            baseFov = cam.fieldOfView;
        }

        private void OnEnable()
        {
            if (cam == null) cam = GetComponent<Camera>();
            Subscribe();
            RefreshTarget();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Subscribe()
        {
            if (!Application.IsPlaying(gameObject)) return;
            if (activeHotspots != null) activeHotspots.Changed += RefreshTarget;
            if (feedbackChannel != null) feedbackChannel.CameraShakeRequested += HandleShake;
        }

        private void Unsubscribe()
        {
            if (activeHotspots != null) activeHotspots.Changed -= RefreshTarget;
            if (feedbackChannel != null) feedbackChannel.CameraShakeRequested -= HandleShake;
        }

        private void RefreshTarget()
        {
            if (activeHotspots == null) return;
            HotspotRuntimeBinding player = activeHotspots.FindFirstOfKind(HotspotKind.Player);
            target = player != null ? player.transform : null;
        }

        private void HandleShake(float intensity)
        {
            trauma = Mathf.Clamp01(trauma + intensity * 1.45f);
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                RefreshTarget();
                if (target == null) return;
            }

            Vector3 aim = target.position + Vector3.up * 0.65f;
            Vector3 desired = target.position + target.forward * lookAheadDistance + offset;
            Vector3 smoothPos = Vector3.SmoothDamp(transform.position, desired, ref velocity, followSmoothTime);

            float roll = 0f;
            if (trauma > 0.001f)
            {
                float power = trauma * trauma;
                float t = Time.unscaledTime * 38f;
                float sx = (Mathf.PerlinNoise(t, 0.7f) - 0.5f) * 2f * maxShakeTranslation * power;
                float sy = (Mathf.PerlinNoise(2.3f, t) - 0.5f) * 2f * maxShakeTranslation * 0.75f * power;
                float sz = (Mathf.PerlinNoise(t, 4.9f) - 0.5f) * 2f * maxShakeTranslation * 0.6f * power;
                smoothPos += new Vector3(sx, sy, sz);
                roll = (Mathf.PerlinNoise(9.1f, t) - 0.5f) * 2f * maxShakeRollDegrees * power;

                if (cam != null && !cam.orthographic)
                {
                    cam.fieldOfView = baseFov - fovPunchDegrees * power;
                }
                trauma = Mathf.MoveTowards(trauma, 0f, shakeDecay * Time.unscaledDeltaTime);
            }
            else if (cam != null && !cam.orthographic && Mathf.Abs(cam.fieldOfView - baseFov) > 0.01f)
            {
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFov, 12f * Time.deltaTime);
            }

            transform.position = smoothPos;
            transform.LookAt(aim);
            if (Mathf.Abs(roll) > 0.01f)
            {
                transform.Rotate(0f, 0f, roll, Space.Self);
            }
        }
    }
}
