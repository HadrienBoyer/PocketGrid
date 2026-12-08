using UnityEngine;

namespace TappyTale.Runtime.PocketGrid
{
    /// <summary>
    /// Procedural sweeping sword slash visual that works out of the box in both 2D retro
    /// and 3D dungeon modes without external mesh or sprite dependencies.
    /// </summary>
    public sealed class DungeonSwordSlashVfx : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private static Material sharedSlashMaterial;

        private float duration = 0.14f;
        private float elapsed;
        private float startAngle = -75f;
        private float endAngle = 75f;
        private Transform pivot;
        private MeshRenderer bladeRenderer;
        private MaterialPropertyBlock propBlock;
        private Color baseTint;

        public static void Spawn(Vector3 origin, Vector3 forward, bool is3D, Color? tint = null)
        {
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();

            var root = new GameObject("SwordSlashVfx");
            root.transform.position = origin + Vector3.up * (is3D ? 0.72f : 0.35f);
            root.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);

            var vfx = root.AddComponent<DungeonSwordSlashVfx>();
            vfx.Initialize(is3D, tint ?? (is3D ? new Color(1f, 0.92f, 0.52f) : new Color(0.95f, 0.98f, 1f)));
        }

        private void Initialize(bool is3D, Color tint)
        {
            baseTint = tint;
            duration = is3D ? 0.15f : 0.12f;
            propBlock = new MaterialPropertyBlock();

            var pivotGo = new GameObject("Pivot");
            pivotGo.transform.SetParent(transform, false);
            pivot = pivotGo.transform;
            pivot.localRotation = Quaternion.Euler(0f, startAngle, 0f);

            var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(blade.GetComponent<Collider>());
            blade.name = "BladeArc";
            blade.transform.SetParent(pivot, false);
            blade.transform.localPosition = new Vector3(0f, 0f, is3D ? 0.95f : 0.85f);
            blade.transform.localScale = is3D
                ? new Vector3(0.24f, 0.12f, 1.45f)
                : new Vector3(0.22f, 0.04f, 1.25f);

            bladeRenderer = blade.GetComponent<MeshRenderer>();
            if (bladeRenderer != null)
            {
                bladeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bladeRenderer.receiveShadows = false;
                bladeRenderer.sharedMaterial = GetSlashMaterial();
                ApplyColor(baseTint, is3D ? 2.2f : 1.2f);
            }

            // Secondary trailing glint for extra juice
            var trail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(trail.GetComponent<Collider>());
            trail.name = "BladeGlint";
            trail.transform.SetParent(pivot, false);
            trail.transform.localPosition = new Vector3(-0.18f, 0f, is3D ? 0.8f : 0.72f);
            trail.transform.localRotation = Quaternion.Euler(0f, -18f, 0f);
            trail.transform.localScale = is3D
                ? new Vector3(0.14f, 0.07f, 1.05f)
                : new Vector3(0.14f, 0.03f, 0.92f);

            var trailRenderer = trail.GetComponent<MeshRenderer>();
            if (trailRenderer != null)
            {
                trailRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trailRenderer.receiveShadows = false;
                trailRenderer.sharedMaterial = GetSlashMaterial();
                var trailBlock = new MaterialPropertyBlock();
                Color glintCol = Color.Lerp(baseTint, new Color(1f, 0.55f, 0.25f), 0.45f);
                trailBlock.SetColor(BaseColorId, glintCol);
                trailBlock.SetColor(ColorId, glintCol);
                trailBlock.SetColor(EmissionColorId, glintCol * 1.6f);
                trailRenderer.SetPropertyBlock(trailBlock);
            }
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            if (pivot != null)
            {
                pivot.localRotation = Quaternion.Euler(0f, Mathf.Lerp(startAngle, endAngle, eased), 0f);
                float scaleFade = Mathf.Lerp(1.1f, 0.35f, t * t);
                pivot.localScale = new Vector3(scaleFade, 1f, Mathf.Lerp(1.05f, 0.65f, t));
            }

            if (bladeRenderer != null)
            {
                Color c = Color.Lerp(baseTint, Color.white, 1f - eased);
                ApplyColor(c, Mathf.Lerp(2.4f, 0.2f, t));
            }

            if (elapsed >= duration)
            {
                Destroy(gameObject);
            }
        }

        private void ApplyColor(Color color, float emissionScale)
        {
            if (bladeRenderer == null) return;
            bladeRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor(BaseColorId, color);
            propBlock.SetColor(ColorId, color);
            propBlock.SetColor(EmissionColorId, color * emissionScale);
            bladeRenderer.SetPropertyBlock(propBlock);
        }

        private static Material GetSlashMaterial()
        {
            if (sharedSlashMaterial != null) return sharedSlashMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Standard");
            sharedSlashMaterial = new Material(shader) { name = "PocketGrid_SwordSlashMat" };
            return sharedSlashMaterial;
        }
    }
}
