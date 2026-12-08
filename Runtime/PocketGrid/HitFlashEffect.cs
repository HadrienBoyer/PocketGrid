using UnityEngine;

namespace TappyTale.Runtime.PocketGrid
{
    /// <summary>
    /// Lightweight MaterialPropertyBlock white hit-flash and retro invulnerability blink
    /// for both 2D pixel quads and 3D dungeon meshes.
    /// </summary>
    public sealed class HitFlashEffect : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private MeshRenderer[] renderers;
        private MaterialPropertyBlock block;
        private float flashTimer;
        private float blinkTimer;
        private Color flashColor = Color.white;

        private void Awake()
        {
            CacheRenderers();
        }

        private void CacheRenderers()
        {
            renderers = GetComponentsInChildren<MeshRenderer>(true);
            block ??= new MaterialPropertyBlock();
        }

        public void TriggerFlash(float duration = 0.11f, Color? color = null)
        {
            if (renderers == null || renderers.Length == 0) CacheRenderers();
            flashColor = color ?? Color.white;
            flashTimer = Mathf.Max(flashTimer, duration);
            ApplyFlash(true);
        }

        public void TriggerInvulnerabilityBlink(float duration = 0.75f)
        {
            if (renderers == null || renderers.Length == 0) CacheRenderers();
            blinkTimer = Mathf.Max(blinkTimer, duration);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                if (flashTimer <= 0f)
                {
                    ApplyFlash(false);
                }
            }

            if (blinkTimer > 0f)
            {
                blinkTimer -= dt;
                bool visible = blinkTimer <= 0f || ((int)(blinkTimer * 22f) % 2 == 0);
                SetRenderersVisible(visible);
            }
        }

        private void ApplyFlash(bool active)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer r = renderers[i];
                if (r == null) continue;
                if (active)
                {
                    r.GetPropertyBlock(block);
                    block.SetColor(BaseColorId, flashColor);
                    block.SetColor(ColorId, flashColor);
                    block.SetColor(EmissionColorId, flashColor * 1.4f);
                    r.SetPropertyBlock(block);
                }
                else
                {
                    r.SetPropertyBlock(null);
                }
            }
        }

        private void SetRenderersVisible(bool visible)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null) renderers[i].enabled = visible;
            }
        }
    }
}
