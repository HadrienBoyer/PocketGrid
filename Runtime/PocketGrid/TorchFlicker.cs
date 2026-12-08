using UnityEngine;

namespace TappyTale.Runtime.PocketGrid
{
    /// <summary>
    /// Subtle warm flame flicker for 3D dungeon torches and braziers.
    /// </summary>
    public sealed class TorchFlicker : MonoBehaviour
    {
        [SerializeField] private Light pointLight;
        [SerializeField] private Transform flameVisual;
        [SerializeField] private float baseIntensity = 4.5f;
        [SerializeField] private float flickerAmplitude = 1.1f;
        [SerializeField] private float flickerSpeed = 9.5f;

        private float seed;
        private Vector3 baseScale = Vector3.one;

        private void Awake()
        {
            seed = Random.Range(0f, 100f);
            if (pointLight == null) pointLight = GetComponentInChildren<Light>();
            if (pointLight != null) baseIntensity = pointLight.intensity;
            if (flameVisual != null) baseScale = flameVisual.localScale;
        }

        public void Configure(Light lightSource, Transform flame)
        {
            pointLight = lightSource;
            flameVisual = flame;
            if (pointLight != null) baseIntensity = pointLight.intensity;
            if (flameVisual != null) baseScale = flameVisual.localScale;
        }

        private void Update()
        {
            float n = Mathf.PerlinNoise(seed, Time.time * flickerSpeed);
            if (pointLight != null)
            {
                pointLight.intensity = baseIntensity + (n - 0.5f) * 2f * flickerAmplitude;
            }
            if (flameVisual != null)
            {
                float s = 0.88f + n * 0.28f;
                flameVisual.localScale = new Vector3(baseScale.x * s, baseScale.y * (0.85f + n * 0.35f), baseScale.z * s);
            }
        }
    }
}
