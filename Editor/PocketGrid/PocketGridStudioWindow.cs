#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using PocketGrid.Data;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace PocketGrid.Editor
{
    public enum PocketGridTab
    {
        Hub = 0,
        Map = 1,
        Blocks = 2,
        Juice = 3
    }

    /// <summary>
    /// Unified PICO-8 inspired PocketGrid Lite Studio window.
    /// Houses Hub, 1. Map Blockout, 2. Blocks & Rules, and 3. Juice & FX in one zero-clutter workspace
    /// with contextual Play 2D / Play 3D buttons for any Cartridge.
    /// </summary>
    public sealed class PocketGridStudioWindow : EditorWindow
    {
        [SerializeField] private PocketGridTab activeTab = PocketGridTab.Hub;
        [SerializeField] private GameDatabase database;
        [SerializeField] private LevelDefinition currentLevel;
        [SerializeField] private HotspotDefinition selectedBlock;

        private readonly LevelEditingSession session = new LevelEditingSession();
        private VisualElement navBarHost;
        private VisualElement tabBodyHost;
        private RichTooltipOverlay richTooltip;

        // Map tab refs
        private LevelGridView gridView;
        private ScrollView paletteScroll;
        private ScrollView rightPane;
        private VisualElement coachBar;
        private Button selectBtn;
        private Button paintBtn;
        private Button eraseBtn;
        private HotspotDefinition pendingDrag;
        private Vector2 pendingDragStart;

        [MenuItem("Tools/PocketGrid/PocketGrid Studio (Hub)", false, 0)]
        public static void OpenHub() => OpenTab(PocketGridTab.Hub);

        [MenuItem("Tools/PocketGrid/1. Map Blockout", false, 1)]
        public static void OpenMap() => OpenTab(PocketGridTab.Map);

        [MenuItem("Tools/PocketGrid/2. Blocks & Rules", false, 2)]
        public static void OpenBlocks() => OpenTab(PocketGridTab.Blocks);

        [MenuItem("Tools/PocketGrid/3. Juice & FX", false, 3)]
        public static void OpenJuice() => OpenTab(PocketGridTab.Juice);

        public static void OpenTab(PocketGridTab tab, GameDatabase targetDb = null, HotspotDefinition focusBlock = null)
        {
            var win = GetWindow<PocketGridStudioWindow>();
            win.titleContent = new GUIContent("PocketGrid Studio", StudioBrand.Mark);
            win.minSize = new Vector2(880, 560);
            win.activeTab = tab;
            if (targetDb != null) win.SetDatabase(targetDb, rebuildUi: false);
            else if (win.database == null) win.SetDatabase(PocketGridCartridgeService.FindDefaultCartridge(), rebuildUi: false);
            if (focusBlock != null) win.selectedBlock = focusBlock;
            win.RebuildAll();
            win.Show();
        }

        private void OnEnable()
        {
            session.SelectionChanged = OnSessionSelectionChanged;
            session.Changed = OnSessionChanged;
            Undo.undoRedoPerformed += HandleUndo;
            EditorApplication.playModeStateChanged += HandlePlayModeChanged;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= HandleUndo;
            EditorApplication.playModeStateChanged -= HandlePlayModeChanged;
        }

        private void OnLostFocus()
        {
            session.EndStroke();
            richTooltip?.Hide();
        }

        private void HandlePlayModeChanged(PlayModeStateChange _)
        {
            RebuildNavBar();
        }

        private void HandleUndo()
        {
            if (activeTab == PocketGridTab.Map)
            {
                session.Refresh();
                RebuildMapRightInspector();
                RefreshCoachBar();
            }
            else
            {
                RebuildTabBody();
            }
        }

        public void SetDatabase(GameDatabase db, bool rebuildUi = true)
        {
            database = db;
            currentLevel = db != null && db.levels.Count > 0 ? db.levels.FirstOrDefault(l => l != null) : null;
            selectedBlock = db != null ? db.AllHotspots().FirstOrDefault(h => h != null) : null;
            if (rebuildUi) RebuildAll();
        }

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.Clear();
            PocketGridStyleUtility.Apply(root);

            root.RegisterCallback<KeyDownEvent>(HandleShortcuts);

            navBarHost = new VisualElement();
            root.Add(navBarHost);

            tabBodyHost = new VisualElement();
            tabBodyHost.style.flexGrow = 1;
            tabBodyHost.style.flexDirection = FlexDirection.Column;
            root.Add(tabBodyHost);

            richTooltip = new RichTooltipOverlay();
            root.Add(richTooltip);

            if (database == null)
                database = PocketGridCartridgeService.FindDefaultCartridge();

            RebuildAll();
        }

        private void HandleShortcuts(KeyDownEvent evt)
        {
            if (activeTab != PocketGridTab.Map) return;
            if (evt.target is TextField || evt.target is IntegerField || evt.target is FloatField) return;

            if (evt.keyCode == KeyCode.Alpha1 || evt.keyCode == KeyCode.Escape)
            {
                SetTool(LevelEditTool.Select);
                evt.StopPropagation();
            }
            else if (evt.keyCode == KeyCode.Alpha2)
            {
                SetTool(LevelEditTool.Paint);
                evt.StopPropagation();
            }
            else if (evt.keyCode == KeyCode.Alpha3)
            {
                SetTool(LevelEditTool.Erase);
                evt.StopPropagation();
            }
        }

        private void RebuildAll()
        {
            if (navBarHost == null || tabBodyHost == null) return;
            RebuildNavBar();
            RebuildTabBody();
        }

        private void RebuildNavBar()
        {
            if (navBarHost == null) return;
            navBarHost.Clear();

            var bar = new VisualElement();
            bar.AddToClassList("pg-nav-bar");

            var brand = new VisualElement();
            brand.AddToClassList("pg-brand-pill");
            brand.Add(StudioBrand.Label("POCKETGRID", "pg-brand-title", StudioBrand.Heading));
            bar.Add(brand);

            AddNavTab(bar, "Hub", PocketGridTab.Hub);
            AddNavTab(bar, "1. Map", PocketGridTab.Map);
            AddNavTab(bar, "2. Blocks", PocketGridTab.Blocks);
            AddNavTab(bar, "3. Juice", PocketGridTab.Juice);

            var spacer = new VisualElement();
            spacer.style.flexGrow = 1;
            bar.Add(spacer);

            if (database != null && activeTab != PocketGridTab.Hub)
            {
                var cartTag = StudioBrand.Label(database.gameTitle, "pg-status-pill", StudioBrand.Mono);
                cartTag.style.marginRight = 6;
                bar.Add(cartTag);
            }

            var guideBtn = StudioBrand.Button("? Guide", () => PocketGridGuideWindow.Open(), false, "Open the built-in 30-second guides");
            guideBtn.AddToClassList("pg-link-btn");
            bar.Add(guideBtn);

            bool playing = EditorApplication.isPlaying;
            bool isPuzzle = database != null && database.cartridgeMode == CartridgeMode.Puzzle2D;

            if (playing)
            {
                var stopBtn = new Button(() => EditorApplication.isPlaying = false) { text = "■ Stop" };
                stopBtn.AddToClassList("pg-play-3d-btn");
                bar.Add(stopBtn);
            }
            else if (isPuzzle)
            {
                var playPuzzle = new Button(() => PocketGridCartridgeService.PlayCartridge(database, is3D: false))
                {
                    text = "▶ Play Puzzle",
                    tooltip = "Play this Puzzle Cartridge"
                };
                playPuzzle.AddToClassList("pg-play-btn");
                bar.Add(playPuzzle);
            }
            else
            {
                var p2d = new Button(() => PocketGridCartridgeService.PlayCartridge(database, is3D: false))
                {
                    text = "▶ Play 2D",
                    tooltip = "Play the active Cartridge in 2D Retro mode"
                };
                p2d.AddToClassList("pg-play-btn");
                bar.Add(p2d);

                var p3d = new Button(() => PocketGridCartridgeService.PlayCartridge(database, is3D: true))
                {
                    text = "▶ Play 3D",
                    tooltip = "Play the EXACT SAME grid in 3D Remix mode"
                };
                p3d.AddToClassList("pg-play-3d-btn");
                bar.Add(p3d);
            }

            navBarHost.Add(bar);
        }

        private void AddNavTab(VisualElement bar, string label, PocketGridTab tab)
        {
            var btn = new Button(() =>
            {
                activeTab = tab;
                richTooltip?.Hide();
                RebuildAll();
            })
            { text = label };
            btn.AddToClassList("pg-nav-tab");
            if (activeTab == tab) btn.AddToClassList("pg-nav-tab-active");
            bar.Add(btn);
        }

        private void RebuildTabBody()
        {
            tabBodyHost.Clear();
            richTooltip?.Hide();

            switch (activeTab)
            {
                case PocketGridTab.Hub: BuildHubTab(); break;
                case PocketGridTab.Map: BuildMapTab(); break;
                case PocketGridTab.Blocks: BuildBlocksTab(); break;
                case PocketGridTab.Juice: BuildJuiceTab(); break;
            }
        }

        // =========================================================================
        // TAB 0: CARTRIDGE HUB
        // =========================================================================

        private void BuildHubTab()
        {
            var scroll = new ScrollView();
            scroll.AddToClassList("pg-hub-scroll");
            tabBodyHost.Add(scroll);

            scroll.Add(StudioBrand.Label("Starter Cartridges", "pg-hub-heading", StudioBrand.Heading));
            scroll.Add(StudioBrand.Label(
                "Click Play to test immediately, or Open Map to paint Blocks on the grid. " +
                "Cartridge 1 (2D) and Cartridge 2 (3D Remix) share the EXACT SAME grid data — edit once, play in 2D and 3D!",
                "pg-hub-sub"));

            var grid = new VisualElement();
            grid.AddToClassList("pg-cartridge-grid");
            scroll.Add(grid);

            var dungeonDb = AssetDatabase.LoadAssetAtPath<GameDatabase>(DungeonCartridgeGenerator.DatabasePath);
            var sokoDb = AssetDatabase.LoadAssetAtPath<GameDatabase>(SokoBananaCartridgeGenerator.DatabasePath);

            grid.Add(BuildCartridgeCard(
                badge: "GAME DEMO 1  ·  2D RETRO",
                badgeClass: "pg-cartridge-badge",
                title: "2D Dungeon Crawler",
                description: "Single-screen Zelda-style 2D dungeon room. Crisp pixel art, sword slash arc, hit-stop, golden key, locked chest, particles & chiptune SFX.",
                playLabel: "▶ Play 2D",
                playClass: "pg-play-btn",
                thumbPath: DungeonCartridgeGenerator.Thumb2DPath,
                onPlay: () => PocketGridCartridgeService.PlayCartridge(dungeonDb ?? DungeonCartridgeGenerator.GenerateAll(), is3D: false),
                onEdit: () => { SetDatabase(dungeonDb ?? DungeonCartridgeGenerator.GenerateAll(), false); activeTab = PocketGridTab.Map; RebuildAll(); }));

            grid.Add(BuildCartridgeCard(
                badge: "GAME DEMO 2  ·  3D REMIX",
                badgeClass: "pg-cartridge-badge-3d",
                title: "3D Dungeon Crawler",
                description: "THE SAME GRID DATA remixed in 3D! Dynamic flickering torches, 3D knight & slimes, heavy multi-axis camera shakes & lush 3D VFX bursts.",
                playLabel: "▶ Play 3D",
                playClass: "pg-play-3d-btn",
                thumbPath: DungeonCartridgeGenerator.Thumb3DPath,
                onPlay: () => PocketGridCartridgeService.PlayCartridge(dungeonDb ?? DungeonCartridgeGenerator.GenerateAll(), is3D: true),
                onEdit: () => { SetDatabase(dungeonDb ?? DungeonCartridgeGenerator.GenerateAll(), false); activeTab = PocketGridTab.Map; RebuildAll(); }));

            grid.Add(BuildCartridgeCard(
                badge: "GAME DEMO 3  ·  FUNKY PUZZLE",
                badgeClass: "pg-cartridge-badge-funky",
                title: "SokoBanana",
                description: "Funky banana Sokoban! Push juicy banana crates onto golden targets with squash-and-stretch bounces, pop sounds & Z-Undo.",
                playLabel: "▶ Play SokoBanana",
                playClass: "pg-play-btn",
                thumbPath: SokoBananaCartridgeGenerator.ThumbPath,
                onPlay: () => PocketGridCartridgeService.PlayCartridge(sokoDb ?? SokoBananaCartridgeGenerator.GenerateAll(), is3D: false),
                onEdit: () => { SetDatabase(sokoDb ?? SokoBananaCartridgeGenerator.GenerateAll(), false); activeTab = PocketGridTab.Map; RebuildAll(); }));

            // Blank Cartridge creator card
            var blank = new VisualElement();
            blank.AddToClassList("pg-cartridge-card-dashed");
            blank.Add(StudioBrand.Label("+ New Blank Cartridge", "pg-cartridge-title", StudioBrand.Heading));
            blank.Add(StudioBrand.Label("Creates a playable 12×8 room with Hero, Walls, Key, Chest & Slime — ready for 2D & 3D!", "pg-cartridge-desc"));
            var nameInput = new TextField { value = "MyCartridge" };
            nameInput.style.marginBottom = 8;
            blank.Add(nameInput);
            blank.Add(StudioBrand.Button("Create & Open Map", () =>
            {
                var created = PocketGridCartridgeService.CreateBlankCartridge(nameInput.value);
                SetDatabase(created, false);
                activeTab = PocketGridTab.Map;
                RebuildAll();
            }, true));
            grid.Add(blank);

            // User Custom Cartridges section
            var customCarts = PocketGridCartridgeService.FindAllCartridges()
                .Where(c =>
                {
                    string p = AssetDatabase.GetAssetPath(c);
                    return p != DungeonCartridgeGenerator.DatabasePath && p != SokoBananaCartridgeGenerator.DatabasePath;
                }).ToList();

            if (customCarts.Count > 0)
            {
                scroll.Add(StudioBrand.Label("Your Cartridges", "pg-hub-heading", StudioBrand.Heading));
                var customGrid = new VisualElement();
                customGrid.AddToClassList("pg-cartridge-grid");
                foreach (var c in customCarts)
                {
                    var captured = c;
                    customGrid.Add(BuildCartridgeCard(
                        badge: captured.cartridgeMode == CartridgeMode.Puzzle2D ? "CUSTOM  ·  PUZZLE" : "CUSTOM  ·  2D & 3D",
                        badgeClass: "pg-cartridge-badge",
                        title: captured.gameTitle,
                        description: string.IsNullOrEmpty(captured.description) ? $"{captured.levels.Count} room(s) ready to play." : captured.description,
                        playLabel: "▶ Play 2D",
                        playClass: "pg-play-btn",
                        thumbPath: captured.thumbnailPath,
                        onPlay: () => PocketGridCartridgeService.PlayCartridge(captured, is3D: false),
                        onEdit: () => { SetDatabase(captured, false); activeTab = PocketGridTab.Map; RebuildAll(); }));
                }
                scroll.Add(customGrid);
            }

            // Status Footer
            var footer = new VisualElement();
            footer.AddToClassList("pg-status-footer");
            AddStatusPill(footer, "Unity 6 Ready", true, "UI Toolkit editor and runtime are ready.");

            var packages = PackageInfo.GetAllRegisteredPackages();
            bool hasInput = packages.Any(p => p.name == "com.unity.inputsystem");
#if ENABLE_INPUT_SYSTEM
            bool inputActive = hasInput;
#else
            bool inputActive = false;
#endif
            AddStatusPill(footer, inputActive ? "Input Ready" : "Input Setup Needed", inputActive,
                inputActive ? "New Input System is active." : "Enable New Input System in Project Settings > Player.");

            bool urpActive = GraphicsSettings.currentRenderPipeline != null &&
                GraphicsSettings.currentRenderPipeline.GetType().Name.Contains("UniversalRenderPipelineAsset");
            AddStatusPill(footer, urpActive ? "URP Ready" : "URP Setup Needed", urpActive,
                urpActive ? "Universal Render Pipeline is active." : "Assign a URP asset in Project Settings > Graphics.");

            var spacer = new VisualElement();
            spacer.style.flexGrow = 1;
            footer.Add(spacer);

            footer.Add(StudioBrand.Button("Rebuild All Demos", () =>
            {
                DungeonCartridgeGenerator.GenerateAll();
                SokoBananaCartridgeGenerator.GenerateAll();
                RebuildAll();
            }, false, "Generate or refresh all 3 PocketGrid starter cartridges and playable scenes"));

            var guideBtn = StudioBrand.Button("📖 Interactive Guide", () => PocketGridGuideWindow.Open(), false);
            guideBtn.AddToClassList("pg-link-btn");
            footer.Add(guideBtn);

            tabBodyHost.Add(footer);
        }

        private VisualElement BuildCartridgeCard(
            string badge,
            string badgeClass,
            string title,
            string description,
            string playLabel,
            string playClass,
            string thumbPath,
            Action onPlay,
            Action onEdit)
        {
            var card = new VisualElement();
            card.AddToClassList("pg-cartridge-card");

            var top = new VisualElement();
            var thumbWrap = new VisualElement();
            thumbWrap.AddToClassList("pg-cartridge-thumb");
            var tex = !string.IsNullOrEmpty(thumbPath) ? AssetDatabase.LoadAssetAtPath<Texture2D>(thumbPath) : null;
            var thumbImage = new Image { image = tex != null ? tex : StudioBrand.Mark, scaleMode = ScaleMode.ScaleAndCrop };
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

            actions.Add(StudioBrand.Button("Open Map", onEdit, false, "Open this cartridge's grid in 1. Map Blockout"));
            card.Add(actions);
            return card;
        }

        private static void AddStatusPill(VisualElement footer, string text, bool ok, string tooltip)
        {
            var pill = StudioBrand.Label((ok ? "✓ " : "! ") + text, "pg-status-pill", StudioBrand.Mono);
            if (!ok) pill.AddToClassList("pg-status-pill-warn");
            pill.tooltip = tooltip;
            footer.Add(pill);
        }

        // =========================================================================
        // TAB 1: MAP BLOCKOUT
        // =========================================================================

        private void BuildMapTab()
        {
            if (currentLevel == null && database != null && database.levels.Count > 0)
                currentLevel = database.levels.FirstOrDefault(l => l != null);

            // Compact Cartridge / Room / Grid Size / Tools bar
            var topBar = new VisualElement();
            topBar.AddToClassList("ttgs-toolbar");

            topBar.Add(StudioBrand.Label("Cartridge", "ttgs-toolbar-label", StudioBrand.Mono));
            var dbField = new ObjectField { objectType = typeof(GameDatabase), allowSceneObjects = false, value = database };
            dbField.style.width = 180;
            dbField.RegisterValueChangedCallback(evt => SetDatabase(evt.newValue as GameDatabase));
            topBar.Add(dbField);

            if (database != null)
            {
                var rooms = database.levels.Where(l => l != null).ToList();
                if (rooms.Count > 0)
                {
                    if (currentLevel == null || !rooms.Contains(currentLevel)) currentLevel = rooms[0];
                    topBar.Add(StudioBrand.Label("Room", "ttgs-toolbar-label", StudioBrand.Mono));
                    var roomPopup = new PopupField<LevelDefinition>(rooms, currentLevel, l => l.displayName, l => l.displayName);
                    roomPopup.style.width = 140;
                    roomPopup.RegisterValueChangedCallback(evt => { currentLevel = evt.newValue; RebuildTabBody(); });
                    topBar.Add(roomPopup);
                }

                topBar.Add(StudioBrand.Button("+ Room", () =>
                {
                    currentLevel = PocketGridCartridgeService.CreateRoom(database);
                    RebuildTabBody();
                }, false, "Add a new empty Room to this Cartridge"));

                if (currentLevel != null)
                {
                    var colsField = new IntegerField { value = currentLevel.columns, tooltip = "Grid Columns (Width)" };
                    colsField.style.width = 46;
                    colsField.RegisterValueChangedCallback(evt =>
                    {
                        Undo.RecordObject(currentLevel, "Resize Room Width");
                        currentLevel.columns = Mathf.Clamp(evt.newValue, 4, 64);
                        EditorUtility.SetDirty(currentLevel);
                        gridView?.Bind(currentLevel, database);
                    });

                    var rowsField = new IntegerField { value = currentLevel.rows, tooltip = "Grid Rows (Height)" };
                    rowsField.style.width = 46;
                    rowsField.RegisterValueChangedCallback(evt =>
                    {
                        Undo.RecordObject(currentLevel, "Resize Room Height");
                        currentLevel.rows = Mathf.Clamp(evt.newValue, 4, 64);
                        EditorUtility.SetDirty(currentLevel);
                        gridView?.Bind(currentLevel, database);
                    });

                    topBar.Add(StudioBrand.Label("Size", "ttgs-toolbar-label", StudioBrand.Mono));
                    topBar.Add(colsField);
                    topBar.Add(StudioBrand.Label("×", "ttgs-toolbar-label", StudioBrand.Mono));
                    topBar.Add(rowsField);
                }
            }

            var spacer = new VisualElement();
            spacer.style.flexGrow = 1;
            topBar.Add(spacer);

            selectBtn = StudioBrand.Button("Select", () => SetTool(LevelEditTool.Select), false, "Select a Block (1 or Esc)", LevelGizmos.Icon("Select-16"));
            paintBtn = StudioBrand.Button("Paint", () => SetTool(LevelEditTool.Paint), false, "Paint chosen Block (2)", LevelGizmos.Icon("Paint-16"));
            eraseBtn = StudioBrand.Button("Erase", () => SetTool(LevelEditTool.Erase), false, "Erase Blocks (3)", LevelGizmos.Icon("Erase-16"));
            topBar.Add(selectBtn);
            topBar.Add(paintBtn);
            topBar.Add(eraseBtn);

            tabBodyHost.Add(topBar);

            // 3-Column PICO-8 Layout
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

            tabBodyHost.Add(body);

            session.Bind(database, currentLevel);
            RefreshToolButtons();
            RebuildPalette();
            gridView.Bind(currentLevel, database);
            RebuildMapRightInspector();
            RefreshCoachBar();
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
            if (activeTab != PocketGridTab.Map) return;
            gridView?.Refresh();
            RefreshToolButtons();
            RebuildMapRightInspector();
        }

        private void OnSessionChanged()
        {
            if (activeTab != PocketGridTab.Map) return;
            gridView?.Refresh();
            RebuildPalette();
            RefreshCoachBar();
        }

        private void RebuildPalette()
        {
            if (paletteScroll == null) return;
            paletteScroll.Clear();

            if (database == null)
            {
                paletteScroll.Add(StudioBrand.Label("Open a Cartridge from the Hub to start painting Blocks!", "pg-help-body"));
                paletteScroll.Add(StudioBrand.Button("Go to Hub", () => { activeTab = PocketGridTab.Hub; RebuildAll(); }, true));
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

                    tile.RegisterCallback<PointerEnterEvent>(evt => richTooltip?.Show(captured, evt.position, rootVisualElement.worldBound));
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
                            RebuildMapRightInspector();
                        }
                    });

                    grid.Add(tile);
                }

                paletteScroll.Add(grid);
            }
        }

        private void RebuildMapRightInspector()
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
                    "Click any Block tile on the left to paint it onto the grid. Right-click a Block for its 30s guide. Keys 1/2/3 switch tools.",
                    "pg-help-body"));
                rightPane.Add(roomCard);
                return;
            }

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

            var rulesBtn = StudioBrand.Button("Edit Stats & Rules →", () =>
            {
                selectedBlock = targetDef;
                activeTab = PocketGridTab.Blocks;
                RebuildAll();
            }, false);
            rulesBtn.AddToClassList("pg-link-btn");
            rulesBtn.style.marginTop = 8;
            card.Add(rulesBtn);
            rightPane.Add(card);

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

        private void RefreshCoachBar()
        {
            if (coachBar == null) return;
            coachBar.Clear();
            coachBar.RemoveFromClassList("pg-coach-bar-warn");

            if (database == null || currentLevel == null)
            {
                coachBar.Add(StudioBrand.Label("Tip: Pick a Cartridge from the Hub to start editing.", "pg-coach-text"));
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
                if (d.Kind == HotspotKind.Trigger || d.Kind == HotspotKind.Interactable) goalCount++;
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
                        RebuildMapRightInspector();
                    }, true));
                }
            }
            else if (goalCount == 0)
            {
                coachBar.AddToClassList("pg-coach-bar-warn");
                coachBar.Add(StudioBrand.Label("Level Coach: Add a Chest, Door, or Portal Block so players have a goal.", "pg-coach-text"));
            }
            else
            {
                coachBar.Add(StudioBrand.Label(
                    $"✓ Room ready! ({currentLevel.placements.Count} Blocks placed · Click Play above to test)",
                    "pg-coach-text"));
            }
        }

        // =========================================================================
        // TAB 2: BLOCKS & RULES
        // =========================================================================

        private void BuildBlocksTab()
        {
            var split = new TwoPaneSplitView(0, 260f, TwoPaneSplitViewOrientation.Horizontal);
            split.style.flexGrow = 1;

            var listPane = new ScrollView();
            listPane.AddToClassList("pg-palette-pane");

            var detailPane = new ScrollView();
            detailPane.style.paddingTop = 14;
            detailPane.style.paddingLeft = 18;
            detailPane.style.paddingRight = 18;

            split.Add(listPane);
            split.Add(detailPane);
            tabBodyHost.Add(split);

            if (database == null)
            {
                detailPane.Add(StudioBrand.Label("No Cartridge loaded. Open or create a Cartridge in the Hub first.", "pg-help-body"));
                detailPane.Add(StudioBrand.Button("Go to Hub", () => { activeTab = PocketGridTab.Hub; RebuildAll(); }, true));
                return;
            }

            // + New Block quick creator
            listPane.Add(StudioBrand.Label("ADD NEW BLOCK", "pg-palette-group-title", StudioBrand.Mono));
            var addRow = new VisualElement();
            addRow.style.flexDirection = FlexDirection.Row;
            addRow.style.flexWrap = Wrap.Wrap;
            addRow.style.marginBottom = 10;
            AddNewBlockBtn(addRow, "+ Wall", HotspotKind.Obstacle);
            AddNewBlockBtn(addRow, "+ Enemy", HotspotKind.Enemy);
            AddNewBlockBtn(addRow, "+ Loot", HotspotKind.Pickable);
            AddNewBlockBtn(addRow, "+ Chest", HotspotKind.Interactable);
            AddNewBlockBtn(addRow, "+ Portal", HotspotKind.Trigger);
            listPane.Add(addRow);

            var blocks = database.AllHotspots().Where(h => h != null).ToList();
            if (selectedBlock == null || !blocks.Contains(selectedBlock))
                selectedBlock = blocks.FirstOrDefault();

            listPane.Add(StudioBrand.Label("CARTRIDGE BLOCKS", "pg-palette-group-title", StudioBrand.Mono));
            foreach (var b in blocks)
            {
                var captured = b;
                var btn = StudioBrand.Button(
                    captured.displayName,
                    () => { selectedBlock = captured; RebuildTabBody(); },
                    primary: captured == selectedBlock,
                    tooltip: BlockHelpCatalog.ForDefinition(captured).ShortSummary,
                    icon: HotspotEditorStyle.Icon(captured));
                btn.style.unityTextAlign = TextAnchor.MiddleLeft;
                btn.style.justifyContent = Justify.FlexStart;
                btn.style.marginBottom = 4;
                listPane.Add(btn);
            }

            if (selectedBlock != null) RenderBlockRules(detailPane, selectedBlock);
        }

        private void AddNewBlockBtn(VisualElement parent, string label, HotspotKind kind)
        {
            var btn = StudioBrand.Button(label, () =>
            {
                selectedBlock = PocketGridCartridgeService.CreateBlock(database, kind);
                RebuildTabBody();
            }, false);
            btn.style.marginRight = 4;
            btn.style.marginBottom = 4;
            parent.Add(btn);
        }

        private static void RenderBlockRules(VisualElement detailPane, HotspotDefinition def)
        {
            var tip = BlockHelpCatalog.ForDefinition(def);
            detailPane.Add(StudioBrand.Label(tip.RoleBadge, "pg-tooltip-badge", StudioBrand.Mono));
            detailPane.Add(StudioBrand.Label(def.displayName, "pg-hub-heading", StudioBrand.Heading));
            detailPane.Add(StudioBrand.Label(tip.ShortSummary, "pg-hub-sub"));

            var card = new VisualElement();
            card.AddToClassList("pg-card");
            card.Add(StudioBrand.Label("Core Gameplay Rules", "pg-card-title", StudioBrand.Heading));

            var nameField = new TextField("Block Name") { value = def.displayName };
            nameField.RegisterValueChangedCallback(e => { Undo.RecordObject(def, "Edit Block"); def.displayName = e.newValue; EditorUtility.SetDirty(def); });
            card.Add(nameField);

            var descField = new TextField("Tooltip Description") { value = def.description ?? "", multiline = true };
            descField.RegisterValueChangedCallback(e => { Undo.RecordObject(def, "Edit Block"); def.description = e.newValue; EditorUtility.SetDirty(def); });
            card.Add(descField);

            switch (def)
            {
                case PlayerDefinition p:
                    AddIntField(card, "Max Health", p.maxHealth, v => p.maxHealth = Mathf.Max(1, v), p);
                    AddFloatField(card, "Move Speed", p.moveSpeed, v => p.moveSpeed = Mathf.Max(0.5f, v), p);
                    AddIntField(card, "Sword Damage", p.attackDamage, v => p.attackDamage = Mathf.Max(1, v), p);
                    break;
                case EnemyDefinition e:
                    AddIntField(card, "Health", e.maxHealth, v => e.maxHealth = Mathf.Max(1, v), e);
                    AddFloatField(card, "Chase Speed", e.moveSpeed, v => e.moveSpeed = Mathf.Max(0.5f, v), e);
                    AddIntField(card, "Contact Damage", e.contactDamage, v => e.contactDamage = Mathf.Max(0, v), e);
                    AddIntField(card, "Coin Reward", e.rewardCoins, v => e.rewardCoins = Mathf.Max(0, v), e);
                    break;
                case PickableDefinition pk:
                    AddIntField(card, "Amount", pk.amount, v => pk.amount = Mathf.Max(1, v), pk);
                    var keyField = new TextField("Item / Key ID") { value = pk.itemKey ?? "" };
                    keyField.RegisterValueChangedCallback(e => { Undo.RecordObject(pk, "Edit Block"); pk.itemKey = e.newValue; EditorUtility.SetDirty(pk); });
                    card.Add(keyField);
                    break;
                case InteractableDefinition ia:
                    var reqKey = new TextField("Required Key ID (empty = unlocked)") { value = ia.requiredKeyId ?? "" };
                    reqKey.RegisterValueChangedCallback(e => { Undo.RecordObject(ia, "Edit Block"); ia.requiredKeyId = e.newValue; EditorUtility.SetDirty(ia); });
                    card.Add(reqKey);
                    break;
                case ObstacleDefinition obs:
                    var solidToggle = new Toggle("Solid (Blocks Movement)") { value = obs.isSolid };
                    solidToggle.RegisterValueChangedCallback(e => { Undo.RecordObject(obs, "Edit Block"); obs.isSolid = e.newValue; EditorUtility.SetDirty(obs); });
                    card.Add(solidToggle);
                    break;
            }

            detailPane.Add(card);

            var adv = new Foldout { text = "Advanced Inspector (optional)", value = false };
            adv.Add(new InspectorElement(def));
            detailPane.Add(adv);
        }

        private static void AddIntField(VisualElement parent, string label, int initial, Action<int> setter, UnityEngine.Object target)
        {
            var field = new IntegerField(label) { value = initial };
            field.RegisterValueChangedCallback(e =>
            {
                Undo.RecordObject(target, "Edit Block Rule");
                setter(e.newValue);
                EditorUtility.SetDirty(target);
            });
            parent.Add(field);
        }

        private static void AddFloatField(VisualElement parent, string label, float initial, Action<float> setter, UnityEngine.Object target)
        {
            var field = new FloatField(label) { value = initial };
            field.RegisterValueChangedCallback(e =>
            {
                Undo.RecordObject(target, "Edit Block Rule");
                setter(e.newValue);
                EditorUtility.SetDirty(target);
            });
            parent.Add(field);
        }

        // =========================================================================
        // TAB 3: JUICE & FX
        // =========================================================================

        private void BuildJuiceTab()
        {
            var scroll = new ScrollView();
            scroll.AddToClassList("pg-hub-scroll");
            tabBodyHost.Add(scroll);

            scroll.Add(StudioBrand.Label("2D & 3D Visual Swaps + Juice", "pg-hub-heading", StudioBrand.Heading));
            scroll.Add(StudioBrand.Label(
                "Each Block holds BOTH a 2D Retro Prefab and a 3D Prefab. Swap art, apply 1-click Juice Presets, or test SFX without touching your map!",
                "pg-hub-sub"));

            if (database == null)
            {
                scroll.Add(StudioBrand.Button("Go to Hub", () => { activeTab = PocketGridTab.Hub; RebuildAll(); }, true));
                return;
            }

            // Juice Presets + SFX Tester
            var palettes = AssetDatabase.FindAssets("t:PrototypeFeedbackPaletteSO")
                .Select(g => AssetDatabase.LoadAssetAtPath<PrototypeFeedbackPaletteSO>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(p => p != null)
                .ToList();

            if (palettes.Count > 0)
            {
                var presetCard = new VisualElement();
                presetCard.AddToClassList("pg-card");
                presetCard.Add(StudioBrand.Label("1-Click Juice Presets & SFX Preview", "pg-card-title", StudioBrand.Heading));

                foreach (var pal in palettes)
                {
                    var capturedPal = pal;
                    var row = new VisualElement();
                    row.style.flexDirection = FlexDirection.Row;
                    row.style.alignItems = Align.Center;
                    row.style.flexWrap = Wrap.Wrap;
                    row.style.marginBottom = 8;

                    var lbl = StudioBrand.Label(capturedPal.name, "pg-status-pill", StudioBrand.Mono);
                    lbl.style.marginRight = 8;
                    row.Add(lbl);

                    row.Add(StudioBrand.Button("Retro Crisp", () => PocketGridCartridgeService.ApplyJuicePreset(capturedPal, "Retro Crisp")));
                    row.Add(StudioBrand.Button("Heavy 3D", () => PocketGridCartridgeService.ApplyJuicePreset(capturedPal, "Heavy 3D")));
                    row.Add(StudioBrand.Button("Funky Bounce", () => PocketGridCartridgeService.ApplyJuicePreset(capturedPal, "Funky Bounce")));

                    var sampleClip = capturedPal.onEnemyHit?.audioCue?.PickClip()
                        ?? capturedPal.onPickupCoin?.audioCue?.PickClip()
                        ?? capturedPal.onInteractSuccess?.audioCue?.PickClip();

                    if (sampleClip != null)
                    {
                        row.Add(StudioBrand.Button("▶ Test SFX", () => PocketGridCartridgeService.PreviewAudioClip(sampleClip), true));
                    }

                    presetCard.Add(row);
                }
                scroll.Add(presetCard);
            }

            // 2D / 3D Prefab Swap Cards
            scroll.Add(StudioBrand.Label("Block Visuals (2D & 3D Prefabs)", "pg-hub-heading", StudioBrand.Heading));
            foreach (var def in database.AllHotspots().Where(h => h != null))
            {
                var captured = def;
                var card = new VisualElement();
                card.AddToClassList("pg-card");

                var headerRow = new VisualElement();
                headerRow.style.flexDirection = FlexDirection.Row;
                headerRow.style.alignItems = Align.Center;
                headerRow.style.marginBottom = 6;

                Texture iconTex = HotspotEditorStyle.Icon(captured);
                if (iconTex != null)
                {
                    var img = new Image { image = iconTex, scaleMode = ScaleMode.ScaleToFit };
                    img.style.width = 24;
                    img.style.height = 24;
                    img.style.marginRight = 8;
                    headerRow.Add(img);
                }

                headerRow.Add(StudioBrand.Label($"{captured.displayName}  ({PocketGridVocabulary.KindLabel(captured.Kind)})", "pg-card-title", StudioBrand.Heading));
                card.Add(headerRow);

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

                scroll.Add(card);
            }
        }
    }
}
#endif
