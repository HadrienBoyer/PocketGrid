#if UNITY_EDITOR
using System.Linq;
using TappyTale.EditorStudio;
using TappyTale.GameEditor.Data;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace TappyTale.PocketGrid
{
    /// <summary>
    /// PocketGrid Lite "4. Juice & FX" dedicated window.
    /// Completely separated from "1. Map Blockout" so junior users are never overwhelmed
    /// by particles, audio cues, or 2D/3D prefab swaps while sketching level layouts.
    /// </summary>
    public sealed class PocketGridJuiceWindow : EditorWindow
    {
        [SerializeField] private GameDatabase database;

        private ScrollView contentScroll;

        [MenuItem("Tools/PocketGrid/4. Juice & FX", false, 4)]
        public static void Open()
        {
            var win = GetWindow<PocketGridJuiceWindow>();
            win.titleContent = new GUIContent("4. Juice & FX", StudioBrand.Mark);
            win.minSize = new Vector2(720, 480);
            win.database = PocketGridMapWindow.ActiveDatabase;
            win.Rebuild();
            win.Show();
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            PocketGridStyleUtility.Apply(root);

            root.Add(PocketGridStyleUtility.BuildModeNavBar(
                "Juice",
                onPlay2D: () => PocketGridHubWindow.PlayCartridgeScene(DungeonCartridgeGenerator.Scene2DPath, false),
                onPlay3D: () => PocketGridHubWindow.PlayCartridgeScene(DungeonCartridgeGenerator.Scene3DPath, false)));

            contentScroll = new ScrollView();
            contentScroll.AddToClassList("pg-hub-scroll");
            root.Add(contentScroll);

            if (database == null) database = PocketGridMapWindow.ActiveDatabase;
            Rebuild();
        }

        private void Rebuild()
        {
            if (contentScroll == null) return;
            contentScroll.Clear();

            contentScroll.Add(StudioBrand.Label("2D & 3D Visual Swaps + Juice", "pg-hub-heading", StudioBrand.Heading));
            contentScroll.Add(StudioBrand.Label(
                "Each Block can hold BOTH a 2D Retro Prefab (used by 2D Dungeon Crawler) and a 3D Prefab (used by 3D Dungeon Crawler). " +
                "Swap any prefab here without touching your grid layout!",
                "pg-hub-sub"));

            if (database == null)
            {
                contentScroll.Add(StudioBrand.Button("Open Cartridge Hub", PocketGridHubWindow.Open, true));
                return;
            }

            foreach (var def in database.AllHotspots().Where(h => h != null))
            {
                var captured = def;
                var card = new VisualElement();
                card.AddToClassList("pg-card");
                card.Add(StudioBrand.Label($"{captured.displayName}  ({PocketGridVocabulary.KindLabel(captured.Kind)})", "pg-card-title", StudioBrand.Heading));

                var p2d = new ObjectField("2D Prefab (TopDown2D)")
                {
                    objectType = typeof(GameObject),
                    allowSceneObjects = false,
                    value = captured.prefab2D
                };
                p2d.RegisterValueChangedCallback(e =>
                {
                    Undo.RecordObject(captured, "Assign 2D Prefab");
                    captured.prefab2D = e.newValue as GameObject;
                    EditorUtility.SetDirty(captured);
                });
                card.Add(p2d);

                var p3d = new ObjectField("3D Prefab (Default3D)")
                {
                    objectType = typeof(GameObject),
                    allowSceneObjects = false,
                    value = captured.prefab
                };
                p3d.RegisterValueChangedCallback(e =>
                {
                    Undo.RecordObject(captured, "Assign 3D Prefab");
                    captured.prefab = e.newValue as GameObject;
                    EditorUtility.SetDirty(captured);
                });
                card.Add(p3d);

                contentScroll.Add(card);
            }

            // Feedback Palettes in Project
            var palettes = AssetDatabase.FindAssets("t:PrototypeFeedbackPaletteSO")
                .Select(g => AssetDatabase.LoadAssetAtPath<PrototypeFeedbackPaletteSO>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(p => p != null)
                .ToList();

            if (palettes.Count > 0)
            {
                contentScroll.Add(StudioBrand.Label("Audio & Particle Palettes", "pg-hub-heading", StudioBrand.Heading));
                foreach (var pal in palettes)
                {
                    var fold = new Foldout { text = pal.name, value = false };
                    fold.Add(new InspectorElement(pal));
                    contentScroll.Add(fold);
                }
            }
        }
    }
}
#endif
