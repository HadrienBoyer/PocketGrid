#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using TappyTale.EditorStudio;
using TappyTale.GameEditor.Data;
using TappyTale.LevelEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace TappyTale.PocketGrid
{
    /// <summary>
    /// PICO-8 inspired Cartridge Hub for PocketGrid Lite.
    /// Zero-friction entry point: pick a playable Cartridge, Play 2D/3D immediately,
    /// or open the clean Map Blockout editor.
    /// </summary>
    public sealed class PocketGridHubWindow : EditorWindow
    {
        public const string MenuPath = "Tools/PocketGrid/Cartridge Hub";

        private VisualElement statusFooter;
        private Image thumb2D;
        private Image thumb3D;
        private Image thumbBanana;

        [MenuItem(MenuPath, false, 0)]
        public static void Open()
        {
            var win = GetWindow<PocketGridHubWindow>();
            win.titleContent = new GUIContent("PocketGrid Hub", StudioBrand.Mark);
            win.minSize = new Vector2(720, 520);
            win.Show();
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            PocketGridStyleUtility.Apply(root);

            root.Add(PocketGridStyleUtility.BuildModeNavBar(
                "Hub",
                onPlay2D: () => PlayCartridgeScene(DungeonCartridgeGenerator.Scene2DPath, isBanana: false),
                onPlay3D: () => PlayCartridgeScene(DungeonCartridgeGenerator.Scene3DPath, isBanana: false)));

            var scroll = new ScrollView();
            scroll.AddToClassList("pg-hub-scroll");
            root.Add(scroll);

            scroll.Add(StudioBrand.Label("Starter Cartridges", "pg-hub-heading", StudioBrand.Heading));
            scroll.Add(StudioBrand.Label(
                "Click Play to test immediately, or Open Map to paint Blocks on the grid. " +
                "Cartridge 1 (2D) and Cartridge 2 (3D Remix) share the EXACT SAME grid data — edit once, play in 2D and 3D!",
                "pg-hub-sub"));

            var grid = new VisualElement();
            grid.AddToClassList("pg-cartridge-grid");
            scroll.Add(grid);

            // Cartridge 1: 2D Dungeon Crawler
            grid.Add(BuildCartridgeCard(
                badge: "GAME DEMO 1  ·  2D RETRO",
                badgeClass: "pg-cartridge-badge",
                title: "2D Dungeon Crawler",
                description: "Single-screen Zelda-style 2D dungeon room. Crisp pixel art, sword slash arc, hit-stop, golden key, locked chest, particles & chiptune SFX.",
                playLabel: "▶ Play 2D",
                playClass: "pg-play-btn",
                onPlay: () => PlayCartridgeScene(DungeonCartridgeGenerator.Scene2DPath, isBanana: false),
                onEdit: () => EditDungeonCartridge(),
                out thumb2D));

            // Cartridge 2: 3D Dungeon Crawler (The 3D Remix!)
            grid.Add(BuildCartridgeCard(
                badge: "GAME DEMO 2  ·  3D REMIX",
                badgeClass: "pg-cartridge-badge-3d",
                title: "3D Dungeon Crawler",
                description: "THE SAME GRID DATA remixed in 3D! Dynamic flickering torches, 3D knight & slimes, heavy multi-axis camera shakes & lush 3D VFX bursts.",
                playLabel: "▶ Play 3D",
                playClass: "pg-play-3d-btn",
                onPlay: () => PlayCartridgeScene(DungeonCartridgeGenerator.Scene3DPath, isBanana: false),
                onEdit: () => EditDungeonCartridge(),
                out thumb3D));

            // Cartridge 3: SokoBanana
            grid.Add(BuildCartridgeCard(
                badge: "GAME DEMO 3  ·  FUNKY PUZZLE",
                badgeClass: "pg-cartridge-badge-funky",
                title: "SokoBanana",
                description: "Funky banana Sokoban! Push juicy banana crates onto golden targets with squash-and-stretch bounces, pop sounds & Z-Undo.",
                playLabel: "▶ Play SokoBanana",
                playClass: "pg-play-btn",
                onPlay: () => PlayCartridgeScene(SokoBananaCartridgeGenerator.ScenePath, isBanana: true),
                onEdit: () => EditSokoBananaCartridge(),
                out thumbBanana));

            // Blank Cartridge card
            var blank = new VisualElement();
            blank.AddToClassList("pg-cartridge-card-dashed");
            blank.Add(StudioBrand.Label("+ New Blank Cartridge", "pg-cartridge-title", StudioBrand.Heading));
            blank.Add(StudioBrand.Label("Start a fresh grid database with a 12×8 room ready to paint.", "pg-cartridge-desc"));
            var createBtn = StudioBrand.Button("Create Cartridge", CreateBlankCartridge, true);
            blank.Add(createBtn);
            grid.Add(blank);

            // Footer status pills
            statusFooter = new VisualElement();
            statusFooter.AddToClassList("pg-status-footer");
            root.Add(statusFooter);

            RefreshThumbnails();
            RefreshStatusPills();
        }

        private void OnFocus()
        {
            RefreshThumbnails();
            RefreshStatusPills();
        }

        private VisualElement BuildCartridgeCard(
            string badge,
            string badgeClass,
            string title,
            string description,
            string playLabel,
            string playClass,
            Action onPlay,
            Action onEdit,
            out Image thumbImage)
        {
            var card = new VisualElement();
            card.AddToClassList("pg-cartridge-card");

            var top = new VisualElement();
            var thumbWrap = new VisualElement();
            thumbWrap.AddToClassList("pg-cartridge-thumb");
            thumbImage = new Image { scaleMode = ScaleMode.ScaleAndCrop };
            thumbImage.style.width = Length.Percent(100);
            thumbImage.style.height = Length.Percent(100);
            thumbWrap.Add(thumbImage);
            top.Add(thumbWrap);

            var badgeLbl = StudioBrand.Label(badge, "pg-cartridge-badge", StudioBrand.Mono);
            if (!string.IsNullOrEmpty(badgeClass) && badgeClass != "pg-cartridge-badge")
                badgeLbl.AddToClassList(badgeClass);
            top.Add(badgeLbl);

            top.Add(StudioBrand.Label(title, "pg-cartridge-title", StudioBrand.Heading));
            top.Add(StudioBrand.Label(description, "pg-cartridge-desc"));
            card.Add(top);

            var actions = new VisualElement();
            actions.AddToClassList("pg-cartridge-actions");

            var playBtn = new Button(onPlay) { text = playLabel };
            playBtn.AddToClassList(playClass);
            actions.Add(playBtn);

            var editBtn = StudioBrand.Button("Open Map", onEdit, false, "Open this cartridge's grid in 1. Map Blockout");
            actions.Add(editBtn);

            card.Add(actions);
            return card;
        }

        private void RefreshThumbnails()
        {
            if (thumb2D != null)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(DungeonCartridgeGenerator.Thumb2DPath);
                thumb2D.image = tex != null ? tex : StudioBrand.Mark;
            }
            if (thumb3D != null)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(DungeonCartridgeGenerator.Thumb3DPath);
                thumb3D.image = tex != null ? tex : StudioBrand.Mark;
            }
            if (thumbBanana != null)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(SokoBananaCartridgeGenerator.ThumbPath);
                thumbBanana.image = tex != null ? tex : StudioBrand.Mark;
            }
        }

        private void RefreshStatusPills()
        {
            if (statusFooter == null) return;
            statusFooter.Clear();

            AddPill("Unity 6 Ready", true, "UI Toolkit editor and runtime are ready.");

            var packages = PackageInfo.GetAllRegisteredPackages();
            bool hasInput = packages.Any(p => p.name == "com.unity.inputsystem");
#if ENABLE_INPUT_SYSTEM
            bool inputActive = hasInput;
#else
            bool inputActive = false;
#endif
            AddPill(inputActive ? "Input Ready" : "Input Setup Needed", inputActive,
                inputActive ? "New Input System is active." : "Enable New Input System in Project Settings > Player.");

            bool urpActive = GraphicsSettings.currentRenderPipeline != null &&
                GraphicsSettings.currentRenderPipeline.GetType().Name.Contains("UniversalRenderPipelineAsset");
            AddPill(urpActive ? "URP Ready" : "URP Setup Needed", urpActive,
                urpActive ? "Universal Render Pipeline is active." : "Assign a URP asset in Project Settings > Graphics.");

            var spacer = new VisualElement();
            spacer.style.flexGrow = 1;
            statusFooter.Add(spacer);

            var regenBtn = StudioBrand.Button("Rebuild All Demos", () =>
            {
                DungeonCartridgeGenerator.GenerateAll();
                SokoBananaCartridgeGenerator.GenerateAll();
                RefreshThumbnails();
            }, false, "Generate or refresh all 3 PocketGrid starter cartridges and playable scenes");
            statusFooter.Add(regenBtn);

            var guideBtn = StudioBrand.Button("📖 Interactive Guide", () => PocketGridGuideWindow.Open(), false);
            guideBtn.AddToClassList("pg-link-btn");
            statusFooter.Add(guideBtn);
        }

        private void AddPill(string text, bool ok, string tooltip)
        {
            var pill = StudioBrand.Label((ok ? "✓ " : "! ") + text, "pg-status-pill", StudioBrand.Mono);
            if (!ok) pill.AddToClassList("pg-status-pill-warn");
            pill.tooltip = tooltip;
            statusFooter.Add(pill);
        }

        public static void PlayCartridgeScene(string scenePath, bool isBanana)
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
                return;
            }

            if (!File.Exists(scenePath))
            {
                if (isBanana) SokoBananaCartridgeGenerator.GenerateAll();
                else DungeonCartridgeGenerator.GenerateAll();
            }

            if (!File.Exists(scenePath))
            {
                Debug.LogWarning("[PocketGrid] Could not find or generate scene: " + scenePath);
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        private static void EditDungeonCartridge()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(DungeonCartridgeGenerator.DatabasePath);
            if (db == null) db = DungeonCartridgeGenerator.GenerateAll();
            if (db != null) PocketGridMapWindow.OpenWith(db);
        }

        private static void EditSokoBananaCartridge()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(SokoBananaCartridgeGenerator.DatabasePath);
            if (db == null) db = SokoBananaCartridgeGenerator.GenerateAll();
            if (db != null) PocketGridMapWindow.OpenWith(db);
        }

        private static void CreateBlankCartridge()
        {
            var db = GameAssetUtility.Create<GameDatabase>("MyPocketGridCartridge");
            db.gameTitle = "My PocketGrid Game";
            var level = GameAssetUtility.Create<LevelDefinition>("Room 01");
            level.displayName = "Room 01";
            level.columns = 12;
            level.rows = 8;
            level.cellSize = 2f;
            db.levels.Add(level);

            var hero = GameAssetUtility.Create<PlayerDefinition>("Hero");
            hero.displayName = "Hero";
            hero.editorColor = PocketGridVocabulary.KindAccent(HotspotKind.Player);
            GameAssetUtility.Add(db, hero);

            var wall = GameAssetUtility.Create<ObstacleDefinition>("Stone Wall");
            wall.displayName = "Stone Wall";
            wall.editorColor = PocketGridVocabulary.KindAccent(HotspotKind.Obstacle);
            GameAssetUtility.Add(db, wall);

            level.placements.Add(new HotspotPlacement { definitionId = hero.Id, x = 6, y = 2 });
            EditorUtility.SetDirty(level);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();

            PocketGridMapWindow.OpenWith(db);
        }
    }
}
#endif
