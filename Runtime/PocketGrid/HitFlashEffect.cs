using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketGrid.Runtime
{
    /// <summary>
    /// Lightweight MaterialPropertyBlock white hit-flash, retro invulnerability blink,
    /// AND character Hit Outline pulse for both 2D pixel quads and 3D dungeon meshes.
    /// </summary>
    [Icon("Packages/com.tappytale.pocketgrid/Editor/Studio/Icons/Feedback.png")]
    public sealed class HitFlashEffect : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int CullId = Shader.PropertyToID("_Cull");

        private MeshRenderer[] renderers;
        private MaterialPropertyBlock block;
        private float flashTimer;
        private float blinkTimer;
        private Color flashColor = Color.white;

        // Character Hit Outline Effect
        private readonly List<MeshRenderer> outlineShells = new List<MeshRenderer>(4);
        private Material outlineMaterial;
        private float outlineTimer;
        private float outlineDuration = 0.18f;
        private float outlineThickness = 0.09f;
        private Color outlineColor = new Color(1f, 0.90f, 0.30f, 1f);

        private void Awake()
        {
            CacheRenderers();
        }

        private void OnDestroy()
        {
            if (outlineMaterial != null)
            {
                Destroy(outlineMaterial);
                outlineMaterial = null;
            }
        }

        private void CacheRenderers()
        {
            var all = GetComponentsInChildren<MeshRenderer>(true);
            var filtered = new List<MeshRenderer>(all.Length);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && !all[i].name.StartsWith("__PG_Outline_"))
                    filtered.Add(all[i]);
            }
            renderers = filtered.ToArray();
            block ??= new MaterialPropertyBlock();
        }

        public void TriggerFlash(float duration = 0.11f, Color? color = null)
        {
            if (renderers == null || renderers.Length == 0) CacheRenderers();
            flashColor = color ?? Color.white;
            flashTimer = Mathf.Max(flashTimer, duration);
            ApplyFlash(true);
        }

        public void TriggerHitOutline(float duration = 0.18f, Color? color = null, float thickness = 0.09f)
        {
            if (renderers == null || renderers.Length == 0) CacheRenderers();
            outlineColor = color ?? new Color(1f, 0.90f, 0.30f, 1f);
            outlineThickness = Mathf.Clamp(thickness, 0.02f, 0.30f);
            outlineDuration = Mathf.Max(0.05f, duration);
            outlineTimer = Mathf.Max(outlineTimer, outlineDuration);
            EnsureOutlineShells();
            UpdateOutlineShells(1f);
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

            if (outlineTimer > 0f)
            {
                outlineTimer -= dt;
                if (outlineTimer <= 0f)
                {
                    SetOutlineShellsVisible(false);
                }
                else
                {
                    float norm = Mathf.Clamp01(outlineTimer / Mathf.Max(0.01f, outlineDuration));
                    UpdateOutlineShells(norm);
                }
            }

            if (blinkTimer > 0f)
            {
                blinkTimer -= dt;
                bool visible = blinkTimer <= 0f || ((int)(blinkTimer * 22f) % 2 == 0);
                SetRenderersVisible(visible);
            }
        }

        private void EnsureOutlineShells()
        {
            if (outlineShells.Count > 0 || renderers == null || renderers.Length == 0) return;

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Unlit/Color")
                ?? Shader.Find("Sprites/Default");
            if (shader == null) return;

            outlineMaterial = new Material(shader) { name = "PG_HitOutline_Mat" };
            outlineMaterial.SetColor(BaseColorId, outlineColor);
            outlineMaterial.SetColor(ColorId, outlineColor);
            if (outlineMaterial.HasProperty(CullId))
                outlineMaterial.SetFloat(CullId, (float)CullMode.Front);

            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer src = renderers[i];
                if (src == null) continue;
                MeshFilter mf = src.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;

                var shellGo = new GameObject("__PG_Outline_" + src.name);
                shellGo.transform.SetParent(src.transform, false);
                shellGo.transform.localPosition = Vector3.zero;
                shellGo.transform.localRotation = Quaternion.identity;

                var shellFilter = shellGo.AddComponent<MeshFilter>();
                shellFilter.sharedMesh = mf.sharedMesh;

                var shellRenderer = shellGo.AddComponent<MeshRenderer>();
                shellRenderer.sharedMaterial = outlineMaterial;
                shellRenderer.shadowCastingMode = ShadowCastingMode.Off;
                shellRenderer.receiveShadows = false;
                shellRenderer.enabled = false;
                outlineShells.Add(shellRenderer);
            }
        }

        private void UpdateOutlineShells(float strength01)
        {
            if (outlineMaterial != null)
            {
                Color c = Color.Lerp(outlineColor, Color.white, strength01 * 0.35f);
                outlineMaterial.SetColor(BaseColorId, c);
                outlineMaterial.SetColor(ColorId, c);
            }

            float scaleBoost = 1f + outlineThickness * (0.65f + 0.55f * strength01);
            for (int i = 0; i < outlineShells.Count; i++)
            {
                MeshRenderer shell = outlineShells[i];
                if (shell == null) continue;
                shell.enabled = true;
                shell.transform.localScale = Vector3.one * scaleBoost;
            }
        }

        private void SetOutlineShellsVisible(bool visible)
        {
            for (int i = 0; i < outlineShells.Count; i++)
            {
                if (outlineShells[i] != null) outlineShells[i].enabled = visible;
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
