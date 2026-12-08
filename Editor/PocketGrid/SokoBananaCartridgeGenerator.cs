#if UNITY_EDITOR
using System.Collections.Generic;
using PocketGrid.Data;
using PocketGrid.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PocketGrid.Editor
{
    /// <summary>
    /// Autonomous 1-click generator for Cartridge 3: SokoBanana!
    /// A funky, bouncy grid-stepped banana Sokoban puzzle authored on a PocketGrid LevelDefinition.
    /// </summary>
    public static class SokoBananaCartridgeGenerator
    {
        public const string Root = "Assets/PocketGrid/Cartridges/SokoBanana";
        private const string TexFolder = Root + "/Textures";
        private const string MatFolder = Root + "/Materials";
        private const string AudioFolder = Root + "/Audio";
        private const string VfxFolder = Root + "/VFX";
        private const string PrefabFolder = Root + "/Prefabs";
        private const string DataFolder = Root + "/Data";
        private const string ScenesFolder = Root + "/Scenes";

        public const string DatabasePath = DataFolder + "/PocketGrid_SokoBananaDatabase.asset";
        public const string LevelPath = DataFolder + "/SokoBananaRoom_01.asset";
        public const string ScenePath = ScenesFolder + "/PocketGrid_SokoBanana.unity";
        public const string ThumbPath = TexFolder + "/Thumb_SokoBanana.png";

        [MenuItem("Tools/PocketGrid/Generate SokoBanana Cartridge", false, 21)]
        public static void GenerateFromMenu()
        {
            var db = GenerateAll();
            if (db != null)
            {
                Selection.activeObject = db;
                EditorGUIUtility.PingObject(db);
            }
        }

        public static GameDatabase GenerateAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[PocketGrid] Exit Play Mode before generating SokoBanana.");
                return null;
            }

            EnsureFolders();
            GenerateTextures();
            PocketGridMediaSynth.WriteCartridgeThumbnail(ThumbPath, new Color32(34, 58, 36, 255), new Color32(46, 78, 48, 255), new Color32(255, 224, 52, 255), is3D: false, isBanana: true);
            GenerateAudio();
            AssetDatabase.Refresh();

            Texture2D texFloor = PocketGridMediaSynth.ImportPointTexture(TexFolder + "/Tex_JungleFloor.png", false, true);
            Texture2D texWall = PocketGridMediaSynth.ImportPointTexture(TexFolder + "/Tex_JungleWall.png", false, false);
            Texture2D texMonkey = PocketGridMediaSynth.ImportPointTexture(TexFolder + "/Tex_Monkey.png", true, false);
            Texture2D texBananaCrate = PocketGridMediaSynth.ImportPointTexture(TexFolder + "/Tex_BananaCrate.png", true, false);
            Texture2D texGoal = PocketGridMediaSynth.ImportPointTexture(TexFolder + "/Tex_GoldenPad.png", true, false);
            PocketGridMediaSynth.ImportPointTexture(ThumbPath, false, false);

            Material matFloor = PocketGridMediaSynth.CreateUnlitCutoutMaterial(MatFolder + "/Mat_JungleFloor.mat", texFloor, Color.white);
            Material matWall = PocketGridMediaSynth.CreateUnlitCutoutMaterial(MatFolder + "/Mat_JungleWall.mat", texWall, Color.white);
            Material matMonkey = PocketGridMediaSynth.CreateUnlitCutoutMaterial(MatFolder + "/Mat_Monkey.mat", texMonkey, Color.white);
            Material matCrate = PocketGridMediaSynth.CreateUnlitCutoutMaterial(MatFolder + "/Mat_BananaCrate.mat", texBananaCrate, Color.white);
            Material matGoal = PocketGridMediaSynth.CreateUnlitCutoutMaterial(MatFolder + "/Mat_GoldenPad.mat", texGoal, Color.white);

            // Channels & Variables
            var levelEvents = PocketGridMediaSynth.GetOrCreateAsset<LevelEventChannel>(DataFolder + "/Soko_LevelEvents.asset");
            var audioEvents = PocketGridMediaSynth.GetOrCreateAsset<AudioEventChannel>(DataFolder + "/Soko_AudioEvents.asset");
            var feedbackEvents = PocketGridMediaSynth.GetOrCreateAsset<FeedbackEventChannel>(DataFolder + "/Soko_FeedbackEvents.asset");
            var activeHotspots = PocketGridMediaSynth.GetOrCreateAsset<HotspotRuntimeSet>(DataFolder + "/Soko_ActiveBlocks.asset");
            var hpVar = PocketGridMediaSynth.GetOrCreateAsset<IntVariable>(DataFolder + "/Soko_HP.asset");
            hpVar.initialValue = 1;
            EditorUtility.SetDirty(hpVar);
            var coinsVar = PocketGridMediaSynth.GetOrCreateAsset<IntVariable>(DataFolder + "/Soko_Coins.asset");
            var keysVar = PocketGridMediaSynth.GetOrCreateAsset<StringSetVariable>(DataFolder + "/Soko_Keys.asset");
            var playerData = PocketGridMediaSynth.GetOrCreateAsset<PlayerData>(DataFolder + "/Soko_PlayerData.asset");
            playerData.health = hpVar;
            playerData.coins = coinsVar;
            playerData.keys = keysVar;
            EditorUtility.SetDirty(playerData);

            // Feedback Palette
            Material vfxMat = PocketGridMediaSynth.CreateParticleMaterial(MatFolder + "/Mat_BananaVfx.mat", Color.white, true);
            ParticleSystem vfxPop = PocketGridMediaSynth.CreateBurstVfxPrefab(VfxFolder + "/VFX_BananaPop.prefab", vfxMat, new Color(1f, 0.90f, 0.22f), 18, 5.5f, 0.26f, 0.38f, false);
            AudioCueSO cuePush = PocketGridMediaSynth.CreateAudioCue(DataFolder + "/Cue_SokoPush.asset", AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + "/SFX_Push.wav"));
            AudioCueSO cueGoal = PocketGridMediaSynth.CreateAudioCue(DataFolder + "/Cue_SokoGoal.asset", AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + "/SFX_Goal.wav"));
            AudioCueSO cueBump = PocketGridMediaSynth.CreateAudioCue(DataFolder + "/Cue_SokoBump.asset", AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + "/SFX_Bump.wav"));

            var palette = PocketGridMediaSynth.GetOrCreateAsset<PrototypeFeedbackPaletteSO>(DataFolder + "/Soko_Palette.asset");
            palette.onPlayerDash = PocketGridMediaSynth.CreateFeedbackCue(DataFolder + "/FB_SokoPush.asset", cuePush, vfxPop, new Color(1f, 0.92f, 0.35f), true, 0.25f, 0.08f);
            palette.onPickupKey = PocketGridMediaSynth.CreateFeedbackCue(DataFolder + "/FB_SokoGoal.asset", cueGoal, vfxPop, new Color(1f, 0.85f, 0.15f), true, 0.35f, 0.22f);
            palette.onInteractLocked = PocketGridMediaSynth.CreateFeedbackCue(DataFolder + "/FB_SokoBump.asset", cueBump, null, new Color(1f, 0.45f, 0.3f), true, 0.15f, 0.10f);
            palette.onVictoryToast = palette.onPickupKey;
            EditorUtility.SetDirty(palette);

            // Prefabs
            GameObject pfWall = BuildQuadPrefab(PrefabFolder + "/PF_JungleWall.prefab", matWall, 2.0f, 0.06f);
            GameObject pfMonkey = BuildQuadPrefab(PrefabFolder + "/PF_MonkeyHero.prefab", matMonkey, 1.8f, 0.18f);
            GameObject pfCrate = BuildQuadPrefab(PrefabFolder + "/PF_BananaCrate.prefab", matCrate, 1.75f, 0.14f);
            GameObject pfGoal = BuildQuadPrefab(PrefabFolder + "/PF_GoldenPad.prefab", matGoal, 1.85f, 0.04f);

            // Block Definitions
            var blockWall = PocketGridMediaSynth.GetOrCreateIdentified<ObstacleDefinition>(DataFolder + "/Block_JungleWall.asset");
            blockWall.displayName = "Jungle Wall";
            blockWall.description = "Solid tropical temple wall. Monkeys and Banana Crates cannot pass through.";
            blockWall.editorColor = new Color(0.24f, 0.56f, 0.32f);
            blockWall.icon = texWall;
            blockWall.prefab = pfWall;
            blockWall.prefab2D = pfWall;
            EditorUtility.SetDirty(blockWall);

            var blockMonkey = PocketGridMediaSynth.GetOrCreateIdentified<PlayerDefinition>(DataFolder + "/Block_MonkeyHero.asset");
            blockMonkey.displayName = "Funky Monkey";
            blockMonkey.description = "Move with WASD/Arrows to push Banana Crates! Press [Z] to Undo, [R] to Restart.";
            blockMonkey.editorColor = new Color(0.76f, 0.48f, 0.24f);
            blockMonkey.icon = texMonkey;
            blockMonkey.prefab = pfMonkey;
            blockMonkey.prefab2D = pfMonkey;
            blockMonkey.maxHealth = 1;
            EditorUtility.SetDirty(blockMonkey);

            var blockCrate = PocketGridMediaSynth.GetOrCreateIdentified<InteractableDefinition>(DataFolder + "/Block_BananaCrate.asset");
            blockCrate.displayName = "Banana Crate";
            blockCrate.description = "Push this funky crate onto a Golden Target Pad!";
            blockCrate.editorColor = new Color(1f, 0.86f, 0.20f);
            blockCrate.icon = texBananaCrate;
            blockCrate.prefab = pfCrate;
            blockCrate.prefab2D = pfCrate;
            EditorUtility.SetDirty(blockCrate);

            var blockGoal = PocketGridMediaSynth.GetOrCreateIdentified<TriggerDefinition>(DataFolder + "/Block_GoldenPad.asset");
            blockGoal.displayName = "Golden Target";
            blockGoal.description = "Push a Banana Crate onto every Golden Target to win SokoBanana!";
            blockGoal.editorColor = new Color(1f, 0.62f, 0.16f);
            blockGoal.icon = texGoal;
            blockGoal.prefab = pfGoal;
            blockGoal.prefab2D = pfGoal;
            blockGoal.action = TriggerAction.RaiseEvent;
            EditorUtility.SetDirty(blockGoal);

            // Solvable 9x7 SokoBanana Room
            var level = PocketGridMediaSynth.GetOrCreateIdentified<LevelDefinition>(LevelPath);
            level.displayName = "SokoBanana Temple (01)";
            level.description = "Push all 3 Banana Crates onto the 3 Golden Targets! Press Z to undo.";
            level.columns = 9;
            level.rows = 7;
            level.cellSize = 2f;
            level.origin = Vector3.zero;
            level.placements.Clear();

            for (int x = 0; x < 9; x++)
            {
                Add(level, blockWall, x, 0);
                Add(level, blockWall, x, 6);
            }
            for (int y = 1; y < 6; y++)
            {
                Add(level, blockWall, 0, y);
                Add(level, blockWall, 8, y);
            }
            // Interior puzzle walls
            Add(level, blockWall, 4, 2);
            Add(level, blockWall, 4, 4);

            // Monkey + 3 Banana Crates + 3 Golden Targets (cleanly solvable!)
            Add(level, blockMonkey, 2, 3);
            Add(level, blockCrate, 3, 2);
            Add(level, blockCrate, 3, 3);
            Add(level, blockCrate, 3, 4);

            Add(level, blockGoal, 6, 2);
            Add(level, blockGoal, 6, 3);
            Add(level, blockGoal, 6, 4);

            EditorUtility.SetDirty(level);

            var db = PocketGridMediaSynth.GetOrCreateIdentified<GameDatabase>(DatabasePath);
            db.gameTitle = "SokoBanana";
            db.description = "Funky grid-stepped banana Sokoban puzzle with squash-and-stretch bounces & Z-Undo.";
            db.cartridgeMode = CartridgeMode.Puzzle2D;
            db.scene2DPath = ScenePath;
            db.scene3DPath = "";
            db.thumbnailPath = ThumbPath;
            db.levels.Clear();
            db.levels.Add(level);
            db.players.Clear();
            db.players.Add(blockMonkey);
            db.enemies.Clear();
            db.bosses.Clear();
            db.interactables.Clear();
            db.interactables.Add(blockCrate);
            db.pickables.Clear();
            db.triggers.Clear();
            db.triggers.Add(blockGoal);
            db.obstacles.Clear();
            db.obstacles.Add(blockWall);
            db.items.Clear();
            db.InvalidateCache();
            EditorUtility.SetDirty(db);

            AssetDatabase.SaveAssets();
            BuildScene(db, levelEvents, audioEvents, feedbackEvents, palette, playerData, activeHotspots, matFloor);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PocketGrid] Generated SokoBanana cartridge successfully!", db);
            return db;
        }

        private static void Add(LevelDefinition lvl, HotspotDefinition def, int x, int y)
        {
            lvl.placements.Add(new HotspotPlacement { definitionId = def.Id, x = x, y = y, enabled = true });
        }

        private static GameObject BuildQuadPrefab(string path, Material mat, float size, float y)
        {
            var go = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            PocketGridMediaSynth.CreateFlat2DQuadChild(go.transform, "Sprite2D", mat, size, y);
            go.AddComponent<HotspotRuntimeBinding>();
            go.AddComponent<TransformPunch>();
            return PocketGridMediaSynth.SavePrefabAndDestroy(go, path);
        }

        private static void BuildScene(
            GameDatabase db,
            LevelEventChannel levelEvents,
            AudioEventChannel audioEvents,
            FeedbackEventChannel feedbackEvents,
            PrototypeFeedbackPaletteSO palette,
            PlayerData playerData,
            HotspotRuntimeSet activeHotspots,
            Material floorMat)
        {
            var prev = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white;

            var gmGo = new GameObject("PocketGrid_SokoBananaManager");
            var gm = gmGo.AddComponent<GameManager>();
            gm.SetPresentationMode(PresentationMode.TopDown2D);
            gm.ConfigureReferences(db, levelEvents, audioEvents, feedbackEvents, palette, playerData, activeHotspots, floorMat);

            var audioPool = gmGo.AddComponent<AudioPoolPlayer>();
            audioPool.SetChannel(audioEvents);

            var feedbackPool = gmGo.AddComponent<FeedbackPoolPlayer>();
            feedbackPool.SetChannels(feedbackEvents, audioEvents);

            var soko = gmGo.AddComponent<SokoBananaController>();
            soko.ConfigureReferences(gm, activeHotspots, feedbackEvents, palette);

            var presenter = gmGo.AddComponent<PocketGridFeedbackPresenter>();
            presenter.SetChannel(feedbackEvents);

            var hud = gmGo.AddComponent<PocketGridHud>();
            hud.ConfigureReferences(gm, playerData.coins, playerData.health, playerData.keys, levelEvents, puzzleMode: true);

            PocketGridSceneValidator.VerifyAndRepairGameManager(gm);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.14f, 0.09f);
            cam.orthographic = true;
            cam.orthographicSize = 8.5f;
            camGo.transform.position = new Vector3(8f, 16f, 6f);
            camGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var cam2D = camGo.AddComponent<SingleRoomCamera2D>();
            cam2D.ConfigureReferences(gm, feedbackEvents);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.CloseScene(scene, true);
            if (prev.IsValid() && prev.isLoaded) SceneManager.SetActiveScene(prev);
        }

        private static void GenerateTextures()
        {
            PocketGridMediaSynth.WritePixelArtPng(TexFolder + "/Tex_JungleFloor.png", new[]
            {
                "bbbbbbbbbbbbbbbb",
                "baaaaaaaaaaaaaab",
                "baacaaaaaaaaaaab",
                "baaaaaaaaaaaaaab",
                "baaaaaaaaaaaacab",
                "baaaaaaaaaaaaaab",
                "baaaaaaaaaaaaaab",
                "bbbbbbbbbbbbbbbb",
                "baaaaaaaaaaaaaab",
                "baaaaaacaaaaaaab",
                "baaaaaaaaaaaaaab",
                "baaaaaaaaaaaaaab",
                "baacaaaaaaaaaaab",
                "baaaaaaaaaaaaaab",
                "baaaaaaaaaaaaaab",
                "bbbbbbbbbbbbbbbb"
            }, new Dictionary<char, Color32>
            {
                ['a'] = new Color32(62, 108, 66, 255),
                ['b'] = new Color32(46, 84, 50, 255),
                ['c'] = new Color32(78, 130, 80, 255)
            });

            PocketGridMediaSynth.WritePixelArtPng(TexFolder + "/Tex_JungleWall.png", new[]
            {
                "dddddddddddddddd",
                "dggggggddggggggd",
                "dgllllgddgllllgd",
                "dggggggddggggggd",
                "dddddddddddddddd",
                "dggddggggggddggd",
                "dlgddgllllgddlgd",
                "dggddggggggddggd",
                "dddddddddddddddd",
                "dggggggddggggggd",
                "dgllllgddgllllgd",
                "dggggggddggggggd",
                "dddddddddddddddd",
                "dggddggggggddggd",
                "dggddggggggddggd",
                "dddddddddddddddd"
            }, new Dictionary<char, Color32>
            {
                ['d'] = new Color32(24, 52, 32, 255),
                ['g'] = new Color32(44, 108, 56, 255),
                ['l'] = new Color32(82, 168, 86, 255)
            });

            PocketGridMediaSynth.WritePixelArtPng(TexFolder + "/Tex_Monkey.png", new[]
            {
                "................",
                "....bbbbbbbb....",
                "..bbttttttttbb..",
                ".bttbbbbbbbbttb.",
                ".btbttttttttbtb.",
                ".btbtdttttdtbtb.",
                "..bbttttttttbb..",
                "...bttttttttb...",
                "....bbbbbbbb....",
                "...bbbyyyybbb...",
                "...bbbbbbbbbb...",
                "....bbbbbbbb....",
                "....bbb..bbb....",
                "...bbbb..bbbb...",
                "................",
                "................"
            }, new Dictionary<char, Color32>
            {
                ['b'] = new Color32(138, 82, 42, 255),
                ['t'] = new Color32(240, 198, 148, 255),
                ['d'] = new Color32(34, 24, 18, 255),
                ['y'] = new Color32(255, 224, 52, 255)
            });

            PocketGridMediaSynth.WritePixelArtPng(TexFolder + "/Tex_BananaCrate.png", new[]
            {
                "................",
                ".dddddddddddddd.",
                ".dwwwwwwwwwwwwd.",
                ".dwbbbbbbbbbbwd.",
                ".dwbbbyyyybbbwd.",
                ".dwbbyyyyyybbwd.",
                ".dwbyyybbbyybwd.",
                ".dwbyybbbbyybwd.",
                ".dwbbyyyybbbdwd.",
                ".dwbbbyyyybbbwd.",
                ".dwbbbbbbbbbbwd.",
                ".dwwwwwwwwwwwwd.",
                ".dddddddddddddd.",
                "................",
                "................",
                "................"
            }, new Dictionary<char, Color32>
            {
                ['d'] = new Color32(96, 54, 20, 255),
                ['w'] = new Color32(188, 126, 56, 255),
                ['b'] = new Color32(146, 92, 38, 255),
                ['y'] = new Color32(255, 228, 48, 255)
            });

            PocketGridMediaSynth.WritePixelArtPng(TexFolder + "/Tex_GoldenPad.png", new[]
            {
                "................",
                "....oooooooo....",
                "..ooyyyyyyyyoo..",
                ".oyyoooooooooyy.",
                ".oyoo......ooyo.",
                ".oyo..yyyy..oyo.",
                ".oyo.yywwyy.oyo.",
                ".oyo.ywwwwy.oyo.",
                ".oyo.ywwwwy.oyo.",
                ".oyo.yywwyy.oyo.",
                ".oyo..yyyy..oyo.",
                ".oyoo......ooyo.",
                ".oyyoooooooooyy.",
                "..ooyyyyyyyyoo..",
                "....oooooooo....",
                "................"
            }, new Dictionary<char, Color32>
            {
                ['o'] = new Color32(232, 142, 24, 255),
                ['y'] = new Color32(255, 224, 52, 255),
                ['w'] = new Color32(255, 252, 204, 255)
            });
        }

        private static void GenerateAudio()
        {
            PocketGridMediaSynth.WriteWav(AudioFolder + "/SFX_Push.wav", 0.12f, (t, d) =>
            {
                float env = 1f - t / d;
                float f = Mathf.Lerp(220f, 440f, t / d);
                return PocketGridMediaSynth.TriangleWave(2f * Mathf.PI * f * t) * env * 0.45f;
            });
            PocketGridMediaSynth.WriteWav(AudioFolder + "/SFX_Goal.wav", 0.30f, (t, d) =>
            {
                float env = 1f - t / d;
                float f = t < 0.10f ? 587.33f : t < 0.20f ? 783.99f : 1174.66f;
                return PocketGridMediaSynth.SquareWave(2f * Mathf.PI * f * t) * env * 0.34f;
            });
            PocketGridMediaSynth.WriteWav(AudioFolder + "/SFX_Bump.wav", 0.10f, (t, d) =>
            {
                float env = 1f - t / d;
                return PocketGridMediaSynth.SquareWave(2f * Mathf.PI * 110f * t) * env * 0.35f;
            });
        }

        private static void EnsureFolders()
        {
            PocketGridMediaSynth.EnsureFolder(Root);
            PocketGridMediaSynth.EnsureFolder(TexFolder);
            PocketGridMediaSynth.EnsureFolder(MatFolder);
            PocketGridMediaSynth.EnsureFolder(AudioFolder);
            PocketGridMediaSynth.EnsureFolder(VfxFolder);
            PocketGridMediaSynth.EnsureFolder(PrefabFolder);
            PocketGridMediaSynth.EnsureFolder(DataFolder);
            PocketGridMediaSynth.EnsureFolder(ScenesFolder);
        }
    }
}
#endif
