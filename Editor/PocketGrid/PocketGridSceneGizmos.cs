#if UNITY_EDITOR
using PocketGrid.Data;
using PocketGrid.Runtime;
using UnityEditor;
using UnityEngine;

namespace PocketGrid.Editor
{
    /// <summary>
    /// Instant visual recognition in Unity's Scene View and Hierarchy Window:
    /// draws color-coded Gizmos & Studio Icons for every PocketGrid component
    /// (GameManager, HotspotRuntimeBinding, HotspotTriggerSensor, TransformPunch)
    /// and displays crisp 16x16 type icons in the Hierarchy!
    /// </summary>
    [InitializeOnLoad]
    public static class PocketGridSceneGizmos
    {
        private const string IconBase = "Packages/com.tappytale.pocketgrid/Editor/Studio/Icons/";
        private const string GizmoBase = "Packages/com.tappytale.pocketgrid/Editor/Studio/Gizmos/";

        static PocketGridSceneGizmos()
        {
#if UNITY_6000_3_OR_NEWER
            EditorApplication.hierarchyWindowItemByEntityIdOnGUI += OnHierarchyItemByEntityIdGUI;
#else
            EditorApplication.hierarchyWindowItemOnGUI += OnHierarchyItemGUI;
#endif
        }

        // =========================================================================
        // HIERARCHY WINDOW INSTANT ICONS
        // =========================================================================

#if UNITY_6000_3_OR_NEWER
        private static void OnHierarchyItemByEntityIdGUI(EntityId entityId, Rect selectionRect)
        {
            var obj = EditorUtility.EntityIdToObject(entityId) as GameObject;
            DrawHierarchyIcon(obj, selectionRect);
        }
#else
        private static void OnHierarchyItemGUI(int instanceID, Rect selectionRect)
        {
            var obj = EditorUtility.InstanceIDToObject(instanceID) as GameObject;
            DrawHierarchyIcon(obj, selectionRect);
        }
#endif

        private static void DrawHierarchyIcon(GameObject obj, Rect selectionRect)
        {
            if (obj == null) return;

            Texture icon = null;
            Color tint = Color.white;

            if (obj.TryGetComponent<GameManager>(out var gm))
            {
                icon = StudioBrand.Icon("GameDatabase");
                tint = gm.PresentationMode == PresentationMode.Default3D
                    ? PocketGridInspectorUI.AccentMandarin
                    : PocketGridInspectorUI.AccentEmerald;
            }
            else if (obj.TryGetComponent<HotspotRuntimeBinding>(out var binding))
            {
                if (binding.Definition != null)
                {
                    icon = HotspotEditorStyle.Icon(binding.Definition);
                    tint = PocketGridVocabulary.KindAccent(binding.Definition.Kind);
                }
                else
                {
                    icon = StudioBrand.Icon("HotspotRuntimeSet");
                    tint = PocketGridInspectorUI.AccentGold;
                }
            }
            else if (obj.TryGetComponent<HotspotTriggerSensor>(out _))
            {
                icon = StudioBrand.LoadGizmo("TriggerRange");
                tint = PocketGridInspectorUI.AccentCyan;
            }
            else if (obj.TryGetComponent<DungeonCamera3D>(out _) || obj.TryGetComponent<SingleRoomCamera2D>(out _))
            {
                icon = StudioBrand.LoadGizmo("Frame");
                tint = PocketGridInspectorUI.AccentSky;
            }
            else if (obj.TryGetComponent<TransformPunch>(out _))
            {
                icon = StudioBrand.Icon("FeedbackCueSO");
                tint = PocketGridInspectorUI.AccentPurple;
            }

            if (icon == null) return;

            Rect iconRect = new Rect(selectionRect.xMax - 20f, selectionRect.y + 1f, 15f, 15f);
            Color prev = GUI.color;
            GUI.color = Color.Lerp(Color.white, tint, 0.35f);
            GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit);
            GUI.color = prev;
        }

        // =========================================================================
        // SCENE VIEW GIZMOS ([DrawGizmo])
        // =========================================================================

        [DrawGizmo(GizmoType.NonSelected | GizmoType.Selected | GizmoType.Pickable)]
        private static void DrawGameManagerGizmo(GameManager gm, GizmoType gizmoType)
        {
            if (gm == null) return;
            Vector3 origin = gm.transform.position;
            Gizmos.DrawIcon(origin + Vector3.up * 1.4f, GizmoBase + "Origin.png", true);

            LevelDefinition level = gm.CurrentLevel ?? (gm.Database != null && gm.Database.levels.Count > 0 ? gm.Database.levels[0] : null);
            if (level != null)
            {
                float w = level.columns * level.cellSize;
                float h = level.rows * level.cellSize;
                Vector3 center = origin + new Vector3((w - level.cellSize) * 0.5f, 0.04f, (h - level.cellSize) * 0.5f);
                Gizmos.color = gm.PresentationMode == PresentationMode.Default3D
                    ? new Color(0.95f, 0.42f, 0.25f, 0.55f)
                    : new Color(0.24f, 0.80f, 0.48f, 0.55f);
                Gizmos.DrawWireCube(center, new Vector3(w, 0.08f, h));
            }
        }

        [DrawGizmo(GizmoType.NonSelected | GizmoType.Selected | GizmoType.Pickable)]
        private static void DrawHotspotBindingGizmo(HotspotRuntimeBinding binding, GizmoType gizmoType)
        {
            if (binding == null) return;
            var def = binding.Definition;
            Color accent = def != null ? PocketGridVocabulary.KindAccent(def.Kind) : PocketGridInspectorUI.AccentGold;
            bool selected = (gizmoType & GizmoType.Selected) != 0;

            Vector3 pos = binding.transform.position;
            string iconPath = def != null ? IconPathForKind(def.Kind) : IconBase + "HotspotRuntimeSet.png";

            if (def == null || def.Kind != HotspotKind.Obstacle || selected)
            {
                Gizmos.DrawIcon(pos + Vector3.up * 1.15f, iconPath, true);
            }

            if (selected)
            {
                Gizmos.color = new Color(accent.r, accent.g, accent.b, 0.9f);
                Gizmos.DrawWireCube(pos + Vector3.up * 0.5f, new Vector3(1.1f, 1.05f, 1.1f));
                Handles.Label(pos + Vector3.up * 1.55f, binding.DisplayLabel);
            }
        }

        [DrawGizmo(GizmoType.Selected | GizmoType.Active)]
        private static void DrawTriggerSensorGizmo(HotspotTriggerSensor sensor, GizmoType gizmoType)
        {
            if (sensor == null) return;
            bool isInteract = sensor.Mode == HotspotSensorMode.InteractPrompt;
            Color col = isInteract
                ? new Color(1f, 0.78f, 0.24f, 0.85f)
                : new Color(0.22f, 0.86f, 0.92f, 0.85f);

            float radius = 1f;
            var sphere = sensor.GetComponentInChildren<SphereCollider>();
            if (sphere != null) radius = sphere.radius;

            Vector3 center = sensor.transform.position + Vector3.up * 0.5f;
            Gizmos.color = col;
            Gizmos.DrawWireSphere(center, radius);
            Gizmos.DrawIcon(center + Vector3.up * (radius + 0.35f),
                GizmoBase + (isInteract ? "InteractionRange.png" : "TriggerRange.png"), true);
        }

        [DrawGizmo(GizmoType.Selected)]
        private static void DrawTransformPunchGizmo(TransformPunch punch, GizmoType gizmoType)
        {
            if (punch == null) return;
            Vector3 p = punch.transform.position;
            Gizmos.color = new Color(0.72f, 0.42f, 0.96f, 0.9f);
            Gizmos.DrawLine(p - Vector3.up * 0.18f, p + Vector3.up * 0.18f);
            Gizmos.DrawWireSphere(p + Vector3.up * 0.18f, 0.05f);
            Gizmos.DrawWireSphere(p - Vector3.up * 0.18f, 0.05f);
        }

        private static string IconPathForKind(HotspotKind kind) => kind switch
        {
            HotspotKind.Player => IconBase + "PlayerDefinition.png",
            HotspotKind.Enemy => IconBase + "EnemyDefinition.png",
            HotspotKind.Boss => IconBase + "BossDefinition.png",
            HotspotKind.Pickable => IconBase + "PickableDefinition.png",
            HotspotKind.Interactable => IconBase + "InteractableDefinition.png",
            HotspotKind.Trigger => IconBase + "TriggerDefinition.png",
            _ => IconBase + "World.png"
        };
    }
}
#endif
