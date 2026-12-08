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
        Juice = 3,
        Settings = 4
    }

    /// <summary>
    /// Unified PICO-8 inspired PocketGrid Lite Studio window.
    /// Houses Hub, 1. Map Blockout, 2. Blocks & Rules, 3. Juice & FX, and Beginner Settings
    /// with contextual Play 2D / Play 3D buttons, a first-time Big-Arrow Walkthrough, and creator contacts.
    /// </summary>
    public sealed class PocketGridStudioWindow : EditorWindow
    {
        [SerializeField] private PocketGridTab activeTab = PocketGridTab.Hub;
        [SerializeField] private GameDatabase database;
        [SerializeField] private LevelDefinition currentLevel;
        [SerializeField] private HotspotDefinition selectedBlock;

        private readonly LevelEditingSession session = new LevelEditingSession();
        private VisualElement navBarHost;
        private VisualElement playBannerHost;
        private VisualElement tabBodyHost;
        private RichTooltipOverlay richTooltip;
        private PocketGridTutorialOverlay tutorialOverlay;

        // Tutorial spotlight target refs
        private Button hubTabBtn;
        private Button mapTabBtn;
        private Button blocksTabBtn;
        private Button juiceTabBtn;
        private Button settingsTabBtn;
        private VisualElement playButtonsHost;
        private VisualElement firstTwoGamesHost;
        private VisualElement blocksRulesHost;
        private VisualElement juiceSpotlightHost;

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

        [MenuItem("Tools/PocketGrid/Restart Beginner Tutorial", false, 35)]
        public static void StartBeginnerTour()
        {
            var win = GetWindow<PocketGridStudioWindow>();
            win.titleContent = new GUIContent("PocketGrid Studio", StudioBrand.Mark);
            win.minSize = new Vector2(880, 560);
            if (win.database == null)
                win.SetDatabase(PocketGridCartridgeService.FindDefaultCartridge(), rebuildUi: false);
            win.activeTab = PocketGridTab.Hub;
            win.RebuildAll();
            win.Show();
            win.LaunchTutorialOverlay();
        }

        public static void NotifyPreferencesChanged()
        {
            if (!HasOpenInstances<PocketGridStudioWindow>()) return;
            var win = GetWindow<PocketGridStudioWindow>(utility: false, title: null, focus: false);
            win?.RebuildAll();
        }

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
            RebuildPlayModeBanner();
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

            playBannerHost = new VisualElement();
            root.Add(playBannerHost);

            tabBodyHost = new VisualElement();
            tabBodyHost.style.flexGrow = 1;
            tabBodyHost.style.flexDirection = FlexDirection.Column;
            root.Add(tabBodyHost);

            richTooltip = new RichTooltipOverlay();
            root.Add(richTooltip);

            tutorialOverlay = new PocketGridTutorialOverlay();
            root.Add(tutorialOverlay);

            if (database == null)
                database = PocketGridCartridgeService.FindDefaultCartridge();

            RebuildAll();

            // Auto-launch the big-arrow beginner walkthrough on first arrival!
            if (PocketGridPreferences.AutoStartTutorialOnFirstOpen && !PocketGridPreferences.TutorialCompleted)
            {
                root.schedule.Execute(LaunchTutorialOverlay).ExecuteLater(80);
            }
        }

        private void LaunchTutorialOverlay()
        {
            if (tutorialOverlay == null) return;

            var steps = new[]
            {
                new PocketGridTutorialOverlay.TutorialStep
                {
                    Badge = "WELCOME  ·  NO CODING NEEDED",
                    Title = "Welcome to PocketGrid Lite!",
                    Body = "New to Unity or game engines? Relax — you don't need to know any scary code or jargon here! " +
                           "This quick 60-second big-arrow tour walks through every module of PocketGrid, and ends by showing you your first two playable games (2D & 3D!).",
                    Tip = "PocketGrid Lite will remain FREE FOREVER <3 — and if you ever feel stuck, I provide FREE personal help with a PocketGrid license (plus Discord & Email support!).",
                    RequiredTab = PocketGridTab.Hub,
                    TargetProvider = null
                },
                new PocketGridTutorialOverlay.TutorialStep
                {
                    Badge = "MODULE 0  ·  CARTRIDGE HUB",
                    Title = "The Hub: Pick or Create a Game Cartridge",
                    Body = "Think of a 'Cartridge' like a Game Boy cartridge — it holds one complete game (its rooms, blocks, and art). " +
                           "From the Hub you can launch the 3 starter games in 1 click, or hit '+ New Blank Cartridge' to create your own playable 2D & 3D room.",
                    ArrowCaption = "Click 'Hub' anytime to switch games or start a brand-new Cartridge",
                    Tip = "Tip: Don't know a Unity word? Click '? Guide' → 'Plain-English Glossary' anytime!",
                    RequiredTab = PocketGridTab.Hub,
                    TargetProvider = () => hubTabBtn
                },
                new PocketGridTutorialOverlay.TutorialStep
                {
                    Badge = "MODULE 1  ·  1. MAP BLOCKOUT",
                    Title = "1. Map: Paint Your Room Like Graph Paper!",
                    Body = "Pick any Block tile on the left (Stone Wall, Hero, Slime, Golden Key, Chest, Exit Portal), then click & drag on the center grid to build your room! " +
                           "The green Level Coach bar at the bottom always tells you if your room is ready to play.",
                    ArrowCaption = "These chunky Block tiles are your paintbrushes — hover any tile for a quick tip!",
                    Tip = "Shortcuts: [1] Select · [2] Paint · [3] Erase · Right-click any Block tile for its 30s guide · Ctrl+Z / Cmd+Z to Undo!",
                    RequiredTab = PocketGridTab.Map,
                    TargetProvider = () => (VisualElement)paletteScroll ?? mapTabBtn
                },
                new PocketGridTutorialOverlay.TutorialStep
                {
                    Badge = "MODULE 2  ·  2. BLOCKS & SAFETY LOCK",
                    Title = "2. Blocks: Simple Rules + Beginner Safety Lock",
                    Body = "Want your Hero to run faster, Slimes to have more Health, or a Chest to require a Key? Edit those simple, safe numbers right here — zero coding!",
                    ArrowCaption = "Safe Gameplay Rules live here — and Unity's scary Advanced Inspector is LOCKED by default!",
                    Tip = "Beginner Safety Lock (ON by default): 'DO NOT let me look for Advanced Inspector' protects you from raw Unity parameters that CAN BREAK YOUR GAME! You can adjust it anytime in Settings.",
                    RequiredTab = PocketGridTab.Blocks,
                    TargetProvider = () => blocksRulesHost ?? blocksTabBtn
                },
                new PocketGridTutorialOverlay.TutorialStep
                {
                    Badge = "MODULE 3  ·  3. JUICE & FX",
                    Title = "3. Juice: Art Swaps, Screen Shake & Sound FX",
                    Body = "'Juice' is game-dev slang for screen shake, bouncy animations, sparkles, and sound effects! " +
                           "Here you can try 1-click presets (Retro Crisp, Heavy 3D, Funky Bounce), preview SFX, and swap each Block's 2D Sprite or 3D Model ('Prefab') without touching your map.",
                    ArrowCaption = "Try 1-click Juice Presets & ▶ Test SFX right inside the editor!",
                    Tip = "Because every Block holds BOTH a 2D Prefab and a 3D Prefab, one map automatically works in 2D and 3D!",
                    RequiredTab = PocketGridTab.Juice,
                    TargetProvider = () => juiceSpotlightHost ?? juiceTabBtn
                },
                new PocketGridTutorialOverlay.TutorialStep
                {
                    Badge = "PLAYTEST IN 1 CLICK",
                    Title = "The Play Bar: Test 2D or 3D Anytime!",
                    Body = "Whenever you want to try your changes, click ▶ Play 2D or ▶ Play 3D right here in the top-right corner! " +
                           "When you're done testing, click ■ Stop so Unity saves your next edits.",
                    ArrowCaption = "Green = 2D Retro Mode  ·  Orange = 3D Remix Mode!",
                    Tip = "Controls in Play Mode: WASD / Arrows to move · Space / Click to slash · Shift to dash · E to open chests · R to restart.",
                    RequiredTab = PocketGridTab.Hub,
                    TargetProvider = () => playButtonsHost
                },
                new PocketGridTutorialOverlay.TutorialStep
                {
                    Badge = "FIRST TWO GAMES  ·  2D & 3D MAGIC",
                    Title = "Meet Your First 2 Games: 2D & 3D Dungeon!",
                    Body = "Look right here at Game Demo 1 (2D Dungeon Crawler) and Game Demo 2 (3D Dungeon Crawler) — these two games are the heart of why PocketGrid is so cool!",
                    ArrowCaption = "BOTH games share the EXACT SAME grid — edit once, play in 2D AND 3D!",
                    RequiredTab = PocketGridTab.Hub,
                    TargetProvider = () => firstTwoGamesHost ?? hubTabBtn,
                    IsTwoGamesShowcase = true
                }
            };

            tutorialOverlay.Configure(
                steps,
                switchTabCallback: tab =>
                {
                    if (activeTab != tab)
                    {
                        activeTab = tab;
                        RebuildAll();
                    }
                },
                play2DCallback: () =>
                {
                    var dungeonDb = AssetDatabase.LoadAssetAtPath<GameDatabase>(DungeonCartridgeGenerator.DatabasePath)
                        ?? DungeonCartridgeGenerator.GenerateAll();
                    PocketGridCartridgeService.PlayCartridge(dungeonDb, is3D: false);
                },
                play3DCallback: () =>
                {
                    var dungeonDb = AssetDatabase.LoadAssetAtPath<GameDatabase>(DungeonCartridgeGenerator.DatabasePath)
                        ?? DungeonCartridgeGenerator.GenerateAll();
                    PocketGridCartridgeService.PlayCartridge(dungeonDb, is3D: true);
                },
                completedCallback: RebuildNavBar);

            tutorialOverlay.Start(0);
        }

        private void HandleShortcuts(KeyDownEvent evt)
        {
            if (tutorialOverlay != null && tutorialOverlay.IsOpen)
            {
                if (evt.keyCode == KeyCode.Escape)
                {
                    tutorialOverlay.Close(markCompleted: true);
                    evt.StopPropagation();
                }
                return;
            }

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
            RebuildPlayModeBanner();
            RebuildTabBody();
        }

        private void RebuildPlayModeBanner()
        {
            if (playBannerHost == null) return;
            playBannerHost.Clear();

            if (!EditorApplication.isPlaying) return;

            var banner = new VisualElement();
            banner.AddToClassList("pg-playmode-banner");
            banner.Add(StudioBrand.Label(
                "▶ Play Mode is running! Press ■ Stop before making permanent edits so Unity saves your changes.",
                "pg-playmode-banner-text"));
            var stopBtn = new Button(() => EditorApplication.isPlaying = false) { text = "■ Stop Playing" };
            stopBtn.AddToClassList("pg-play-3d-btn");
            banner.Add(stopBtn);
            playBannerHost.Add(banner);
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

            hubTabBtn = AddNavTab(bar, "Hub", PocketGridTab.Hub, "Pick a starter game or create a new blank Cartridge", StudioBrand.Icon("GameDatabase"));
            mapTabBtn = AddNavTab(bar, "1. Map", PocketGridTab.Map, "Paint Walls, Hero, Enemies, Keys & Portals onto your grid", StudioBrand.Icon("Levels"));
            blocksTabBtn = AddNavTab(bar, "2. Blocks", PocketGridTab.Blocks, "Edit simple gameplay rules (HP, speed, damage, keys)", StudioBrand.Icon("Items"));
            juiceTabBtn = AddNavTab(bar, "3. Juice", PocketGridTab.Juice, "Swap 2D/3D art, apply Juice presets, and preview SFX waveforms", StudioBrand.Icon("Feedback"));
            settingsTabBtn = AddNavTab(bar, "Settings", PocketGridTab.Settings, "Beginner Safety Lock (Hide Advanced Inspector) & comfort options", StudioBrand.Icon("Setup"));

            var spacer = new VisualElement();
            spacer.style.flexGrow = 1;
            bar.Add(spacer);

            if (database != null && activeTab != PocketGridTab.Hub && activeTab != PocketGridTab.Settings)
            {
                var cartTag = StudioBrand.Label(database.gameTitle, "pg-status-pill", StudioBrand.Mono);
                cartTag.style.marginRight = 6;
                cartTag.tooltip = "Currently loaded Cartridge (game project)";
                bar.Add(cartTag);
            }

            var tourBtn = StudioBrand.Button("Tour", LaunchTutorialOverlay, false, "Replay the big-arrow beginner walkthrough");
            tourBtn.AddToClassList("pg-link-btn");
            bar.Add(tourBtn);

            var guideBtn = StudioBrand.Button("? Guide", () => PocketGridGuideWindow.Open(), false, "Open 30-second recipes & the Plain-English Glossary");
            guideBtn.AddToClassList("pg-link-btn");
            bar.Add(guideBtn);

            var contactBtn = StudioBrand.Button("Help / Discord", PocketGridSupportWindow.Open, false, "Need help? Discord, Email & free help with a PocketGrid license!");
            contactBtn.AddToClassList("pg-discord-btn");
            bar.Add(contactBtn);

            playButtonsHost = new VisualElement();
            playButtonsHost.style.flexDirection = FlexDirection.Row;
            playButtonsHost.style.alignItems = Align.Center;

            bool playing = EditorApplication.isPlaying;
            bool isPuzzle = database != null && database.cartridgeMode == CartridgeMode.Puzzle2D;

            if (playing)
            {
                var stopBtn = new Button(() => EditorApplication.isPlaying = false) { text = "■ Stop" };
                stopBtn.AddToClassList("pg-play-3d-btn");
                playButtonsHost.Add(stopBtn);
            }
            else if (isPuzzle)
            {
                var playPuzzle = new Button(() => PocketGridCartridgeService.PlayCartridge(database, is3D: false))
                {
                    text = "▶ Play Puzzle",
                    tooltip = "Play this Puzzle Cartridge"
                };
                playPuzzle.AddToClassList("pg-play-btn");
                playButtonsHost.Add(playPuzzle);
            }
            else
            {
                var p2d = new Button(() => PocketGridCartridgeService.PlayCartridge(database, is3D: false))
                {
                    text = "▶ Play 2D",
                    tooltip = "Play the active Cartridge in 2D Retro mode"
                };
                p2d.AddToClassList("pg-play-btn");
                playButtonsHost.Add(p2d);

                var p3d = new Button(() => PocketGridCartridgeService.PlayCartridge(database, is3D: true))
                {
                    text = "▶ Play 3D",
                    tooltip = "Play the EXACT SAME grid in 3D Remix mode"
                };
                p3d.AddToClassList("pg-play-3d-btn");
                playButtonsHost.Add(p3d);
            }

            bar.Add(playButtonsHost);
            navBarHost.Add(bar);
        }

        private Button AddNavTab(VisualElement bar, string label, PocketGridTab tab, string tooltip, Texture icon = null)
        {
            var btn = new Button(() =>
            {
                activeTab = tab;
                richTooltip?.Hide();
                RebuildAll();
            })
            {
                tooltip = tooltip
            };
            btn.AddToClassList("pg-nav-tab");
            if (activeTab == tab) btn.AddToClassList("pg-nav-tab-active");

            if (icon != null)
            {
                var img = new Image { image = icon, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                img.AddToClassList("pg-nav-tab-icon");
                btn.Add(img);
                var lbl = new Label(label) { pickingMode = PickingMode.Ignore };
                btn.Add(lbl);
            }
            else
            {
                btn.text = label;
            }

            bar.Add(btn);
            return btn;
        }

        private void RebuildTabBody()
        {
            tabBodyHost.Clear();
            richTooltip?.Hide();
            firstTwoGamesHost = null;
            blocksRulesHost = null;
            juiceSpotlightHost = null;

            switch (activeTab)
            {
                case PocketGridTab.Hub: BuildHubTab(); break;
                case PocketGridTab.Map: BuildMapTab(); break;
                case PocketGridTab.Blocks: BuildBlocksTab(); break;
                case PocketGridTab.Juice: BuildJuiceTab(); break;
                case PocketGridTab.Settings: BuildSettingsTab(); break;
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

            var headingRow = new VisualElement();
            headingRow.style.flexDirection = FlexDirection.Row;
            headingRow.style.alignItems = Align.Center;
            headingRow.style.justifyContent = Justify.SpaceBetween;
            headingRow.style.flexWrap = Wrap.Wrap;
            headingRow.style.marginBottom = 4;

            headingRow.Add(StudioBrand.Label("Starter Cartridges", "pg-hub-heading", StudioBrand.Heading));

            var quickRow = new VisualElement();
            quickRow.AddToClassList("ttgs-row");
            var replayBtn = StudioBrand.Button("Start Big-Arrow Beginner Tour", LaunchTutorialOverlay, true,
                "Launch the visual walkthrough of every PocketGrid module + your first 2 games");
            quickRow.Add(replayBtn);
            var glossaryBtn = StudioBrand.Button("Plain-English Glossary", () => PocketGridGuideWindow.OpenTopic("glossary"), false,
                "Don't know a Unity word? Read simple everyday explanations here!");
            glossaryBtn.AddToClassList("pg-link-btn");
            quickRow.Add(glossaryBtn);
            headingRow.Add(quickRow);
            scroll.Add(headingRow);

            scroll.Add(StudioBrand.Label(
                "Click Play to test immediately, or Open Map to paint Blocks on the grid. " +
                "Game 1 (2D) and Game 2 (3D Remix) share the EXACT SAME grid data — edit once, play in 2D and 3D!",
                "pg-hub-sub"));

            // Highlight banner explaining why the first two games (2D & 3D) are so cool!
            if (PocketGridPreferences.ShowPlainEnglishHints)
            {
                var magicBox = new VisualElement();
                magicBox.AddToClassList("pg-magic-callout");
                magicBox.Add(StudioBrand.Label("WHY YOUR FIRST 2 GAMES ARE SO COOL  ·  1 GRID → 2 GAMES", "pg-free-badge", StudioBrand.Mono));
                magicBox.Add(StudioBrand.Label(
                    "Both '2D Dungeon Crawler' and '3D Dungeon Crawler' read the EXACT SAME single map grid! " +
                    "Try playing 2D first, then play 3D Remix — then open '1. Map', move a Slime or paint a wall, and watch BOTH games transform instantly!",
                    "pg-help-body"));
                scroll.Add(magicBox);
            }

            var grid = new VisualElement();
            grid.AddToClassList("pg-cartridge-grid");
            scroll.Add(grid);

            var dungeonDb = AssetDatabase.LoadAssetAtPath<GameDatabase>(DungeonCartridgeGenerator.DatabasePath);
            var sokoDb = AssetDatabase.LoadAssetAtPath<GameDatabase>(SokoBananaCartridgeGenerator.DatabasePath);

            // Group Game 1 (2D) and Game 2 (3D) together so the beginner tour can spotlight both!
            firstTwoGamesHost = new VisualElement();
            firstTwoGamesHost.AddToClassList("pg-two-games-group");

            firstTwoGamesHost.Add(BuildCartridgeCard(
                badge: "GAME DEMO 1  ·  2D RETRO",
                badgeClass: "pg-cartridge-badge",
                title: "2D Dungeon Crawler",
                description: "Single-screen Zelda-style 2D dungeon room. Crisp pixel art, sword slash arc, hit-stop, golden key, locked chest, particles & chiptune SFX.",
                playLabel: "▶ Play 2D",
                playClass: "pg-play-btn",
                thumbPath: DungeonCartridgeGenerator.Thumb2DPath,
                onPlay: () => PocketGridCartridgeService.PlayCartridge(dungeonDb ?? DungeonCartridgeGenerator.GenerateAll(), is3D: false),
                onEdit: () => { SetDatabase(dungeonDb ?? DungeonCartridgeGenerator.GenerateAll(), false); activeTab = PocketGridTab.Map; RebuildAll(); }));

            firstTwoGamesHost.Add(BuildCartridgeCard(
                badge: "GAME DEMO 2  ·  3D REMIX",
                badgeClass: "pg-cartridge-badge-3d",
                title: "3D Dungeon Crawler",
                description: "THE SAME GRID DATA remixed in 3D! Dynamic flickering torches, 3D knight & slimes, heavy multi-axis camera shakes & lush 3D VFX bursts.",
                playLabel: "▶ Play 3D",
                playClass: "pg-play-3d-btn",
                thumbPath: DungeonCartridgeGenerator.Thumb3DPath,
                onPlay: () => PocketGridCartridgeService.PlayCartridge(dungeonDb ?? DungeonCartridgeGenerator.GenerateAll(), is3D: true),
                onEdit: () => { SetDatabase(dungeonDb ?? DungeonCartridgeGenerator.GenerateAll(), false); activeTab = PocketGridTab.Map; RebuildAll(); }));

            grid.Add(firstTwoGamesHost);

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
            var nameInput = new TextField { value = "MyCartridge", tooltip = "Give your new mini-game a name!" };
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

            // Quick Controls Cheat Sheet for beginners
            var controlsCard = new VisualElement();
            controlsCard.AddToClassList("pg-card");
            controlsCard.Add(StudioBrand.Label("Quick Controls Cheat Sheet (In Play Mode)", "pg-card-title", StudioBrand.Heading));
            controlsCard.Add(StudioBrand.Label(
                "Move: WASD / Arrow Keys   ·   Sword Slash: Space / Left Click / J   ·   Dash: Shift / Right Click   ·   " +
                "Open Chest/Door: E   ·   Undo (SokoBanana): Z / Backspace   ·   Restart Room: R   ·   Pause & Volume: Esc",
                "pg-help-body"));
            scroll.Add(controlsCard);

            // Warm Creator Support & Contacts Banner right on the Hub!
            scroll.Add(PocketGridSupport.BuildSupportBannerCard());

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

            if (PocketGridPreferences.HideAdvancedInspector)
            {
                AddStatusPill(footer, "Safety Lock ON", true, "Advanced Inspector is safely hidden (toggle in ⚙ Settings).");
            }

            var spacer = new VisualElement();
            spacer.style.flexGrow = 1;
            footer.Add(spacer);

            footer.Add(StudioBrand.Button("Rebuild All Demos", () =>
            {
                if (PocketGridPreferences.ConfirmDestructiveActions)
                {
                    bool ok = EditorUtility.DisplayDialog(
                        "Rebuild All Starter Demos?",
                        "This refreshes the 3 starter demo cartridges (2D Dungeon, 3D Dungeon, SokoBanana) back to their default rooms.\n\nYour own custom cartridges will NOT be touched. Continue?",
                        "Yes, Rebuild Demos",
                        "Cancel");
                    if (!ok) return;
                }
                DungeonCartridgeGenerator.GenerateAll();
                SokoBananaCartridgeGenerator.GenerateAll();
                RebuildAll();
            }, false, "Generate or refresh all 3 PocketGrid starter cartridges and playable scenes"));

            var guideBtn = StudioBrand.Button("Interactive Guide", () => PocketGridGuideWindow.Open(), false);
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

                    tile.RegisterCallback<PointerEnterEvent>(evt =>
                    {
                        if (PocketGridPreferences.ShowRichHoverTooltips)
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
                AddRightPaneSupportCard();
                return;
            }

            var card = new VisualElement();
            card.AddToClassList("pg-card");

            var tip = BlockHelpCatalog.ForDefinition(targetDef);
            card.Add(StudioBrand.Label(tip.RoleBadge, "pg-tooltip-badge", StudioBrand.Mono));
            card.Add(StudioBrand.Label(targetDef.displayName, "pg-card-title", StudioBrand.Heading));

            var nameField = new TextField("Name") { value = targetDef.displayName, tooltip = "Display name of this Block in your palette" };
            nameField.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(targetDef, "Rename Block");
                targetDef.displayName = evt.newValue;
                EditorUtility.SetDirty(targetDef);
                RebuildPalette();
                gridView?.Refresh();
            });
            card.Add(nameField);

            var colorField = new ColorField("Grid Color") { value = targetDef.editorColor, showAlpha = false, tooltip = "Color tint shown on the map grid" };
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
                var labelField = new TextField("Cell Label") { value = p.overrideLabel ?? "", tooltip = "Optional custom note displayed on this specific cell" };
                labelField.RegisterValueChangedCallback(evt =>
                {
                    Undo.RecordObject(currentLevel, "Edit Cell Label");
                    p.overrideLabel = evt.newValue;
                    EditorUtility.SetDirty(currentLevel);
                    gridView?.Refresh();
                });
                card.Add(labelField);

                var enabledToggle = new Toggle("Active in Play Mode") { value = p.enabled, tooltip = "Uncheck to temporarily hide this Block when testing" };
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

            var guideRow = new VisualElement();
            guideRow.AddToClassList("ttgs-row");
            var docBtn = StudioBrand.Button("Open 30s Guide", () => PocketGridGuideWindow.OpenTopic(tip.GuideId), false);
            docBtn.AddToClassList("pg-link-btn");
            guideRow.Add(docBtn);

            var glossBtn = StudioBrand.Button("Glossary", () => PocketGridGuideWindow.OpenTopic("glossary"), false, "Plain-English definitions of Unity & PocketGrid words");
            glossBtn.AddToClassList("pg-link-btn");
            guideRow.Add(glossBtn);

            helpCard.Add(guideRow);
            rightPane.Add(helpCard);

            AddRightPaneSupportCard();
        }

        private void AddRightPaneSupportCard()
        {
            var sup = new VisualElement();
            sup.AddToClassList("pg-card");
            sup.Add(StudioBrand.Label("Stuck? Ask Me!", "pg-card-title", StudioBrand.Heading));
            sup.Add(StudioBrand.Label(
                "Lite is FREE FOREVER <3. Free personal help with a PocketGrid license!",
                "pg-beginner-hint"));
            sup.Add(PocketGridSupport.BuildCompactContactStrip(includeCopyButton: false));
            rightPane.Add(sup);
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

        private void RenderBlockRules(VisualElement detailPane, HotspotDefinition def)
        {
            bool hints = PocketGridPreferences.ShowPlainEnglishHints;
            var tip = BlockHelpCatalog.ForDefinition(def);
            detailPane.Add(StudioBrand.Label(tip.RoleBadge, "pg-tooltip-badge", StudioBrand.Mono));
            detailPane.Add(StudioBrand.Label(def.displayName, "pg-hub-heading", StudioBrand.Heading));
            detailPane.Add(StudioBrand.Label(tip.ShortSummary, "pg-hub-sub"));

            var card = new VisualElement();
            card.AddToClassList("pg-card");
            card.Add(StudioBrand.Label("Core Gameplay Rules (Safe to Edit!)", "pg-card-title", StudioBrand.Heading));

            var nameField = new TextField("Block Name") { value = def.displayName, tooltip = "Friendly name shown in the Map palette" };
            nameField.RegisterValueChangedCallback(e => { Undo.RecordObject(def, "Edit Block"); def.displayName = e.newValue; EditorUtility.SetDirty(def); });
            card.Add(nameField);

            var descField = new TextField("Tooltip Description") { value = def.description ?? "", multiline = true, tooltip = "Plain-English description shown when hovering this Block" };
            descField.RegisterValueChangedCallback(e => { Undo.RecordObject(def, "Edit Block"); def.description = e.newValue; EditorUtility.SetDirty(def); });
            card.Add(descField);

            switch (def)
            {
                case PlayerDefinition p:
                    AddIntField(card, "Max Health", p.maxHealth, v => p.maxHealth = Mathf.Max(1, v), p, "How many hits your Hero can take before Game Over.");
                    AddFloatField(card, "Move Speed", p.moveSpeed, v => p.moveSpeed = Mathf.Max(0.5f, v), p, "How fast your Hero runs (6.5 is a snappy default).");
                    AddIntField(card, "Sword Damage", p.attackDamage, v => p.attackDamage = Mathf.Max(1, v), p, "How much HP your Hero's sword takes off an Enemy per slash.");
                    break;
                case EnemyDefinition e:
                    AddIntField(card, "Health", e.maxHealth, v => e.maxHealth = Mathf.Max(1, v), e, "How many hits it takes to defeat this Enemy.");
                    AddFloatField(card, "Chase Speed", e.moveSpeed, v => e.moveSpeed = Mathf.Max(0.5f, v), e, "How fast this Enemy chases your Hero.");
                    AddIntField(card, "Contact Damage", e.contactDamage, v => e.contactDamage = Mathf.Max(0, v), e, "How much HP your Hero loses when bumping into this Enemy.");
                    AddIntField(card, "Coin Reward", e.rewardCoins, v => e.rewardCoins = Mathf.Max(0, v), e, "Coins dropped when this Enemy is defeated.");
                    break;
                case PickableDefinition pk:
                    AddIntField(card, "Amount", pk.amount, v => pk.amount = Mathf.Max(1, v), pk, "How many Coins, Hearts, or Keys this pickup gives.");
                    var keyField = new TextField("Item / Key ID") { value = pk.itemKey ?? "", tooltip = "A matching codeword like 'gold_key' that unlocks a Chest with the same Required Key ID" };
                    keyField.RegisterValueChangedCallback(e => { Undo.RecordObject(pk, "Edit Block"); pk.itemKey = e.newValue; EditorUtility.SetDirty(pk); });
                    card.Add(keyField);
                    if (hints)
                        card.Add(StudioBrand.Label("Tip: Key ID is just a matching codeword (e.g. 'gold_key'). Put the same word on a Chest to link them!", "pg-beginner-hint"));
                    break;
                case InteractableDefinition ia:
                    var reqKey = new TextField("Required Key ID (empty = unlocked)") { value = ia.requiredKeyId ?? "", tooltip = "Leave blank for an unlocked Chest, or enter a Key ID like 'gold_key'" };
                    reqKey.RegisterValueChangedCallback(e => { Undo.RecordObject(ia, "Edit Block"); ia.requiredKeyId = e.newValue; EditorUtility.SetDirty(ia); });
                    card.Add(reqKey);
                    if (hints)
                        card.Add(StudioBrand.Label("Tip: Leave empty if anyone can open it with [E], or type 'gold_key' to lock it until the Hero finds the Golden Key.", "pg-beginner-hint"));
                    break;
                case ObstacleDefinition obs:
                    var solidToggle = new Toggle("Solid (Blocks Movement)") { value = obs.isSolid, tooltip = "If checked, Hero & Enemies cannot walk through this Block" };
                    solidToggle.RegisterValueChangedCallback(e => { Undo.RecordObject(obs, "Edit Block"); obs.isSolid = e.newValue; EditorUtility.SetDirty(obs); });
                    card.Add(solidToggle);
                    if (hints)
                        card.Add(StudioBrand.Label("Tip: Checked = solid wall you bump into. Unchecked = decorative prop you can walk over!", "pg-beginner-hint"));
                    break;
            }

            blocksRulesHost = card;
            detailPane.Add(card);

            // Beginner Safety Lock: Hide raw Unity Advanced Inspector by default!
            if (PocketGridPreferences.HideAdvancedInspector)
            {
                var lockCard = new VisualElement();
                lockCard.AddToClassList("pg-card");
                lockCard.AddToClassList("pg-safety-card");
                lockCard.Add(StudioBrand.Label("BEGINNER SAFETY LOCK  ·  ACTIVE", "pg-tooltip-badge", StudioBrand.Mono));
                lockCard.Add(StudioBrand.Label("Advanced Unity Inspector Is Safely Hidden", "pg-card-title", StudioBrand.Heading));
                lockCard.Add(StudioBrand.Label(
                    "\"DO NOT let me look for Advanced Inspector\" is ON by default because raw Unity parameters CAN BREAK THE GAME if you do not know what exact parameter you are updating!\n" +
                    "Need a special tweak? Ask me on Discord/Email, or unlock it in ⚙ Settings once you feel confident.",
                    "pg-safety-note"));

                var lockRow = new VisualElement();
                lockRow.AddToClassList("ttgs-row");
                lockRow.style.marginTop = 6;
                lockRow.Add(StudioBrand.Button("Open ⚙ Settings", () =>
                {
                    activeTab = PocketGridTab.Settings;
                    RebuildAll();
                }, false));
                var askBtn = StudioBrand.Button("Ask on Discord / Email", PocketGridSupportWindow.Open, false);
                askBtn.AddToClassList("pg-discord-btn");
                lockRow.Add(askBtn);
                lockCard.Add(lockRow);

                detailPane.Add(lockCard);
            }
            else
            {
                var warnBox = new VisualElement();
                warnBox.AddToClassList("pg-caution-banner");
                warnBox.Add(StudioBrand.Label(
                    "Caution: Advanced Inspector is unlocked. Changing unknown raw Unity fields here CAN BREAK THE GAME! You can re-enable the Safety Lock anytime in ⚙ Settings.",
                    "pg-safety-note"));
                detailPane.Add(warnBox);

                var adv = new Foldout { text = "Advanced Inspector (Raw Unity Fields — Use With Care)", value = false };
                adv.Add(new InspectorElement(def));
                detailPane.Add(adv);
            }
        }

        private static void AddIntField(VisualElement parent, string label, int initial, Action<int> setter, UnityEngine.Object target, string hint = null)
        {
            var field = new IntegerField(label) { value = initial, tooltip = hint ?? "" };
            field.RegisterValueChangedCallback(e =>
            {
                Undo.RecordObject(target, "Edit Block Rule");
                setter(e.newValue);
                EditorUtility.SetDirty(target);
            });
            parent.Add(field);
            if (!string.IsNullOrEmpty(hint) && PocketGridPreferences.ShowPlainEnglishHints)
                parent.Add(StudioBrand.Label(hint, "pg-beginner-hint"));
        }

        private static void AddFloatField(VisualElement parent, string label, float initial, Action<float> setter, UnityEngine.Object target, string hint = null)
        {
            var field = new FloatField(label) { value = initial, tooltip = hint ?? "" };
            field.RegisterValueChangedCallback(e =>
            {
                Undo.RecordObject(target, "Edit Block Rule");
                setter(e.newValue);
                EditorUtility.SetDirty(target);
            });
            parent.Add(field);
            if (!string.IsNullOrEmpty(hint) && PocketGridPreferences.ShowPlainEnglishHints)
                parent.Add(StudioBrand.Label(hint, "pg-beginner-hint"));
        }

        // =========================================================================
        // TAB 3: JUICE & FX (VISUAL 3D / 2D / PARTICLES / AUDIO WAVEFORMS / POP-UP TYPOGRAPHY)
        // =========================================================================

        private int selectedJuicePaletteIndex;
        private int selectedJuiceCueIndex;

        private void BuildJuiceTab()
        {
            var scroll = new ScrollView();
            scroll.AddToClassList("pg-hub-scroll");
            tabBodyHost.Add(scroll);

            scroll.Add(StudioBrand.Label("Visual Studio: 3D Props, Particles, Audio Waves & Pop-Up Text", "pg-hub-heading", StudioBrand.Heading));
            scroll.Add(StudioBrand.Label(
                "Inspect every 3D prop, 2D sprite, live particle burst, and real audio waveform directly in visual tiles — plus customize popping feedback text ('+10!', 'HUGEE!') & character hit outlines!",
                "pg-hub-sub"));

            if (PocketGridPreferences.ShowPlainEnglishHints)
            {
                var explainCard = new VisualElement();
                explainCard.AddToClassList("pg-card");
                explainCard.Add(StudioBrand.Label(
                    "Plain English: Drag inside any 3D box to rotate it 360°! Click any Audio Waveform to hear it with a live playhead! " +
                    "Drag & drop a new 3D model, Sprite, Particle, or Sound directly onto any visual box (or click 'Pick') to swap it!",
                    "pg-beginner-hint"));
                scroll.Add(explainCard);
            }

            if (database == null)
            {
                scroll.Add(StudioBrand.Button("Go to Hub", () => { activeTab = PocketGridTab.Hub; RebuildAll(); }, true));
                return;
            }

            // 1. Visual Feedback Studio (Audio Waveform + Live 3D Particles + Pop-Up Text Typography + Hit Outline)
            var palettes = AssetDatabase.FindAssets("t:PrototypeFeedbackPaletteSO")
                .Select(g => AssetDatabase.LoadAssetAtPath<PrototypeFeedbackPaletteSO>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(p => p != null)
                .ToList();

            if (palettes.Count > 0)
            {
                selectedJuicePaletteIndex = Mathf.Clamp(selectedJuicePaletteIndex, 0, palettes.Count - 1);
                var activePalette = palettes[selectedJuicePaletteIndex];

                var studioCard = new VisualElement();
                studioCard.AddToClassList("pg-card");
                studioCard.Add(StudioBrand.Label("Feedback Studio: Audio Waveforms, 3D Particles, Pop-Up Text & Hit Outline", "pg-card-title", StudioBrand.Heading));

                // Palette selector + 1-click Juice Presets
                var topRow = new VisualElement();
                topRow.AddToClassList("ttgs-row");
                topRow.style.marginBottom = 8;

                if (palettes.Count > 1)
                {
                    var palPopup = new PopupField<PrototypeFeedbackPaletteSO>(
                        "Palette",
                        palettes,
                        activePalette,
                        p => p.name,
                        p => p.name);
                    palPopup.style.minWidth = 220;
                    palPopup.style.marginRight = 8;
                    palPopup.RegisterValueChangedCallback(evt =>
                    {
                        selectedJuicePaletteIndex = palettes.IndexOf(evt.newValue);
                        RebuildTabBody();
                    });
                    topRow.Add(palPopup);
                }
                else
                {
                    var lbl = StudioBrand.Label(activePalette.name, "pg-status-pill", StudioBrand.Mono);
                    lbl.style.marginRight = 8;
                    topRow.Add(lbl);
                }

                topRow.Add(StudioBrand.Button("Retro Crisp", () => { PocketGridCartridgeService.ApplyJuicePreset(activePalette, "Retro Crisp"); RebuildTabBody(); }, false, "Snappy, subtle retro camera shake & bounce"));
                topRow.Add(StudioBrand.Button("Heavy 3D", () => { PocketGridCartridgeService.ApplyJuicePreset(activePalette, "Heavy 3D"); RebuildTabBody(); }, false, "Big punchy 3D camera shake & heavy impact"));
                topRow.Add(StudioBrand.Button("Funky Bounce", () => { PocketGridCartridgeService.ApplyJuicePreset(activePalette, "Funky Bounce"); RebuildTabBody(); }, false, "Extra stretchy cartoon squash-and-stretch bounce"));
                studioCard.Add(topRow);

                // Feedback Event Selector Pills
                var cueEntries = new (string Label, FeedbackCueSO Cue)[]
                {
                    ("Enemy Hit", activePalette.onEnemyHit),
                    ("Enemy Defeated", activePalette.onEnemyDefeated),
                    ("Pickup Coin", activePalette.onPickupCoin),
                    ("Pickup Key", activePalette.onPickupKey),
                    ("Chest / Door Open", activePalette.onInteractSuccess),
                    ("Player Attack", activePalette.onPlayerAttack),
                    ("Player Dash", activePalette.onPlayerDash),
                    ("Exit Portal", activePalette.onTriggerActivated)
                }.Where(x => x.Cue != null).ToList();

                if (cueEntries.Count > 0)
                {
                    selectedJuiceCueIndex = Mathf.Clamp(selectedJuiceCueIndex, 0, cueEntries.Count - 1);

                    var pillRow = new VisualElement();
                    pillRow.AddToClassList("ttgs-row");
                    pillRow.style.marginBottom = 10;
                    for (int i = 0; i < cueEntries.Count; i++)
                    {
                        int capturedIdx = i;
                        var btn = StudioBrand.Button(
                            cueEntries[i].Label,
                            () => { selectedJuiceCueIndex = capturedIdx; RebuildTabBody(); },
                            primary: i == selectedJuiceCueIndex);
                        pillRow.Add(btn);
                    }
                    studioCard.Add(pillRow);

                    RenderFeedbackCueVisualEditor(studioCard, cueEntries[selectedJuiceCueIndex].Label, cueEntries[selectedJuiceCueIndex].Cue);

                    // Built-in 12-Clip SFX Soundbank Browser (Live Waveforms + 1-Click Assign!)
                    var activeCue = cueEntries[selectedJuiceCueIndex].Cue;
                    var bankFold = new Foldout
                    {
                        text = "Built-In SFX Soundbank (12 Ready-to-Use Audio Clips — Click Wave to Listen!)",
                        value = false,
                        tooltip = "Generate & audition 12 built-in retro/3D SFX clips with live waveforms and assign any of them in 1 click!"
                    };
                    bankFold.AddToClassList("pg-insp-foldout");
                    bankFold.style.marginTop = 10;
                    bankFold.style.borderLeftColor = PocketGridInspectorUI.AccentSky;

                    var bankHeader = new VisualElement();
                    bankHeader.AddToClassList("ttgs-row");
                    bankHeader.style.marginBottom = 8;
                    bankHeader.Add(StudioBrand.Button("Generate / Refresh 12 SFX Clips", () =>
                    {
                        PocketGridMediaSynth.EnsureDefaultSoundbank(forceRegenerate: true);
                        RebuildTabBody();
                    }, true, "Synthesize 12 crisp WAV clips in Assets/PocketGrid/AudioLibrary"));
                    bankFold.Add(bankHeader);

                    var soundbankClips = PocketGridMediaSynth.LoadSoundbankClips();
                    if (soundbankClips.Count == 0)
                    {
                        bankFold.Add(StudioBrand.Label(
                            "Click 'Generate / Refresh 12 SFX Clips' above to build the built-in PocketGrid SFX library (Coin Sparkle, Power-Up, Laser Zap, Heavy Explosion, Jump Boing, Sword Crit, Magic Portal, Chest Fanfare, Victory Jingle & more)!",
                            "pg-beginner-hint"));
                    }
                    else
                    {
                        var bankGrid = new VisualElement();
                        bankGrid.AddToClassList("pg-preview-pair-row");
                        foreach (var clip in soundbankClips)
                        {
                            var capturedClip = clip;
                            var itemWrap = new VisualElement();
                            itemWrap.style.width = 215;
                            itemWrap.style.marginRight = 8;
                            itemWrap.style.marginBottom = 8;

                            var wave = new AudioWaveformPreviewTile(capturedClip.name.Replace("SFX_", "").ToUpperInvariant(), capturedClip, null);
                            itemWrap.Add(wave);

                            if (activeCue != null && activeCue.audioCue != null)
                            {
                                var useBtn = StudioBrand.Button($"Use for {cueEntries[selectedJuiceCueIndex].Label}", () =>
                                {
                                    Undo.RecordObject(activeCue.audioCue, "Assign Soundbank SFX");
                                    activeCue.audioCue.clips = new[] { capturedClip };
                                    EditorUtility.SetDirty(activeCue.audioCue);
                                    PocketGridCartridgeService.PreviewAudioClip(capturedClip);
                                    RebuildTabBody();
                                }, false, $"Assign {capturedClip.name} to {cueEntries[selectedJuiceCueIndex].Label}");
                                useBtn.AddToClassList("pg-link-btn");
                                itemWrap.Add(useBtn);
                            }

                            bankGrid.Add(itemWrap);
                        }
                        bankFold.Add(bankGrid);
                    }
                    studioCard.Add(bankFold);
                }

                juiceSpotlightHost = studioCard;
                scroll.Add(studioCard);
            }

            // 2. Block Visuals Grid: 2D Sprite Tile + Interactive 3D Prop Viewport Side-by-Side!
            scroll.Add(StudioBrand.Label("Block Visuals (Live 2D Sprite & 3D Prop Cases)", "pg-hub-heading", StudioBrand.Heading));
            scroll.Add(StudioBrand.Label(
                "Every Block has a 2D case and a live 3D case. Drag inside any 3D case to spin it, or drag & drop a new Prefab onto any case!",
                "pg-hub-sub"));

            var blocksGrid = new VisualElement();
            blocksGrid.AddToClassList("pg-visual-blocks-grid");

            foreach (var def in database.AllHotspots().Where(h => h != null))
            {
                var captured = def;
                var card = new VisualElement();
                card.AddToClassList("pg-card");
                card.AddToClassList("pg-visual-block-card");

                var headerRow = new VisualElement();
                headerRow.style.flexDirection = FlexDirection.Row;
                headerRow.style.alignItems = Align.Center;
                headerRow.style.marginBottom = 8;

                Texture iconTex = HotspotEditorStyle.Icon(captured);
                if (iconTex != null)
                {
                    var img = new Image { image = iconTex, scaleMode = ScaleMode.ScaleToFit };
                    img.style.width = 22;
                    img.style.height = 22;
                    img.style.marginRight = 8;
                    headerRow.Add(img);
                }

                headerRow.Add(StudioBrand.Label(captured.displayName, "pg-card-title", StudioBrand.Heading));
                var kindBadge = StudioBrand.Label(PocketGridVocabulary.KindLabel(captured.Kind).ToUpperInvariant(), "pg-tooltip-badge", StudioBrand.Mono);
                kindBadge.style.marginLeft = 8;
                kindBadge.style.marginBottom = 0;
                headerRow.Add(kindBadge);
                card.Add(headerRow);

                // Side-by-side 2D Sprite Case + 3D Interactive Prop Case!
                var tilesRow = new VisualElement();
                tilesRow.AddToClassList("pg-preview-pair-row");

                var tile2D = new SpriteTexturePreviewTile(
                    "2D SPRITE",
                    captured.prefab2D,
                    typeof(GameObject),
                    newObj =>
                    {
                        Undo.RecordObject(captured, "Assign 2D Prefab");
                        captured.prefab2D = newObj as GameObject;
                        EditorUtility.SetDirty(captured);
                    },
                    previewHeight: 118f);
                tilesRow.Add(tile2D);

                var tile3D = new Interactive3DPreviewTile(
                    "3D PROP",
                    captured.prefab,
                    typeof(GameObject),
                    newObj =>
                    {
                        Undo.RecordObject(captured, "Assign 3D Prefab");
                        captured.prefab = newObj as GameObject;
                        EditorUtility.SetDirty(captured);
                    },
                    viewportHeight: 118f);
                tilesRow.Add(tile3D);

                card.Add(tilesRow);

                if (juiceSpotlightHost == null) juiceSpotlightHost = card;
                blocksGrid.Add(card);
            }

            scroll.Add(blocksGrid);
        }

        private static void RenderFeedbackCueVisualEditor(VisualElement parent, string eventName, FeedbackCueSO cue)
        {
            if (cue == null) return;

            // Top visual media row: Audio Waveform Tile + Live 3D Particle Viewport Tile!
            var mediaRow = new VisualElement();
            mediaRow.AddToClassList("pg-preview-pair-row");
            mediaRow.style.marginBottom = 10;

            AudioClip currentClip = cue.audioCue != null ? cue.audioCue.PickClip() : null;
            var waveTile = new AudioWaveformPreviewTile(
                $"AUDIO WAVE · {eventName.ToUpperInvariant()}",
                currentClip,
                cue.audioCue != null
                    ? newClip =>
                    {
                        Undo.RecordObject(cue.audioCue, "Change Audio Clip");
                        cue.audioCue.clips = newClip != null ? new[] { newClip } : Array.Empty<AudioClip>();
                        EditorUtility.SetDirty(cue.audioCue);
                    }
                    : (Action<AudioClip>)null);
            mediaRow.Add(waveTile);

            var vfxTile = new Interactive3DPreviewTile(
                "3D PARTICLES (LIVE)",
                cue.particlePrefab,
                typeof(ParticleSystem),
                newObj =>
                {
                    Undo.RecordObject(cue, "Change Particle Prefab");
                    cue.particlePrefab = newObj as ParticleSystem;
                    EditorUtility.SetDirty(cue);
                },
                viewportHeight: 118f);
            mediaRow.Add(vfxTile);

            parent.Add(mediaRow);

            // Pop-Up Feedback Typography & Live Preview Section!
            var popupBox = new VisualElement();
            popupBox.AddToClassList("pg-popup-studio-box");

            var popupHeader = new VisualElement();
            popupHeader.style.flexDirection = FlexDirection.Row;
            popupHeader.style.alignItems = Align.Center;
            popupHeader.style.justifyContent = Justify.SpaceBetween;
            popupHeader.style.marginBottom = 6;
            popupHeader.Add(StudioBrand.Label("Pop-Up Feedback Text (Above Characters)", "pg-card-title", StudioBrand.Heading));

            // Live Pop-Up Preview Stage
            var previewStage = new VisualElement();
            previewStage.AddToClassList("pg-popup-preview-stage");
            var previewLabel = new Label(string.IsNullOrWhiteSpace(cue.popupText) ? "+10!" : cue.popupText);
            previewLabel.AddToClassList("pg-popup-preview-label");
            previewStage.Add(previewLabel);

            void RefreshPopupPreview()
            {
                previewLabel.text = string.IsNullOrWhiteSpace(cue.popupText) ? "(no pop-up text)" : cue.popupText;
                previewLabel.style.fontSize = Mathf.Clamp(cue.popupFontSize, 14, 72);
                previewLabel.style.color = cue.popupTextColor;
                previewLabel.style.unityTextOutlineWidth = Mathf.Max(0f, cue.popupOutlineWidth);
                previewLabel.style.unityTextOutlineColor = cue.popupOutlineColor;
                previewLabel.style.unityFontDefinition = cue.popupFont != null
                    ? FontDefinition.FromFont(cue.popupFont)
                    : StyleKeyword.Null;
            }

            void AnimatePopupPreview()
            {
                RefreshPopupPreview();
                float peak = Mathf.Clamp(cue.popupBounceScale, 1.05f, 2.2f);
                previewLabel.style.scale = new Scale(new Vector2(peak, peak));
                previewLabel.schedule.Execute(() => previewLabel.style.scale = new Scale(Vector2.one)).ExecuteLater(140);
                if (cue.audioCue != null)
                {
                    var clip = cue.audioCue.PickClip();
                    if (clip != null) PocketGridCartridgeService.PreviewAudioClip(clip);
                }
            }

            var testPopBtn = StudioBrand.Button("▶ Test Pop!", AnimatePopupPreview, true, "Preview the pop-up text bounce & SFX!");
            popupHeader.Add(testPopBtn);
            popupBox.Add(popupHeader);
            popupBox.Add(previewStage);
            RefreshPopupPreview();

            // Quick fun word presets ("+10!", "HUGEE!", "POW!", "CRIT!", "BOOM!")
            var presetsRow = new VisualElement();
            presetsRow.AddToClassList("ttgs-row");
            presetsRow.style.marginBottom = 6;
            presetsRow.Add(StudioBrand.Label("Quick Words:", "ttgs-toolbar-label", StudioBrand.Mono));

            var textField = new TextField("Pop-Up Text")
            {
                value = cue.popupText ?? "",
                tooltip = "Text that pops above the character (leave empty for none)"
            };
            textField.RegisterValueChangedCallback(e =>
            {
                Undo.RecordObject(cue, "Edit Pop-Up Text");
                cue.popupText = e.newValue;
                EditorUtility.SetDirty(cue);
                RefreshPopupPreview();
            });

            string[] funWords = { "+10!", "HUGEE!", "POW!", "CRIT!", "BOOM!", "NICE!" };
            foreach (string word in funWords)
            {
                string capturedWord = word;
                var chip = new Button(() =>
                {
                    Undo.RecordObject(cue, "Pick Pop-Up Preset");
                    cue.popupText = capturedWord;
                    textField.SetValueWithoutNotify(capturedWord);
                    EditorUtility.SetDirty(cue);
                    AnimatePopupPreview();
                }) { text = capturedWord };
                chip.AddToClassList("pg-preview-mini-btn");
                presetsRow.Add(chip);
            }
            popupBox.Add(presetsRow);
            popupBox.Add(textField);

            // Typography Picker (3 built-in studio fonts + custom Font asset picker)
            var fontRow = new VisualElement();
            fontRow.AddToClassList("ttgs-row");
            fontRow.style.marginTop = 4;
            fontRow.style.marginBottom = 4;
            fontRow.Add(StudioBrand.Label("Typography:", "ttgs-toolbar-label", StudioBrand.Mono));

            var fontField = new ObjectField("Custom Font")
            {
                objectType = typeof(Font),
                allowSceneObjects = false,
                value = cue.popupFont,
                tooltip = "Pick any TTF/OTF Font in your Unity project"
            };
            fontField.RegisterValueChangedCallback(e =>
            {
                Undo.RecordObject(cue, "Change Pop-Up Font");
                cue.popupFont = e.newValue as Font;
                EditorUtility.SetDirty(cue);
                RefreshPopupPreview();
            });

            void AddFontPreset(string label, Font fontAsset)
            {
                if (fontAsset == null) return;
                var b = new Button(() =>
                {
                    Undo.RecordObject(cue, "Select Pop-Up Typography");
                    cue.popupFont = fontAsset;
                    fontField.SetValueWithoutNotify(fontAsset);
                    EditorUtility.SetDirty(cue);
                    AnimatePopupPreview();
                }) { text = label };
                b.AddToClassList("pg-preview-mini-btn");
                b.style.unityFontDefinition = FontDefinition.FromFont(fontAsset);
                fontRow.Add(b);
            }

            AddFontPreset("Arcade Bold", StudioBrand.Heading);
            AddFontPreset("Clean Sans", StudioBrand.Body);
            AddFontPreset("Retro Mono", StudioBrand.Mono);
            popupBox.Add(fontRow);
            popupBox.Add(fontField);

            // Size & Outline controls
            var sizeSlider = new SliderInt("Pop-Up Size (px)", 14, 72) { value = Mathf.Clamp(cue.popupFontSize, 14, 72), showInputField = true };
            sizeSlider.RegisterValueChangedCallback(e =>
            {
                Undo.RecordObject(cue, "Resize Pop-Up Text");
                cue.popupFontSize = e.newValue;
                EditorUtility.SetDirty(cue);
                RefreshPopupPreview();
            });
            popupBox.Add(sizeSlider);

            var outlineSlider = new Slider("Text Outline Width", 0f, 6f) { value = cue.popupOutlineWidth, showInputField = true };
            outlineSlider.RegisterValueChangedCallback(e =>
            {
                Undo.RecordObject(cue, "Edit Pop-Up Outline");
                cue.popupOutlineWidth = e.newValue;
                EditorUtility.SetDirty(cue);
                RefreshPopupPreview();
            });
            popupBox.Add(outlineSlider);

            var colorRow = new VisualElement();
            colorRow.AddToClassList("pg-preview-pair-row");

            var textColField = new ColorField("Text Color") { value = cue.popupTextColor, showAlpha = false };
            textColField.style.flexGrow = 1;
            textColField.RegisterValueChangedCallback(e =>
            {
                Undo.RecordObject(cue, "Edit Pop-Up Color");
                cue.popupTextColor = e.newValue;
                EditorUtility.SetDirty(cue);
                RefreshPopupPreview();
            });
            colorRow.Add(textColField);

            var outColField = new ColorField("Outline Color") { value = cue.popupOutlineColor, showAlpha = false };
            outColField.style.flexGrow = 1;
            outColField.RegisterValueChangedCallback(e =>
            {
                Undo.RecordObject(cue, "Edit Pop-Up Outline Color");
                cue.popupOutlineColor = e.newValue;
                EditorUtility.SetDirty(cue);
                RefreshPopupPreview();
            });
            colorRow.Add(outColField);
            popupBox.Add(colorRow);

            parent.Add(popupBox);

            // Character Hit Outline Effect + Screen Shake section!
            var hitBox = new VisualElement();
            hitBox.AddToClassList("pg-popup-studio-box");
            hitBox.style.marginTop = 8;
            hitBox.Add(StudioBrand.Label("Hit Impact: Character Outline + Screen Shake", "pg-card-title", StudioBrand.Heading));

            var outlineToggle = new Toggle("Character Hit Outline Effect (in addition to Hit Flash & Shake)")
            {
                value = cue.triggerHitOutline,
                tooltip = "Flashes a bold colored silhouette outline around the hit character!"
            };
            outlineToggle.RegisterValueChangedCallback(e =>
            {
                Undo.RecordObject(cue, "Toggle Hit Outline");
                cue.triggerHitOutline = e.newValue;
                EditorUtility.SetDirty(cue);
            });
            hitBox.Add(outlineToggle);

            var hitColField = new ColorField("Hit Outline Color") { value = cue.hitOutlineColor, showAlpha = false };
            hitColField.RegisterValueChangedCallback(e =>
            {
                Undo.RecordObject(cue, "Change Hit Outline Color");
                cue.hitOutlineColor = e.newValue;
                EditorUtility.SetDirty(cue);
            });
            hitBox.Add(hitColField);

            var hitThickSlider = new Slider("Hit Outline Thickness", 0.02f, 0.25f) { value = cue.hitOutlineThickness, showInputField = true };
            hitThickSlider.RegisterValueChangedCallback(e =>
            {
                Undo.RecordObject(cue, "Change Hit Outline Thickness");
                cue.hitOutlineThickness = e.newValue;
                EditorUtility.SetDirty(cue);
            });
            hitBox.Add(hitThickSlider);

            var shakeSlider = new Slider("Camera Screen Shake", 0f, 0.8f) { value = cue.cameraShakeIntensity, showInputField = true };
            shakeSlider.RegisterValueChangedCallback(e =>
            {
                Undo.RecordObject(cue, "Change Screen Shake");
                cue.cameraShakeIntensity = e.newValue;
                EditorUtility.SetDirty(cue);
            });
            hitBox.Add(shakeSlider);

            parent.Add(hitBox);
        }

        // =========================================================================
        // TAB 4: BEGINNER SETTINGS & SAFETY
        // =========================================================================

        private void BuildSettingsTab()
        {
            var scroll = new ScrollView();
            scroll.AddToClassList("pg-hub-scroll");
            scroll.Add(PocketGridPreferences.BuildSettingsContent(
                onSettingsChanged: RebuildAll,
                onReplayTour: LaunchTutorialOverlay));
            tabBodyHost.Add(scroll);
        }
    }
}
#endif
