#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using TappyTale.EditorStudio;
using TappyTale.GameEditor.Data;
using TappyTale.LevelEditor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace TappyTale.PocketGrid
{
    /// <summary>
    /// PocketGrid Lite "1. Map Blockout" dedicated window.
    /// PICO-8 philosophy: zero audio/VFX/animation clutter during blockout!
    /// Features big 64x64 Block pictograms, rich hover tooltips, clickable 30s guides,
    /// Level Coach validation bar, and 1-click Play 2D / Play 3D switching.
    /// </summary>
    public sealed class PocketGridMapWindow : EditorWindow
    {
        [SerializeField] private GameDatabase database;
        [SerializeField] private LevelDefinition currentLevel;

        private readonly LevelEditingSession session = new LevelEditingSession();
        private LevelGridView gridView;
        private ObjectField dbField;
        private UnityEngine.UIElements.PopupField<LevelDefinition> levelPopup;
        private ScrollView paletteScroll;
        private VisualElement rightPane;
        private VisualElement coachBar;
        private RichTooltipOverlay richTooltip;

        private Button selectBtn;
        private Button paintBtn;
        private Button eraseBtn;
        private HotspotDefinition pendingDrag;
        private Vector2 pendingDragStart;

        [MenuItem("Tools/PocketGrid/1. Map Blockout", false, 1)]
        public static void Open()
        {
            var win = GetWindow<PocketGridMapWindow>();
            win.titleContent = new GUIContent("1. Map Blockout", StudioBrand.Mark);
            win.minSize = new Vector2(880, 560);
            win.AutoLoadDatabaseIfNeeded();
            win.Show();
        }

        public static void OpenWith(GameDatabase targetDb)
        {
            var win = GetWindow<PocketGridMapWindow>();
            win.titleContent = new GUIContent("1. Map Blockout", StudioBrand.Mark);
            win.minSize = new Vector2(880, 560);
            win.SetDatabase(targetDb);
            win.Show();
        }

        public static GameDatabase ActiveDatabase
        {
            get
            {
                var wins = Resources.FindObjectsOfTypeAll<PocketGridMapWindow>();
                if (wins.Length > 0 && wins[0].database != null) return wins[0].database;
                var dungeonDb = AssetDatabase.LoadAssetAtPath<GameDatabase>(DungeonCartridgeGenerator.DatabasePath);
                if (dungeonDb != null) return dungeonDb;
                string guid = AssetDatabase.FindAssets("t:GameDatabase").FirstOrDefault();
                return string.IsNullOrEmpty(guid) ? null : AssetDatabase.LoadAssetAtPath<GameDatabase>(AssetDatabase.GUIDToAssetPath(guid));
            }
        }

        private void OnEnable()
        {
            session.SelectionChanged = OnSessionSelectionChanged;
            session.Changed = OnSessionChanged;
            Undo.undoRedoPerformed += HandleUndo;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= HandleUndo;
        }

        private void OnLostFocus()
        {
            session.EndStroke();
            richTooltip?.Hide();
        }

        private void HandleUndo()
        {
            session.Refresh();
            RebuildRightInspector();
            RefreshCoachBar();
        }

        private void AutoLoadDatabaseIfNeeded()
        {
            if (database != null) return;
            var found = ActiveDatabase;
            if (found != null) SetDatabase(found);
        }

        public void SetDatabase(GameDatabase db)
        {
            database = db;
            currentLevel = db != null && db.levels.Count > 0 ? db.levels[0] : null;
            if (dbField != null) dbField.SetValueWithoutNotify(database);
            BindCurrentLevel();
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            PocketGridStyleUtility.Apply(root);

            root.Add(PocketGridStyleUtility.BuildModeNavBar(
                "Map",
                onPlay2D: PlayActiveIn2D,
                onPlay3D: PlayActiveIn3D));

            // Compact Cartridge / Room selector bar (zero technical clutter)
            var topBar = new VisualElement();
            topBar.AddToClassList("ttgs-toolbar");
            topBar.Add(StudioBrand.Label("Cartridge", "ttgs-toolbar-label", StudioBrand.Mono));

            dbField = new ObjectField { objectType = typeof(GameDatabase), allowSceneObjects = false, value = database };
            dbField.style.width = 210;
            dbField.RegisterValueChangedCallback(evt => SetDatabase(evt.newValue as GameDatabase));
            topBar.Add(dbField);

            var levelSlot = new VisualElement();
            levelSlot.style.flexDirection = FlexDirection.Row;
            levelSlot.style.alignItems = Align.Center;
            levelSlot.name = "pg-level-slot";
            topBar.Add(levelSlot);

            var spacer = new VisualElement();
            spacer.style.flexGrow = 1;
            topBar.Add(spacer);

            selectBtn = StudioBrand.Button("Select", () => SetTool(LevelEditTool.Select), false, "Select a Block on the grid (1 or Esc)", LevelGizmos.Icon("Select-16"));
            paintBtn = StudioBrand.Button("Paint", () => SetTool(LevelEditTool.Paint), false, "Paint the chosen Block onto cells (2)", LevelGizmos.Icon("Paint-16"));
            eraseBtn = StudioBrand.Button("Erase", () => SetTool(LevelEditTool.Erase), false, "Erase Blocks from cells (3)", LevelGizmos.Icon("Erase-16"));
            topBar.Add(selectBtn);
            topBar.Add(paintBtn);
            topBar.Add(eraseBtn);

            root.Add(topBar);

            // Main 3-column PICO-8 layout: Big Pictogram Palette | 2D Grid + Coach | Minimalist Inspector
            var body = new VisualElement();
            body.style.flexDirection = FlexDirection.Row;
            body.style.flexGrow = 1;

            paletteScroll = new ScrollView();
            paletteScroll.AddToClassList("pg-palette-pane");
            body.Add(paletteScroll);

            var centerCol = new VisualElement();
            centerCol.style.flexGrow = 1;
            centerCol.style.flexDirection = FlexDirection.Column;

            gridView = new LevelGridView { Session = session };
            gridView.style.flexGrow = 1;
            centerCol.Add(gridView);

            coachBar = new VisualElement();
            coachBar.AddToClassList("pg-coach-bar");
            centerCol.Add(coachBar);

            body.Add(centerCol);

            rightPane = new ScrollView();
            rightPane.AddToClassList("pg-right-pane");
            body.Add(rightPane);

            root.Add(body);

            // Floating rich tooltip popover
            richTooltip = new RichTooltipOverlay();
            root.Add(richTooltip);

            AutoLoadDatabaseIfNeeded();
            BindCurrentLevel();
        }

        private void BindCurrentLevel()
        {
            if (currentLevel == null && database != null && database.levels.Count > 0)
                currentLevel = database.levels[0];

            session.Bind(database, currentLevel);
            RebuildLevelDropdown();
            RefreshToolButtons();
            RebuildPalette();
            gridView?.Bind(currentLevel, database);
            RebuildRightInspector();
            RefreshCoachBar();
        }

        private void RebuildLevelDropdown()
        {
            var slot = rootVisualElement?.Q<VisualElement>("pg-level-slot");
            if (slot == null) return;
            slot.Clear();
            if (database == null || database.levels.Count == 0) return;

            slot.Add(StudioBrand.Label("  Room", "ttgs-toolbar-label", StudioBrand.Mono));
            var list = database.levels.Where(l => l != null).ToList();
            if (list.Count == 0) return;
            if (currentLevel == null || !list.Contains(currentLevel)) currentLevel = list[0];

            levelPopup = new UnityEngine.UIElements.PopupField<LevelDefinition>(list, currentLevel, l => l.displayName, l => l.displayName);
            levelPopup.style.width = 160;
            levelPopup.RegisterValueChangedCallback(evt =>
            {
                currentLevel = evt.newValue;
                BindCurrentLevel();
            });
            slot.Add(levelPopup);
        }

        private void SetTool(LevelEditTool tool)
        {
            session.EndStroke();
            session.Tool = tool;
            RefreshToolButtons();
        }

        private void RefreshToolButtons()
        {
            selectBtn?.EnableInClassList("ttgs-active", session.Tool == LevelEditTool.Select);
            paintBtn?.EnableInClassList("ttgs-active", session.Tool == LevelEditTool.Paint);
            eraseBtn?.EnableInClassList("ttgs-active", session.Tool == LevelEditTool.Erase);
        }

        private void OnSessionSelectionChanged()
        {
            gridView?.Refresh();
            RefreshToolButtons();
            RebuildRightInspector();
        }

        private void OnSessionChanged()
        {
            gridView?.Refresh();
            RebuildPalette();
            RefreshToolButtons();
            RefreshCoachBar();
        }

        private void RebuildPalette()
        {
            if (paletteScroll == null) return;
            paletteScroll.Clear();

            if (database == null)
            {
                paletteScroll.Add(StudioBrand.Label("Open a Cartridge from the Hub to start painting Blocks!", "pg-help-body"));
                paletteScroll.Add(StudioBrand.Button("Open Cartridge Hub", PocketGridHubWindow.Open, true));
                return;
            }

            var all = database.AllHotspots().Where(h => h != null).ToList();
            string[] categoryOrder = { "Walls & Props", "Characters", "Loot & Keys", "Doors & Portals" };

            foreach (string category in categoryOrder)
            {
                var items = all.Where(h => PocketGridVocabulary.KindCategory(h.Kind) == category).ToList();
                if (items.Count == 0) continue;

                paletteScroll.Add(StudioBrand.Label(category.ToUpperInvariant(), "pg-palette-group-title", StudioBrand.Mono));
                var grid = new VisualElement();
                grid.AddToClassList("pg-palette-grid");

                foreach (var def in items)
                {
                    var captured = def;
                    var tile = new VisualElement();
                    tile.AddToClassList("pg-block-tile");
                    if (session.Brush == captured) tile.AddToClassList("pg-block-tile-active");

                    Texture iconTex = HotspotEditorStyle.Icon(captured);
                    if (iconTex != null)
                    {
                        var img = new Image { image = iconTex, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                        img.AddToClassList("pg-block-tile-icon");
                        tile.Add(img);
                    }

                    var nameLbl = StudioBrand.Label(captured.displayName, "pg-block-tile-name");
                    nameLbl.pickingMode = PickingMode.Ignore;
                    tile.Add(nameLbl);

                    var bar = new VisualElement { pickingMode = PickingMode.Ignore };
                    bar.AddToClassList("pg-block-tile-bar");
                    Color c = captured.editorColor;
                    c.a = 1f;
                    bar.style.backgroundColor = c;
                    tile.Add(bar);

                    tile.RegisterCallback<PointerEnterEvent>(evt =>
                    {
                        richTooltip?.Show(captured, evt.position, rootVisualElement.worldBound);
                    });
                    tile.RegisterCallback<PointerLeaveEvent>(_ => richTooltip?.Hide());

                    tile.RegisterCallback<PointerDownEvent>(evt =>
                    {
                        richTooltip?.Hide();
                        if (evt.button == 1)
                        {
                            PocketGridGuideWindow.OpenTopic("kind:" + captured.Kind);
                            evt.StopPropagation();
                            return;
                        }
                        if (evt.button != 0) return;
                        pendingDrag = captured;
                        pendingDragStart = evt.position;
                    });

                    tile.RegisterCallback<PointerMoveEvent>(evt =>
                    {
                        if (pendingDrag == captured && ((Vector2)evt.position - pendingDragStart).sqrMagnitude > 16f)
                        {
                            DragAndDrop.PrepareStartDrag();
                            DragAndDrop.objectReferences = new UnityEngine.Object[] { captured };
                            DragAndDrop.SetGenericData(LevelGridView.DragKey, captured);
                            DragAndDrop.StartDrag(captured.displayName);
                            pendingDrag = null;
                        }
                    });

                    tile.RegisterCallback<PointerUpEvent>(evt =>
                    {
                        if (evt.button == 0 && pendingDrag == captured)
                        {
                            session.Brush = captured;
                            session.Tool = LevelEditTool.Paint;
                            session.Select(null);
                            pendingDrag = null;
                            RebuildPalette();
                            RefreshToolButtons();
                            RebuildRightInspector();
                        }
                    });

                    grid.Add(tile);
                }

                paletteScroll.Add(grid);
            }
        }

        private void RebuildRightInspector()
        {
            if (rightPane == null) return;
            rightPane.Clear();

            HotspotDefinition targetDef = session.Selected != null
                ? session.Definition(session.Selected)
                : session.Brush;

            if (targetDef == null)
            {
                var roomCard = new VisualElement();
                roomCard.AddToClassList("pg-card");
                roomCard.Add(StudioBrand.Label("Room Blockout", "pg-card-title", StudioBrand.Heading));
                if (currentLevel != null)
                {
                    roomCard.Add(StudioBrand.Label(
                        $"Grid: {currentLevel.columns} × {currentLevel.rows} cells  ·  {currentLevel.placements.Count} Blocks placed.",
                        "pg-help-body"));
                }
                roomCard.Add(StudioBrand.Label(
                    "Click any big Block tile on the left to paint it onto the grid. Right-click any Block for its 30-second guide.",
                    "pg-help-body"));
                rightPane.Add(roomCard);

                AddMiracleHintCard();
                return;
            }

            // Minimalist Block Inspector (NO VFX/Audio/Animation clutter!)
            var card = new VisualElement();
            card.AddToClassList("pg-card");

            var tip = BlockHelpCatalog.ForDefinition(targetDef);
            card.Add(StudioBrand.Label(tip.RoleBadge, "pg-tooltip-badge", StudioBrand.Mono));
            card.Add(StudioBrand.Label(targetDef.displayName, "pg-card-title", StudioBrand.Heading));

            var nameField = new TextField("Name") { value = targetDef.displayName };
            nameField.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(targetDef, "Rename Block");
                targetDef.displayName = evt.newValue;
                EditorUtility.SetDirty(targetDef);
                RebuildPalette();
                gridView?.Refresh();
            });
            card.Add(nameField);

            var colorField = new ColorField("Grid Color") { value = targetDef.editorColor, showAlpha = false };
            colorField.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(targetDef, "Change Block Color");
                targetDef.editorColor = evt.newValue;
                EditorUtility.SetDirty(targetDef);
                RebuildPalette();
                gridView?.Refresh();
            });
            card.Add(colorField);

            if (session.Selected != null)
            {
                var p = session.Selected;
                var labelField = new TextField("Cell Label") { value = p.overrideLabel ?? "" };
                labelField.tooltip = "Optional custom label for this specific cell on the grid.";
                labelField.RegisterValueChangedCallback(evt =>
                {
                    Undo.RecordObject(currentLevel, "Edit Cell Label");
                    p.overrideLabel = evt.newValue;
                    EditorUtility.SetDirty(currentLevel);
                    gridView?.Refresh();
                });
                card.Add(labelField);

                var enabledToggle = new Toggle("Active in Play Mode") { value = p.enabled };
                enabledToggle.RegisterValueChangedCallback(evt =>
                {
                    Undo.RecordObject(currentLevel, "Toggle Block Active");
                    p.enabled = evt.newValue;
                    EditorUtility.SetDirty(currentLevel);
                    gridView?.Refresh();
                });
                card.Add(enabledToggle);
            }

            var rulesBtn = StudioBrand.Button("Edit Stats & Rules →", () => PocketGridBlocksWindow.OpenWith(database, targetDef), false);
            rulesBtn.AddToClassList("pg-link-btn");
            rulesBtn.style.marginTop = 8;
            card.Add(rulesBtn);
            rightPane.Add(card);

            // Built-in Help & Tips Box
            var helpCard = new VisualElement();
            helpCard.AddToClassList("pg-card");
            helpCard.Add(StudioBrand.Label("? Help & Tips", "pg-card-title", StudioBrand.Heading));
            helpCard.Add(StudioBrand.Label(tip.ShortSummary, "pg-help-body"));
            helpCard.Add(StudioBrand.Label(tip.HowToUse, "pg-help-body"));

            var docBtn = StudioBrand.Button("📖 Open 30s Guide", () => PocketGridGuideWindow.OpenTopic(tip.GuideId), false);
            docBtn.AddToClassList("pg-link-btn");
            helpCard.Add(docBtn);
            rightPane.Add(helpCard);
        }

        private void AddMiracleHintCard()
        {
            var card = new VisualElement();
            card.AddToClassList("pg-card");
            card.Add(StudioBrand.Label("2D ↔ 3D Shared Grid", "pg-card-title", StudioBrand.Heading));
            card.Add(StudioBrand.Label(
                "Changes you paint here automatically update BOTH '2D Dungeon Crawler' and '3D Dungeon Crawler' — no duplicate levels!",
                "pg-help-body"));
            var btn = StudioBrand.Button("📖 Read: The 2D ↔ 3D Miracle", () => PocketGridGuideWindow.OpenTopic("miracle-2d-3d"), false);
            btn.AddToClassList("pg-link-btn");
            card.Add(btn);
            rightPane.Add(card);
        }

        private void RefreshCoachBar()
        {
            if (coachBar == null) return;
            coachBar.Clear();
            coachBar.RemoveFromClassList("pg-coach-bar-warn");

            if (database == null || currentLevel == null)
            {
                coachBar.Add(StudioBrand.Label("Tip: Pick a Starter Cartridge from the Hub to start editing.", "pg-coach-text"));
                return;
            }

            int heroCount = 0;
            int goalCount = 0;
            foreach (var p in currentLevel.placements)
            {
                if (p == null || !p.enabled) continue;
                var d = database.FindHotspot(p.definitionId);
                if (d == null) continue;
                if (d.Kind == HotspotKind.Player) heroCount++;
                if (d.Kind == HotspotKind.Trigger) goalCount++;
            }

            if (heroCount == 0)
            {
                coachBar.AddToClassList("pg-coach-bar-warn");
                coachBar.Add(StudioBrand.Label("Level Coach: Place 1 Hero Block so you can play this room!", "pg-coach-text"));
                var heroDef = database.players.FirstOrDefault(p => p != null);
                if (heroDef != null)
                {
                    coachBar.Add(StudioBrand.Button("Select Hero Brush", () =>
                    {
                        session.Brush = heroDef;
                        session.Tool = LevelEditTool.Paint;
                        RebuildPalette();
                        RefreshToolButtons();
                        RebuildRightInspector();
                    }, true));
                }
            }
            else if (goalCount == 0)
            {
                coachBar.AddToClassList("pg-coach-bar-warn");
                coachBar.Add(StudioBrand.Label("Level Coach: Add a Portal / Goal Block so players can win the room.", "pg-coach-text"));
            }
            else
            {
                coachBar.Add(StudioBrand.Label(
                    $"✓ Room ready to play! ({currentLevel.placements.Count} Blocks placed · Click Play 2D or Play 3D above)",
                    "pg-coach-text"));
            }
        }

        private void PlayActiveIn2D()
        {
            AssetDatabase.SaveAssets();
            bool isBanana = database != null && AssetDatabase.GetAssetPath(database) == SokoBananaCartridgeGenerator.DatabasePath;
            string scene = isBanana ? SokoBananaCartridgeGenerator.ScenePath : DungeonCartridgeGenerator.Scene2DPath;
            PocketGridHubWindow.PlayCartridgeScene(scene, isBanana);
        }

        private void PlayActiveIn3D()
        {
            AssetDatabase.SaveAssets();
            PocketGridHubWindow.PlayCartridgeScene(DungeonCartridgeGenerator.Scene3DPath, isBanana: false);
        }
    }
}
#endif
