#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
    /// Central Lite Edition service for managing PocketGrid Cartridges:
    /// discovery, contextual 2D/3D Play (including auto-building scenes for Blank Cartridges),
    /// creating Blank Cartridges, adding/duplicating Rooms, creating custom Blocks,
    /// applying Juice presets, and previewing SFX in the Editor.
    /// </summary>
    internal static class PocketGridCartridgeService
    {
        public static List<GameDatabase> FindAllCartridges()
        {
            return AssetDatabase.FindAssets("t:GameDatabase")
                .Select(g => AssetDatabase.LoadAssetAtPath<GameDatabase>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(db => db != null)
                .OrderBy(db => db.gameTitle)
                .ToList();
        }

        public static GameDatabase FindDefaultCartridge()
        {
            var dungeon = AssetDatabase.LoadAssetAtPath<GameDatabase>(DungeonCartridgeGenerator.DatabasePath);
            if (dungeon != null) return dungeon;
            return FindAllCartridges().FirstOrDefault();
        }

        public static void PlayCartridge(GameDatabase db, bool is3D)
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
                return;
            }

            AssetDatabase.SaveAssets();

            // If no database selected yet, fall back to Dungeon starter
            if (db == null)
            {
                db = DungeonCartridgeGenerator.GenerateAll();
            }

            string dbPath = AssetDatabase.GetAssetPath(db);
            bool isDungeonStarter = dbPath == DungeonCartridgeGenerator.DatabasePath;
            bool isSokoStarter = dbPath == SokoBananaCartridgeGenerator.DatabasePath;

            if (db.cartridgeMode == CartridgeMode.Puzzle2D)
                is3D = false;

            string scenePath = is3D ? db.scene3DPath : db.scene2DPath;

            if (isDungeonStarter)
            {
                scenePath = is3D ? DungeonCartridgeGenerator.Scene3DPath : DungeonCartridgeGenerator.Scene2DPath;
                if (!File.Exists(scenePath))
                    DungeonCartridgeGenerator.GenerateAll();
            }
            else if (isSokoStarter)
            {
                scenePath = SokoBananaCartridgeGenerator.ScenePath;
                if (!File.Exists(scenePath))
                    SokoBananaCartridgeGenerator.GenerateAll();
            }
            else
            {
                // Custom / Blank Cartridge: auto-create a playable scene if missing!
                if (string.IsNullOrEmpty(scenePath) || !File.Exists(scenePath))
                {
                    scenePath = EnsurePlayableSceneForCustomCartridge(db, is3D);
                }
            }

            if (string.IsNullOrEmpty(scenePath) || !File.Exists(scenePath))
            {
                EditorUtility.DisplayDialog("PocketGrid", "Could not find or generate a playable scene for this Cartridge.", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var opened = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            PocketGridSceneValidator.VerifyAndRepairScene(opened, saveIfModified: true);
            EditorApplication.isPlaying = true;
        }

        /// <summary>
        /// Creates a ready-to-edit AND ready-to-play Blank Cartridge with a 12x8 walled room,
        /// Hero, Wall, Key, Chest, and Slime blocks.
        /// </summary>
        public static GameDatabase CreateBlankCartridge(string rawName = "MyCartridge")
        {
            string safeName = string.IsNullOrWhiteSpace(rawName) ? "MyCartridge" : rawName.Trim();
            string baseFolder = "Assets/PocketGrid/Cartridges";
            PocketGridMediaSynth.EnsureFolder(baseFolder);

            string folder = AssetDatabase.GenerateUniqueAssetPath($"{baseFolder}/{safeName}");
            PocketGridMediaSynth.EnsureFolder(folder);
            PocketGridMediaSynth.EnsureFolder(folder + "/Blocks");
            PocketGridMediaSynth.EnsureFolder(folder + "/Rooms");
            PocketGridMediaSynth.EnsureFolder(folder + "/Scenes");

            var db = PocketGridMediaSynth.GetOrCreateIdentified<GameDatabase>($"{folder}/{safeName}_Database.asset");
            db.gameTitle = safeName;
            db.description = "Custom PocketGrid Lite cartridge — paint your grid and hit Play 2D or Play 3D!";
            db.cartridgeMode = CartridgeMode.Dungeon2D3D;

            string thumbPath = $"{folder}/{safeName}_Cover.png";
            PocketGridMediaSynth.WriteCartridgeThumbnail(
                thumbPath,
                new Color32(26, 40, 36, 255),
                new Color32(38, 56, 50, 255),
                new Color32(243, 107, 63, 255),
                is3D: false,
                isBanana: false);
            AssetDatabase.ImportAsset(thumbPath);
            PocketGridMediaSynth.ImportPointTexture(thumbPath, false, false);
            db.thumbnailPath = thumbPath;

            // Starter blocks
            var hero = CreateBlockInternal<PlayerDefinition>(db, folder + "/Blocks", "Hero", new Color(0.22f, 0.78f, 0.48f));
            hero.maxHealth = 6;
            hero.moveSpeed = 6.5f;
            hero.attackDamage = 1;

            var wall = CreateBlockInternal<ObstacleDefinition>(db, folder + "/Blocks", "Stone Wall", new Color(0.45f, 0.50f, 0.56f));
            wall.isSolid = true;

            var slime = CreateBlockInternal<EnemyDefinition>(db, folder + "/Blocks", "Slime", new Color(0.92f, 0.28f, 0.34f));
            slime.maxHealth = 2;
            slime.moveSpeed = 2.6f;
            slime.contactDamage = 1;
            slime.rewardCoins = 5;

            var key = CreateBlockInternal<PickableDefinition>(db, folder + "/Blocks", "Golden Key", new Color(1f, 0.84f, 0.25f));
            key.action = PickableAction.Key;
            key.itemKey = "gold_key";
            key.amount = 1;

            var chest = CreateBlockInternal<InteractableDefinition>(db, folder + "/Blocks", "Locked Chest", new Color(0.88f, 0.58f, 0.20f));
            chest.action = InteractableAction.Bonus;
            chest.requiredKeyId = "gold_key";

            var portal = CreateBlockInternal<TriggerDefinition>(db, folder + "/Blocks", "Exit Portal", new Color(0.22f, 0.88f, 0.96f));
            portal.action = TriggerAction.EndLevel;

            // Starter 12x8 walled room
            var room = PocketGridMediaSynth.GetOrCreateIdentified<LevelDefinition>($"{folder}/Rooms/Room_01.asset");
            room.displayName = "Room 01";
            room.columns = 12;
            room.rows = 8;
            room.cellSize = 2f;
            room.placements.Clear();

            for (int x = 0; x < room.columns; x++)
            {
                AddPlacement(room, wall, x, 0);
                AddPlacement(room, wall, x, room.rows - 1);
            }
            for (int y = 1; y < room.rows - 1; y++)
            {
                AddPlacement(room, wall, 0, y);
                AddPlacement(room, wall, room.columns - 1, y);
            }

            AddPlacement(room, hero, 2, 4);
            AddPlacement(room, slime, 6, 4);
            AddPlacement(room, key, 4, 2);
            AddPlacement(room, chest, 8, 5);
            AddPlacement(room, portal, 10, 4);

            EditorUtility.SetDirty(room);

            db.levels.Clear();
            db.levels.Add(room);
            EditorUtility.SetDirty(db);

            // Pre-build playable 2D and 3D scenes for this cartridge
            EnsurePlayableSceneForCustomCartridge(db, is3D: false);
            EnsurePlayableSceneForCustomCartridge(db, is3D: true);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return db;
        }

        public static LevelDefinition CreateRoom(GameDatabase db, LevelDefinition duplicateFrom = null)
        {
            if (db == null) return null;
            string dbDir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(db))?.Replace("\\", "/") ?? "Assets/PocketGrid";
            string roomsDir = dbDir + "/Rooms";
            PocketGridMediaSynth.EnsureFolder(roomsDir);

            int index = db.levels.Count + 1;
            string path = AssetDatabase.GenerateUniqueAssetPath($"{roomsDir}/Room_{index:00}.asset");
            var room = ScriptableObject.CreateInstance<LevelDefinition>();
            room.displayName = duplicateFrom != null ? $"{duplicateFrom.displayName} Copy" : $"Room {index:00}";
            room.columns = duplicateFrom != null ? duplicateFrom.columns : 12;
            room.rows = duplicateFrom != null ? duplicateFrom.rows : 8;
            room.cellSize = duplicateFrom != null ? duplicateFrom.cellSize : 2f;

            if (duplicateFrom != null)
            {
                foreach (var p in duplicateFrom.placements)
                {
                    if (p == null) continue;
                    room.placements.Add(new HotspotPlacement
                    {
                        definitionId = p.definitionId,
                        x = p.x,
                        y = p.y,
                        rotationQuarterTurns = p.rotationQuarterTurns,
                        overrideLabel = p.overrideLabel,
                        enabled = p.enabled
                    });
                }
            }

            AssetDatabase.CreateAsset(room, path);
            Undo.RecordObject(db, "Add Room");
            db.levels.Add(room);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            return room;
        }

        public static HotspotDefinition CreateBlock(GameDatabase db, HotspotKind kind)
        {
            if (db == null) return null;
            string dbDir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(db))?.Replace("\\", "/") ?? "Assets/PocketGrid";
            string blocksDir = dbDir + "/Blocks";
            PocketGridMediaSynth.EnsureFolder(blocksDir);

            HotspotDefinition created = kind switch
            {
                HotspotKind.Player => CreateBlockInternal<PlayerDefinition>(db, blocksDir, "New Hero", new Color(0.22f, 0.78f, 0.48f)),
                HotspotKind.Enemy => CreateBlockInternal<EnemyDefinition>(db, blocksDir, "New Enemy", new Color(0.92f, 0.28f, 0.34f)),
                HotspotKind.Boss => CreateBlockInternal<BossDefinition>(db, blocksDir, "New Boss", new Color(0.75f, 0.22f, 0.65f)),
                HotspotKind.Pickable => CreateBlockInternal<PickableDefinition>(db, blocksDir, "New Loot", new Color(1f, 0.84f, 0.25f)),
                HotspotKind.Interactable => CreateBlockInternal<InteractableDefinition>(db, blocksDir, "New Door/Chest", new Color(0.88f, 0.58f, 0.20f)),
                HotspotKind.Trigger => CreateBlockInternal<TriggerDefinition>(db, blocksDir, "New Portal", new Color(0.22f, 0.88f, 0.96f)),
                _ => CreateBlockInternal<ObstacleDefinition>(db, blocksDir, "New Wall", new Color(0.45f, 0.50f, 0.56f))
            };

            AssetDatabase.SaveAssets();
            return created;
        }

        public static void ApplyJuicePreset(PrototypeFeedbackPaletteSO palette, string presetName)
        {
            if (palette == null) return;
            Undo.RecordObject(palette, $"Apply {presetName} Juice Preset");

            float shakeScale = presetName == "Heavy 3D" ? 0.35f : presetName == "Funky Bounce" ? 0.18f : 0.10f;
            float punchStrength = presetName == "Funky Bounce" ? 0.36f : presetName == "Heavy 3D" ? 0.28f : 0.16f;
            float punchDuration = presetName == "Funky Bounce" ? 0.24f : presetName == "Heavy 3D" ? 0.18f : 0.12f;

            ApplyToCue(palette.onEnemyHit, shakeScale, punchStrength, punchDuration);
            ApplyToCue(palette.onEnemyDefeated, shakeScale * 1.4f, punchStrength * 1.2f, punchDuration * 1.2f);
            ApplyToCue(palette.onPickupCoin, shakeScale * 0.25f, punchStrength * 0.85f, punchDuration);
            ApplyToCue(palette.onPickupKey, shakeScale * 0.4f, punchStrength, punchDuration);
            ApplyToCue(palette.onInteractSuccess, shakeScale * 0.5f, punchStrength, punchDuration);

            EditorUtility.SetDirty(palette);
            AssetDatabase.SaveAssets();
        }

        private static void ApplyToCue(FeedbackCueSO cue, float shake, float punchStrength, float punchDuration)
        {
            if (cue == null) return;
            Undo.RecordObject(cue, "Update Juice Cue");
            cue.cameraShakeIntensity = shake;
            cue.punchTargetScale = true;
            cue.punchStrength = punchStrength;
            cue.punchDuration = punchDuration;
            EditorUtility.SetDirty(cue);
        }

        public static void PreviewAudioClip(AudioClip clip)
        {
            if (clip == null) return;
            try
            {
                Assembly unityEditorAssembly = typeof(AudioImporter).Assembly;
                Type audioUtilClass = unityEditorAssembly.GetType("UnityEditor.AudioUtil");
                if (audioUtilClass == null) return;

                MethodInfo stopAll = audioUtilClass.GetMethod("StopAllPreviewClips", BindingFlags.Static | BindingFlags.Public);
                stopAll?.Invoke(null, null);

                MethodInfo playMethod = audioUtilClass.GetMethod(
                    "PlayPreviewClip",
                    BindingFlags.Static | BindingFlags.Public,
                    null,
                    new[] { typeof(AudioClip), typeof(int), typeof(bool) },
                    null);
                playMethod?.Invoke(null, new object[] { clip, 0, false });
            }
            catch
            {
                // Safely ignore if Unity internal AudioUtil signature changes
            }
        }

        private static T CreateBlockInternal<T>(GameDatabase db, string folder, string name, Color color) where T : HotspotDefinition
        {
            string safe = name.Replace(" ", "_").Replace("/", "_");
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{safe}.asset");
            var def = ScriptableObject.CreateInstance<T>();
            def.displayName = name;
            def.editorColor = color;
            AssetDatabase.CreateAsset(def, path);

            switch (def)
            {
                case PlayerDefinition p: db.players.Add(p); break;
                case EnemyDefinition e: db.enemies.Add(e); break;
                case BossDefinition b: db.bosses.Add(b); break;
                case PickableDefinition pk: db.pickables.Add(pk); break;
                case InteractableDefinition ia: db.interactables.Add(ia); break;
                case TriggerDefinition tr: db.triggers.Add(tr); break;
                case ObstacleDefinition ob: db.obstacles.Add(ob); break;
            }

            EditorUtility.SetDirty(def);
            EditorUtility.SetDirty(db);
            return def;
        }

        private static void AddPlacement(LevelDefinition level, HotspotDefinition def, int x, int y)
        {
            level.placements.Add(new HotspotPlacement
            {
                definitionId = def.Id,
                x = x,
                y = y,
                enabled = true
            });
        }

        private static string EnsurePlayableSceneForCustomCartridge(GameDatabase db, bool is3D)
        {
            string dbDir = Path.GetDirectoryName(AssetDatabase.GetAssetPath(db))?.Replace("\\", "/") ?? "Assets/PocketGrid";
            string scenesDir = dbDir + "/Scenes";
            string dataDir = dbDir + "/RuntimeData";
            PocketGridMediaSynth.EnsureFolder(scenesDir);
            PocketGridMediaSynth.EnsureFolder(dataDir);

            string scenePath = $"{scenesDir}/{(is3D ? "Play_3D.unity" : "Play_2D.unity")}";

            var levelEvents = PocketGridMediaSynth.GetOrCreateAsset<LevelEventChannel>(dataDir + "/LevelEvents.asset");
            var audioEvents = PocketGridMediaSynth.GetOrCreateAsset<AudioEventChannel>(dataDir + "/AudioEvents.asset");
            var feedbackEvents = PocketGridMediaSynth.GetOrCreateAsset<FeedbackEventChannel>(dataDir + "/FeedbackEvents.asset");
            var activeHotspots = PocketGridMediaSynth.GetOrCreateAsset<HotspotRuntimeSet>(dataDir + "/ActiveBlocks.asset");
            var hpVar = PocketGridMediaSynth.GetOrCreateAsset<IntVariable>(dataDir + "/HP.asset");
            hpVar.initialValue = 6;
            var coinsVar = PocketGridMediaSynth.GetOrCreateAsset<IntVariable>(dataDir + "/Coins.asset");
            coinsVar.initialValue = 0;
            var keysVar = PocketGridMediaSynth.GetOrCreateAsset<StringSetVariable>(dataDir + "/Keys.asset");
            var playerData = PocketGridMediaSynth.GetOrCreateAsset<PlayerData>(dataDir + "/PlayerData.asset");
            playerData.health = hpVar;
            playerData.coins = coinsVar;
            playerData.keys = keysVar;
            var palette = PocketGridMediaSynth.GetOrCreateAsset<PrototypeFeedbackPaletteSO>(dataDir + "/FeedbackPalette.asset");

            var prev = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = is3D ? new Color(0.28f, 0.30f, 0.34f) : Color.white;

            var gmGo = new GameObject(is3D ? "PocketGrid_Manager_3D" : "PocketGrid_Manager_2D");
            var gm = gmGo.AddComponent<GameManager>();
            gm.SetPresentationMode(is3D ? PresentationMode.Default3D : PresentationMode.TopDown2D);
            gm.ConfigureReferences(db, levelEvents, audioEvents, feedbackEvents, palette, playerData, activeHotspots, null);

            var audioPool = gmGo.AddComponent<AudioPoolPlayer>();
            audioPool.SetChannel(audioEvents);

            var feedbackPool = gmGo.AddComponent<FeedbackPoolPlayer>();
            feedbackPool.SetChannels(feedbackEvents, audioEvents);

            var presenter = gmGo.AddComponent<PocketGridFeedbackPresenter>();
            presenter.SetChannel(feedbackEvents);

            var hud = gmGo.AddComponent<PocketGridHud>();
            hud.ConfigureReferences(gm, coinsVar, hpVar, keysVar, levelEvents, db.cartridgeMode == CartridgeMode.Puzzle2D);

            PocketGridSceneValidator.VerifyAndRepairGameManager(gm);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = is3D ? new Color(0.08f, 0.09f, 0.12f) : new Color(0.06f, 0.08f, 0.09f);

            if (!is3D)
            {
                cam.orthographic = true;
                cam.orthographicSize = 10f;
                camGo.transform.position = new Vector3(12f, 16f, 8f);
                camGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var cam2D = camGo.AddComponent<SingleRoomCamera2D>();
                cam2D.ConfigureReferences(gm, feedbackEvents);
            }
            else
            {
                cam.orthographic = false;
                cam.fieldOfView = 45f;
                camGo.transform.position = new Vector3(12f, 14f, -4f);
                camGo.transform.rotation = Quaternion.Euler(50f, 0f, 0f);
                var cam3D = camGo.AddComponent<DungeonCamera3D>();
                cam3D.ConfigureReferences(activeHotspots, feedbackEvents);

                var lightGo = new GameObject("Key Light");
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.2f;
                lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }

            EditorSceneManager.SaveScene(scene, scenePath);
            EditorSceneManager.CloseScene(scene, true);
            if (prev.IsValid()) SceneManager.SetActiveScene(prev);

            if (is3D) db.scene3DPath = scenePath;
            else db.scene2DPath = scenePath;
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            return scenePath;
        }
    }
}
#endif
