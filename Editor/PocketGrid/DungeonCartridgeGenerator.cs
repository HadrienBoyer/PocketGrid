#if UNITY_EDITOR
using System;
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
    /// Autonomous 1-click generator for PocketGrid's flagship duo:
    /// - Cartridge 1: "2D Dungeon Crawler" (single-screen retro Zelda-style 2D dungeon)
    /// - Cartridge 2: "3D Dungeon Crawler" (3D Remix reading the EXACT SAME LevelDefinition grid!)
    /// Edit a wall, slime, or key in Map Blockout and BOTH playable scenes update automatically.
    /// </summary>
    public static class DungeonCartridgeGenerator
    {
        public const string Root = "Assets/PocketGrid/Cartridges/DungeonCrawler";
        private const string TexFolder = Root + "/Textures";
        private const string MatFolder = Root + "/Materials";
        private const string AudioFolder = Root + "/Audio";
        private const string VfxFolder = Root + "/VFX";
        private const string Prefab2DFolder = Root + "/Prefabs2D";
        private const string Prefab3DFolder = Root + "/Prefabs3D";
        private const string DataFolder = Root + "/Data";
        private const string ScenesFolder = Root + "/Scenes";

        public const string DatabasePath = DataFolder + "/PocketGrid_DungeonDatabase.asset";
        public const string LevelPath = DataFolder + "/DungeonRoom_01.asset";
        public const string Scene2DPath = ScenesFolder + "/PocketGrid_2D_Dungeon.unity";
        public const string Scene3DPath = ScenesFolder + "/PocketGrid_3D_Dungeon.unity";
        public const string Thumb2DPath = TexFolder + "/Thumb_2DDungeon.png";
        public const string Thumb3DPath = TexFolder + "/Thumb_3DDungeon.png";

        [MenuItem("Tools/PocketGrid/Generate Dungeon Cartridges (2D + 3D Remix)", false, 20)]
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
                Debug.LogWarning("[PocketGrid] Exit Play Mode before generating cartridges.");
                return null;
            }

            EnsureFolders();

            // 1. Crisp 16x16 Pixel Art Sprites + Hub Thumbnails
            GeneratePixelArtTextures();
            PocketGridMediaSynth.WriteCartridgeThumbnail(Thumb2DPath, new Color32(28, 38, 34, 255), new Color32(38, 52, 46, 255), new Color32(58, 196, 118, 255), is3D: false, isBanana: false);
            PocketGridMediaSynth.WriteCartridgeThumbnail(Thumb3DPath, new Color32(24, 28, 36, 255), new Color32(42, 48, 60, 255), new Color32(243, 107, 63, 255), is3D: true, isBanana: false);

            // 2. Synthesized WAV SFX (Retro 8-bit chiptune for 2D + Punchy layered for 3D)
            GenerateAudioClips();
            AssetDatabase.Refresh();

            // Reload textures with crisp Point filtering
            Texture2D texFloor2D = PocketGridMediaSynth.ImportPointTexture(TexFolder + "/Tex2D_Floor.png", false, true);
            Texture2D texWall2D = PocketGridMediaSynth.ImportPointTexture(TexFolder + "/Tex2D_Wall.png", false, false);
            Texture2D texTorch2D = PocketGridMediaSynth.ImportPointTexture(TexFolder + "/Tex2D_Torch.png", true, false);
            Texture2D texHero2D = PocketGridMediaSynth.ImportPointTexture(TexFolder + "/Tex2D_Hero.png", true, false);
            Texture2D texSlime2D = PocketGridMediaSynth.ImportPointTexture(TexFolder + "/Tex2D_Slime.png", true, false);
            Texture2D texKey2D = PocketGridMediaSynth.ImportPointTexture(TexFolder + "/Tex2D_Key.png", true, false);
            Texture2D texCoin2D = PocketGridMediaSynth.ImportPointTexture(TexFolder + "/Tex2D_Coin.png", true, false);
            Texture2D texHeart2D = PocketGridMediaSynth.ImportPointTexture(TexFolder + "/Tex2D_Heart.png", true, false);
            Texture2D texChest2D = PocketGridMediaSynth.ImportPointTexture(TexFolder + "/Tex2D_Chest.png", true, false);
            Texture2D texPortal2D = PocketGridMediaSynth.ImportPointTexture(TexFolder + "/Tex2D_Portal.png", true, false);
            PocketGridMediaSynth.ImportPointTexture(Thumb2DPath, false, false);
            PocketGridMediaSynth.ImportPointTexture(Thumb3DPath, false, false);

            // 3. Materials (2D Unlit Cutout + 3D Lit URP)
            Material matFloor2D = PocketGridMediaSynth.CreateUnlitCutoutMaterial(MatFolder + "/Mat2D_Floor.mat", texFloor2D, Color.white);
            Material matWall2D = PocketGridMediaSynth.CreateUnlitCutoutMaterial(MatFolder + "/Mat2D_Wall.mat", texWall2D, Color.white);
            Material matTorch2D = PocketGridMediaSynth.CreateUnlitCutoutMaterial(MatFolder + "/Mat2D_Torch.mat", texTorch2D, Color.white);
            Material matHero2D = PocketGridMediaSynth.CreateUnlitCutoutMaterial(MatFolder + "/Mat2D_Hero.mat", texHero2D, Color.white);
            Material matSlime2D = PocketGridMediaSynth.CreateUnlitCutoutMaterial(MatFolder + "/Mat2D_Slime.mat", texSlime2D, Color.white);
            Material matKey2D = PocketGridMediaSynth.CreateUnlitCutoutMaterial(MatFolder + "/Mat2D_Key.mat", texKey2D, Color.white);
            Material matCoin2D = PocketGridMediaSynth.CreateUnlitCutoutMaterial(MatFolder + "/Mat2D_Coin.mat", texCoin2D, Color.white);
            Material matHeart2D = PocketGridMediaSynth.CreateUnlitCutoutMaterial(MatFolder + "/Mat2D_Heart.mat", texHeart2D, Color.white);
            Material matChest2D = PocketGridMediaSynth.CreateUnlitCutoutMaterial(MatFolder + "/Mat2D_Chest.mat", texChest2D, Color.white);
            Material matPortal2D = PocketGridMediaSynth.CreateUnlitCutoutMaterial(MatFolder + "/Mat2D_Portal.mat", texPortal2D, Color.white);

            Material matFloor3D = PocketGridMediaSynth.CreateLitMaterial(MatFolder + "/Mat3D_Floor.mat", new Color(0.32f, 0.36f, 0.40f), 0.2f, 0.05f, null, texFloor2D);
            Material matWall3D = PocketGridMediaSynth.CreateLitMaterial(MatFolder + "/Mat3D_Wall.mat", new Color(0.42f, 0.46f, 0.52f), 0.18f, 0.05f, null, texWall2D);
            Material matWallCap3D = PocketGridMediaSynth.CreateLitMaterial(MatFolder + "/Mat3D_WallCap.mat", new Color(0.28f, 0.46f, 0.34f), 0.25f, 0f);
            Material matFlame3D = PocketGridMediaSynth.CreateLitMaterial(MatFolder + "/Mat3D_Flame.mat", new Color(1f, 0.62f, 0.18f), 0.1f, 0f, new Color(1.8f, 0.72f, 0.14f));
            Material matHero3D = PocketGridMediaSynth.CreateLitMaterial(MatFolder + "/Mat3D_Hero.mat", new Color(0.20f, 0.72f, 0.44f), 0.4f, 0.15f, new Color(0.03f, 0.12f, 0.06f));
            Material matHeroShield3D = PocketGridMediaSynth.CreateLitMaterial(MatFolder + "/Mat3D_Shield.mat", new Color(0.22f, 0.54f, 0.94f), 0.65f, 0.45f);
            Material matGold3D = PocketGridMediaSynth.CreateLitMaterial(MatFolder + "/Mat3D_Gold.mat", new Color(1f, 0.82f, 0.22f), 0.75f, 0.75f, new Color(0.28f, 0.18f, 0.02f));
            Material matSlime3D = PocketGridMediaSynth.CreateLitMaterial(MatFolder + "/Mat3D_Slime.mat", new Color(0.92f, 0.24f, 0.32f), 0.85f, 0.05f, new Color(0.22f, 0.03f, 0.05f));
            Material matDark3D = PocketGridMediaSynth.CreateLitMaterial(MatFolder + "/Mat3D_Dark.mat", new Color(0.12f, 0.13f, 0.16f), 0.5f, 0.2f);
            Material matWood3D = PocketGridMediaSynth.CreateLitMaterial(MatFolder + "/Mat3D_Wood.mat", new Color(0.56f, 0.34f, 0.16f), 0.22f, 0.05f);
            Material matEmerald3D = PocketGridMediaSynth.CreateLitMaterial(MatFolder + "/Mat3D_Emerald.mat", new Color(0.22f, 0.92f, 0.52f), 0.85f, 0.2f, new Color(0.05f, 0.32f, 0.14f));
            Material matHeart3D = PocketGridMediaSynth.CreateLitMaterial(MatFolder + "/Mat3D_Heart.mat", new Color(0.98f, 0.24f, 0.42f), 0.75f, 0.1f, new Color(0.32f, 0.04f, 0.10f));
            Material matPortal3D = PocketGridMediaSynth.CreateLitMaterial(MatFolder + "/Mat3D_Portal.mat", new Color(0.18f, 0.88f, 0.98f), 0.8f, 0.2f, new Color(0.15f, 0.95f, 1.3f));

            // 4. Shared Runtime Channels & Variables
            var levelEvents = PocketGridMediaSynth.GetOrCreateAsset<LevelEventChannel>(DataFolder + "/Dungeon_LevelEvents.asset");
            var audioEvents = PocketGridMediaSynth.GetOrCreateAsset<AudioEventChannel>(DataFolder + "/Dungeon_AudioEvents.asset");
            var feedbackEvents = PocketGridMediaSynth.GetOrCreateAsset<FeedbackEventChannel>(DataFolder + "/Dungeon_FeedbackEvents.asset");
            var activeHotspots = PocketGridMediaSynth.GetOrCreateAsset<HotspotRuntimeSet>(DataFolder + "/Dungeon_ActiveBlocks.asset");

            var hpVar = PocketGridMediaSynth.GetOrCreateAsset<IntVariable>(DataFolder + "/Dungeon_HP.asset");
            hpVar.initialValue = 6;
            EditorUtility.SetDirty(hpVar);

            var coinsVar = PocketGridMediaSynth.GetOrCreateAsset<IntVariable>(DataFolder + "/Dungeon_Coins.asset");
            coinsVar.initialValue = 0;
            EditorUtility.SetDirty(coinsVar);

            var keysVar = PocketGridMediaSynth.GetOrCreateAsset<StringSetVariable>(DataFolder + "/Dungeon_Keys.asset");

            var playerData = PocketGridMediaSynth.GetOrCreateAsset<PlayerData>(DataFolder + "/Dungeon_PlayerData.asset");
            playerData.health = hpVar;
            playerData.coins = coinsVar;
            playerData.keys = keysVar;
            EditorUtility.SetDirty(playerData);

            // 5. Two Distinct Feedback Palettes (2D Retro Chiptune vs 3D Heavy Juice!)
            PrototypeFeedbackPaletteSO palette2D = BuildFeedbackPalette("2D", is3D: false);
            PrototypeFeedbackPaletteSO palette3D = BuildFeedbackPalette("3D", is3D: true);

            // 6. Build BOTH 2D and 3D Prefabs for every Block
            GameObject pfWall2D = BuildWallPrefab2D(Prefab2DFolder + "/PF2D_Wall.prefab", matWall2D);
            GameObject pfWall3D = BuildWallPrefab3D(Prefab3DFolder + "/PF3D_Wall.prefab", matWall3D, matWallCap3D);

            GameObject pfTorch2D = BuildTorchPrefab2D(Prefab2DFolder + "/PF2D_Torch.prefab", matTorch2D);
            GameObject pfTorch3D = BuildTorchPrefab3D(Prefab3DFolder + "/PF3D_Torch.prefab", matWall3D, matFlame3D);

            GameObject pfHero2D = BuildHeroPrefab2D(Prefab2DFolder + "/PF2D_Hero.prefab", matHero2D, activeHotspots, feedbackEvents, palette2D);
            GameObject pfHero3D = BuildHeroPrefab3D(Prefab3DFolder + "/PF3D_Hero.prefab", matHero3D, matHeroShield3D, matGold3D, matDark3D, activeHotspots, feedbackEvents, palette3D);

            GameObject pfSlime2D = BuildSlimePrefab2D(Prefab2DFolder + "/PF2D_Slime.prefab", matSlime2D, activeHotspots);
            GameObject pfSlime3D = BuildSlimePrefab3D(Prefab3DFolder + "/PF3D_Slime.prefab", matSlime3D, matDark3D, activeHotspots);

            GameObject pfKey2D = BuildSimple2DPrefab(Prefab2DFolder + "/PF2D_Key.prefab", matKey2D, 1.45f);
            GameObject pfKey3D = BuildKeyPrefab3D(Prefab3DFolder + "/PF3D_Key.prefab", matGold3D);

            GameObject pfCoin2D = BuildSimple2DPrefab(Prefab2DFolder + "/PF2D_Coin.prefab", matCoin2D, 1.25f);
            GameObject pfCoin3D = BuildCoinPrefab3D(Prefab3DFolder + "/PF3D_Coin.prefab", matEmerald3D);

            GameObject pfHeart2D = BuildSimple2DPrefab(Prefab2DFolder + "/PF2D_Heart.prefab", matHeart2D, 1.25f);
            GameObject pfHeart3D = BuildHeartPrefab3D(Prefab3DFolder + "/PF3D_Heart.prefab", matHeart3D);

            GameObject pfChest2D = BuildChestPrefab2D(Prefab2DFolder + "/PF2D_Chest.prefab", matChest2D);
            GameObject pfChest3D = BuildChestPrefab3D(Prefab3DFolder + "/PF3D_Chest.prefab", matWood3D, matGold3D);

            GameObject pfPortal2D = BuildSimple2DPrefab(Prefab2DFolder + "/PF2D_Portal.prefab", matPortal2D, 1.85f);
            GameObject pfPortal3D = BuildPortalPrefab3D(Prefab3DFolder + "/PF3D_Portal.prefab", matWall3D, matPortal3D);

            // 7. Create Shared Block Definitions & Item Catalog
            var keyItem = PocketGridMediaSynth.GetOrCreateIdentified<ItemDefinition>(DataFolder + "/Item_DungeonKey.asset");
            keyItem.displayName = "Dungeon Key";
            keyItem.kind = ItemKind.Key;
            keyItem.icon = texKey2D;
            EditorUtility.SetDirty(keyItem);

            var blockWall = PocketGridMediaSynth.GetOrCreateIdentified<ObstacleDefinition>(DataFolder + "/Block_StoneWall.asset");
            blockWall.displayName = "Stone Wall";
            blockWall.description = "Solid dungeon wall. Blocks both Hero and Slimes in 2D and 3D.";
            blockWall.editorColor = new Color(0.45f, 0.50f, 0.56f);
            blockWall.icon = texWall2D;
            blockWall.prefab = pfWall3D;
            blockWall.prefab2D = pfWall2D;
            blockWall.isSolid = true;
            EditorUtility.SetDirty(blockWall);

            var blockTorch = PocketGridMediaSynth.GetOrCreateIdentified<ObstacleDefinition>(DataFolder + "/Block_TorchPillar.asset");
            blockTorch.displayName = "Torch Pillar";
            blockTorch.description = "Glowing dungeon brazier! Casts warm flickering light in 3D mode.";
            blockTorch.editorColor = new Color(0.95f, 0.56f, 0.22f);
            blockTorch.icon = texTorch2D;
            blockTorch.prefab = pfTorch3D;
            blockTorch.prefab2D = pfTorch2D;
            blockTorch.isSolid = true;
            blockTorch.isDecorative = true;
            EditorUtility.SetDirty(blockTorch);

            var blockHero = PocketGridMediaSynth.GetOrCreateIdentified<PlayerDefinition>(DataFolder + "/Block_Hero.asset");
            blockHero.displayName = "Dungeon Hero";
            blockHero.description = "Your playable Hero! Move with WASD/Arrows, Slash with Space/Click, Dash with Shift, Interact with E.";
            blockHero.editorColor = new Color(0.22f, 0.78f, 0.48f);
            blockHero.icon = texHero2D;
            blockHero.prefab = pfHero3D;
            blockHero.prefab2D = pfHero2D;
            blockHero.maxHealth = 6;
            blockHero.moveSpeed = 6.4f;
            blockHero.attackDamage = 1;
            EditorUtility.SetDirty(blockHero);

            var blockSlime = PocketGridMediaSynth.GetOrCreateIdentified<EnemyDefinition>(DataFolder + "/Block_Slime.asset");
            blockSlime.displayName = "Crimson Slime";
            blockSlime.description = "Bouncy dungeon slime. Patrols, chases on sight, and drops coins when defeated.";
            blockSlime.editorColor = new Color(0.94f, 0.28f, 0.34f);
            blockSlime.icon = texSlime2D;
            blockSlime.prefab = pfSlime3D;
            blockSlime.prefab2D = pfSlime2D;
            blockSlime.maxHealth = 2;
            blockSlime.moveSpeed = 2.7f;
            blockSlime.contactDamage = 1;
            blockSlime.rewardCoins = 3;
            EditorUtility.SetDirty(blockSlime);

            var blockKey = PocketGridMediaSynth.GetOrCreateIdentified<PickableDefinition>(DataFolder + "/Block_GoldenKey.asset");
            blockKey.displayName = "Golden Key";
            blockKey.description = "Unlocks the Treasure Chest in this dungeon room!";
            blockKey.editorColor = new Color(1f, 0.84f, 0.22f);
            blockKey.icon = texKey2D;
            blockKey.prefab = pfKey3D;
            blockKey.prefab2D = pfKey2D;
            blockKey.item = keyItem;
            blockKey.action = PickableAction.Key;
            blockKey.itemKey = keyItem.Id;
            blockKey.amount = 1;
            EditorUtility.SetDirty(blockKey);

            var blockCoin = PocketGridMediaSynth.GetOrCreateIdentified<PickableDefinition>(DataFolder + "/Block_EmeraldCoin.asset");
            blockCoin.displayName = "Emerald Gem";
            blockCoin.description = "Walk over to collect +1 Coin with a crisp sparkle & chime.";
            blockCoin.editorColor = new Color(0.26f, 0.90f, 0.54f);
            blockCoin.icon = texCoin2D;
            blockCoin.prefab = pfCoin3D;
            blockCoin.prefab2D = pfCoin2D;
            blockCoin.action = PickableAction.Coins;
            blockCoin.amount = 1;
            EditorUtility.SetDirty(blockCoin);

            var blockHeart = PocketGridMediaSynth.GetOrCreateIdentified<PickableDefinition>(DataFolder + "/Block_Heart.asset");
            blockHeart.displayName = "Heart Pickup";
            blockHeart.description = "Restores +2 HP when collected.";
            blockHeart.editorColor = new Color(0.98f, 0.32f, 0.52f);
            blockHeart.icon = texHeart2D;
            blockHeart.prefab = pfHeart3D;
            blockHeart.prefab2D = pfHeart2D;
            blockHeart.action = PickableAction.Health;
            blockHeart.amount = 2;
            EditorUtility.SetDirty(blockHeart);

            var blockChest = PocketGridMediaSynth.GetOrCreateIdentified<InteractableDefinition>(DataFolder + "/Block_TreasureChest.asset");
            blockChest.displayName = "Locked Chest";
            blockChest.description = "Requires the Golden Key! Press [E] nearby to open for +5 bonus coins.";
            blockChest.editorColor = new Color(0.95f, 0.66f, 0.20f);
            blockChest.icon = texChest2D;
            blockChest.prefab = pfChest3D;
            blockChest.prefab2D = pfChest2D;
            blockChest.action = InteractableAction.Bonus;
            blockChest.requiredKey = keyItem;
            blockChest.requiredKeyId = keyItem.Id;
            blockChest.oneShot = true;
            EditorUtility.SetDirty(blockChest);

            var blockPortal = PocketGridMediaSynth.GetOrCreateIdentified<TriggerDefinition>(DataFolder + "/Block_ExitPortal.asset");
            blockPortal.displayName = "Exit Portal";
            blockPortal.description = "Step onto the swirling portal to clear the dungeon room and win!";
            blockPortal.editorColor = new Color(0.22f, 0.88f, 0.98f);
            blockPortal.icon = texPortal2D;
            blockPortal.prefab = pfPortal3D;
            blockPortal.prefab2D = pfPortal2D;
            blockPortal.action = TriggerAction.EndLevel;
            blockPortal.oneShot = true;
            EditorUtility.SetDirty(blockPortal);

            // 8. Build the SINGLE SHARED 13x9 Zelda Dungeon Room Layout
            var room = PocketGridMediaSynth.GetOrCreateIdentified<LevelDefinition>(LevelPath);
            room.displayName = "Crypt of the Grid (Room 01)";
            room.description = "Shared 13x9 dungeon grid used by BOTH 2D Dungeon Crawler and 3D Dungeon Crawler!";
            room.columns = 13;
            room.rows = 9;
            room.cellSize = 2f;
            room.origin = Vector3.zero;
            room.placements.Clear();

            // Perimeter walls
            for (int x = 0; x < 13; x++)
            {
                AddCell(room, blockWall, x, 0);
                AddCell(room, blockWall, x, 8);
            }
            for (int y = 1; y < 8; y++)
            {
                AddCell(room, blockWall, 0, y);
                AddCell(room, blockWall, 12, y);
            }

            // Interior dungeon alcoves & glowing torch pillars
            AddCell(room, blockWall, 4, 5);
            AddCell(room, blockWall, 4, 6);
            AddCell(room, blockWall, 8, 5);
            AddCell(room, blockWall, 8, 6);
            AddCell(room, blockTorch, 3, 2);
            AddCell(room, blockTorch, 9, 2);
            AddCell(room, blockTorch, 4, 7);
            AddCell(room, blockTorch, 8, 7);

            // Hero, Slimes, Key, Chest, Loot, Exit Portal
            AddCell(room, blockHero, 6, 1);
            AddCell(room, blockSlime, 3, 4);
            AddCell(room, blockSlime, 9, 4);
            AddCell(room, blockSlime, 6, 5);

            AddCell(room, blockKey, 2, 6);
            AddCell(room, blockChest, 10, 6);
            AddCell(room, blockCoin, 2, 2);
            AddCell(room, blockCoin, 10, 2);
            AddCell(room, blockCoin, 6, 3);
            AddCell(room, blockHeart, 6, 6);
            AddCell(room, blockPortal, 6, 7);

            EditorUtility.SetDirty(room);

            // 9. Wire the Shared GameDatabase
            var db = PocketGridMediaSynth.GetOrCreateIdentified<GameDatabase>(DatabasePath);
            db.gameTitle = "PocketGrid Dungeon";
            db.description = "Single-screen Zelda-style dungeon. Edit once, play in 2D Retro or 3D Remix!";
            db.cartridgeMode = CartridgeMode.Dungeon2D3D;
            db.scene2DPath = Scene2DPath;
            db.scene3DPath = Scene3DPath;
            db.thumbnailPath = Thumb2DPath;
            db.levels.Clear();
            db.levels.Add(room);
            db.players.Clear();
            db.players.Add(blockHero);
            db.enemies.Clear();
            db.enemies.Add(blockSlime);
            db.bosses.Clear();
            db.interactables.Clear();
            db.interactables.Add(blockChest);
            db.pickables.Clear();
            db.pickables.Add(blockKey);
            db.pickables.Add(blockCoin);
            db.pickables.Add(blockHeart);
            db.triggers.Clear();
            db.triggers.Add(blockPortal);
            db.obstacles.Clear();
            db.obstacles.Add(blockWall);
            db.obstacles.Add(blockTorch);
            db.items.Clear();
            db.items.Add(keyItem);
            db.InvalidateCache();
            EditorUtility.SetDirty(db);

            AssetDatabase.SaveAssets();

            // 10. Build BOTH Playable Scenes reading the EXACT SAME GameDatabase & LevelDefinition!
            BuildPlayableScene(Scene2DPath, is3D: false, db, levelEvents, audioEvents, feedbackEvents, palette2D, playerData, activeHotspots, matFloor2D);
            BuildPlayableScene(Scene3DPath, is3D: true, db, levelEvents, audioEvents, feedbackEvents, palette3D, playerData, activeHotspots, matFloor3D);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PocketGrid] Generated 2D Dungeon Crawler + 3D Dungeon Crawler (Shared Grid!) successfully.", db);
            return db;
        }

        private static void AddCell(LevelDefinition level, HotspotDefinition def, int x, int y)
        {
            level.placements.Add(new HotspotPlacement { definitionId = def.Id, x = x, y = y, enabled = true });
        }

        private static void BuildPlayableScene(
            string scenePath,
            bool is3D,
            GameDatabase db,
            LevelEventChannel levelEvents,
            AudioEventChannel audioEvents,
            FeedbackEventChannel feedbackEvents,
            PrototypeFeedbackPaletteSO palette,
            PlayerData playerData,
            HotspotRuntimeSet activeHotspots,
            Material floorMat)
        {
            var prevScene = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);

            // Lighting
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = is3D ? new Color(0.30f, 0.34f, 0.42f) : new Color(0.95f, 0.95f, 0.95f);

            var lightGo = new GameObject("DungeonLight");
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = is3D ? 1.25f : 0.8f;
            dirLight.color = is3D ? new Color(1f, 0.94f, 0.84f) : Color.white;
            dirLight.shadows = is3D ? LightShadows.Soft : LightShadows.None;
            lightGo.transform.rotation = Quaternion.Euler(is3D ? 52f : 90f, is3D ? -32f : 0f, 0f);

            // GameManager
            var gmGo = new GameObject(is3D ? "PocketGrid_GameManager_3D" : "PocketGrid_GameManager_2D");
            var gm = gmGo.AddComponent<GameManager>();
            gm.SetPresentationMode(is3D ? PresentationMode.Default3D : PresentationMode.TopDown2D);
            gm.ConfigureReferences(db, levelEvents, audioEvents, feedbackEvents, palette, playerData, activeHotspots, floorMat);

            // Audio & Feedback Pools + HUD
            var audioPool = gmGo.AddComponent<AudioPoolPlayer>();
            audioPool.SetChannel(audioEvents);

            var feedbackPool = gmGo.AddComponent<FeedbackPoolPlayer>();
            feedbackPool.SetChannels(feedbackEvents, audioEvents);

            var presenter = gmGo.AddComponent<PocketGridFeedbackPresenter>();
            presenter.SetChannel(feedbackEvents);

            var hud = gmGo.AddComponent<PocketGridHud>();
            hud.ConfigureReferences(gm, playerData.coins, playerData.health, playerData.keys, levelEvents, puzzleMode: false);

            PocketGridSceneValidator.VerifyAndRepairGameManager(gm);

            // Camera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = is3D ? new Color(0.08f, 0.09f, 0.12f) : new Color(0.06f, 0.08f, 0.09f);

            if (!is3D)
            {
                cam.orthographic = true;
                cam.orthographicSize = 11f;
                camGo.transform.position = new Vector3(12f, 16f, 8f);
                camGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var cam2D = camGo.AddComponent<SingleRoomCamera2D>();
                cam2D.ConfigureReferences(gm, feedbackEvents);
            }
            else
            {
                cam.orthographic = false;
                cam.fieldOfView = 46f;
                camGo.transform.position = new Vector3(12f, 15f, -4f);
                camGo.transform.LookAt(new Vector3(12f, 0.5f, 8f));
                var cam3D = camGo.AddComponent<DungeonCamera3D>();
                cam3D.ConfigureReferences(activeHotspots, feedbackEvents);
            }

            EditorSceneManager.SaveScene(scene, scenePath);
            EditorSceneManager.CloseScene(scene, true);
            if (prevScene.IsValid() && prevScene.isLoaded)
                SceneManager.SetActiveScene(prevScene);
        }

        private static PrototypeFeedbackPaletteSO BuildFeedbackPalette(string tag, bool is3D)
        {
            Material vfxMat = PocketGridMediaSynth.CreateParticleMaterial(MatFolder + $"/MatVfx_{tag}.mat", Color.white, additive: true);
            ParticleSystem vfxSlash = PocketGridMediaSynth.CreateBurstVfxPrefab(VfxFolder + $"/VFX_{tag}_Slash.prefab", vfxMat, is3D ? new Color(1f, 0.9f, 0.45f) : Color.white, is3D ? 18 : 10, is3D ? 7f : 4.5f, is3D ? 0.28f : 0.22f, 0.28f, false);
            ParticleSystem vfxHit = PocketGridMediaSynth.CreateBurstVfxPrefab(VfxFolder + $"/VFX_{tag}_Hit.prefab", vfxMat, new Color(1f, 0.35f, 0.35f), is3D ? 24 : 14, is3D ? 8.5f : 5.5f, is3D ? 0.34f : 0.24f, 0.36f, is3D);
            ParticleSystem vfxLoot = PocketGridMediaSynth.CreateBurstVfxPrefab(VfxFolder + $"/VFX_{tag}_Loot.prefab", vfxMat, new Color(1f, 0.88f, 0.28f), is3D ? 22 : 12, is3D ? 6.5f : 4.2f, is3D ? 0.26f : 0.20f, 0.42f, false);

            string pfx = is3D ? "SFX3D_" : "SFX2D_";
            AudioCueSO cueSlash = PocketGridMediaSynth.CreateAudioCue(DataFolder + $"/Cue_{tag}_Slash.asset", AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + $"/{pfx}Slash.wav"));
            AudioCueSO cueHit = PocketGridMediaSynth.CreateAudioCue(DataFolder + $"/Cue_{tag}_Hit.asset", AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + $"/{pfx}Hit.wav"));
            AudioCueSO cuePop = PocketGridMediaSynth.CreateAudioCue(DataFolder + $"/Cue_{tag}_Pop.asset", AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + $"/{pfx}Pop.wav"));
            AudioCueSO cueCoin = PocketGridMediaSynth.CreateAudioCue(DataFolder + $"/Cue_{tag}_Coin.asset", AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + $"/{pfx}Coin.wav"));
            AudioCueSO cueKey = PocketGridMediaSynth.CreateAudioCue(DataFolder + $"/Cue_{tag}_Key.asset", AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + $"/{pfx}Key.wav"));
            AudioCueSO cueLocked = PocketGridMediaSynth.CreateAudioCue(DataFolder + $"/Cue_{tag}_Locked.asset", AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + $"/{pfx}Locked.wav"));
            AudioCueSO cueDash = PocketGridMediaSynth.CreateAudioCue(DataFolder + $"/Cue_{tag}_Dash.asset", AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + $"/{pfx}Dash.wav"));

            float shakeScale = is3D ? 1.85f : 0.85f;
            var pal = PocketGridMediaSynth.GetOrCreateAsset<PrototypeFeedbackPaletteSO>(DataFolder + $"/Dungeon_Palette_{tag}.asset");
            pal.onPlayerAttack = PocketGridMediaSynth.CreateFeedbackCue(DataFolder + $"/FB_{tag}_Attack.asset", cueSlash, vfxSlash, Color.white, true, 0.18f, 0.08f * shakeScale);
            pal.onPlayerDash = PocketGridMediaSynth.CreateFeedbackCue(DataFolder + $"/FB_{tag}_Dash.asset", cueDash, vfxSlash, new Color(0.65f, 0.92f, 1f), true, 0.22f, 0.05f * shakeScale);
            pal.onEnemyHit = PocketGridMediaSynth.CreateFeedbackCue(DataFolder + $"/FB_{tag}_Hit.asset", cueHit, vfxHit, new Color(1f, 0.42f, 0.35f), true, 0.34f, 0.22f * shakeScale);
            ConfigurePopup(pal.onEnemyHit, "POW!", 30, new Color(1f, 0.48f, 0.32f), true, new Color(1f, 0.90f, 0.30f));

            pal.onEnemyDefeated = PocketGridMediaSynth.CreateFeedbackCue(DataFolder + $"/FB_{tag}_Defeat.asset", cuePop, vfxHit, new Color(1f, 0.28f, 0.45f), false, 0f, 0.38f * shakeScale);
            ConfigurePopup(pal.onEnemyDefeated, "HUGEE!", 38, new Color(1f, 0.86f, 0.24f), true, new Color(1f, 0.45f, 0.25f));

            pal.onPickupCoin = PocketGridMediaSynth.CreateFeedbackCue(DataFolder + $"/FB_{tag}_Coin.asset", cueCoin, vfxLoot, new Color(0.32f, 1f, 0.58f), false, 0f, 0.04f * shakeScale);
            ConfigurePopup(pal.onPickupCoin, "+10!", 26, new Color(0.45f, 1f, 0.62f), false, Color.white);

            pal.onPickupKey = PocketGridMediaSynth.CreateFeedbackCue(DataFolder + $"/FB_{tag}_Key.asset", cueKey, vfxLoot, new Color(1f, 0.86f, 0.24f), false, 0f, 0.16f * shakeScale);
            ConfigurePopup(pal.onPickupKey, "KEY!", 32, new Color(1f, 0.88f, 0.28f), false, Color.white);

            pal.onPickupHealth = PocketGridMediaSynth.CreateFeedbackCue(DataFolder + $"/FB_{tag}_Heart.asset", cueKey, vfxLoot, new Color(1f, 0.36f, 0.56f), false, 0f, 0.08f * shakeScale);
            ConfigurePopup(pal.onPickupHealth, "+HP!", 28, new Color(1f, 0.44f, 0.62f), false, Color.white);

            pal.onInteractSuccess = PocketGridMediaSynth.CreateFeedbackCue(DataFolder + $"/FB_{tag}_Chest.asset", cueKey, vfxLoot, new Color(1f, 0.84f, 0.24f), true, 0.35f, 0.28f * shakeScale);
            ConfigurePopup(pal.onInteractSuccess, "OPEN!", 34, new Color(1f, 0.88f, 0.32f), true, new Color(1f, 0.85f, 0.25f));

            pal.onInteractLocked = PocketGridMediaSynth.CreateFeedbackCue(DataFolder + $"/FB_{tag}_Locked.asset", cueLocked, null, new Color(1f, 0.4f, 0.35f), true, 0.22f, 0.14f * shakeScale);
            ConfigurePopup(pal.onInteractLocked, "LOCKED!", 26, new Color(1f, 0.42f, 0.38f), false, Color.white);

            pal.onTriggerActivated = PocketGridMediaSynth.CreateFeedbackCue(DataFolder + $"/FB_{tag}_Portal.asset", cueKey, vfxLoot, new Color(0.28f, 0.92f, 1f), true, 0.25f, 0.32f * shakeScale);
            ConfigurePopup(pal.onTriggerActivated, "CLEAR!", 40, new Color(0.36f, 0.94f, 1f), false, Color.white);

            pal.onVictoryToast = pal.onInteractSuccess;
            pal.onDefeatToast = pal.onInteractLocked;
            EditorUtility.SetDirty(pal);
            return pal;
        }

        private static void ConfigurePopup(FeedbackCueSO cue, string text, int size, Color color, bool outlineHit, Color hitOutlineCol)
        {
            if (cue == null) return;
            cue.popupText = text;
            cue.popupFont = StudioBrand.Heading;
            cue.popupFontSize = size;
            cue.popupTextColor = color;
            cue.popupOutlineColor = new Color(0.06f, 0.05f, 0.09f, 1f);
            cue.popupOutlineWidth = 2.6f;
            cue.popupBounceScale = 1.4f;
            cue.triggerHitOutline = outlineHit;
            cue.hitOutlineColor = hitOutlineCol;
            cue.hitOutlineThickness = 0.10f;
            cue.hitOutlineDuration = 0.18f;
            EditorUtility.SetDirty(cue);
        }

        // --- Prefab Builders (2D Retro + 3D Remix) ---

        private static GameObject BuildWallPrefab2D(string path, Material mat)
        {
            var go = new GameObject("PF2D_Wall");
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1.96f, 2f, 1.96f);
            col.center = new Vector3(0f, 1f, 0f);
            PocketGridMediaSynth.CreateFlat2DQuadChild(go.transform, "Sprite2D", mat, 2.0f, 0.06f);
            return PocketGridMediaSynth.SavePrefabAndDestroy(go, path);
        }

        private static GameObject BuildWallPrefab3D(string path, Material wallMat, Material capMat)
        {
            var go = new GameObject("PF3D_Wall");
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1.96f, 2f, 1.96f);
            col.center = new Vector3(0f, 1f, 0f);
            PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "StoneBlock", PrimitiveType.Cube, new Vector3(0f, 0.85f, 0f), new Vector3(1.96f, 1.7f, 1.96f), wallMat);
            PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "MossCap", PrimitiveType.Cube, new Vector3(0f, 1.76f, 0f), new Vector3(2.02f, 0.16f, 2.02f), capMat);
            return PocketGridMediaSynth.SavePrefabAndDestroy(go, path);
        }

        private static GameObject BuildTorchPrefab2D(string path, Material mat)
        {
            var go = new GameObject("PF2D_Torch");
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1.5f, 2f, 1.5f);
            col.center = new Vector3(0f, 1f, 0f);
            PocketGridMediaSynth.CreateFlat2DQuadChild(go.transform, "Sprite2D", mat, 1.85f, 0.08f);
            return PocketGridMediaSynth.SavePrefabAndDestroy(go, path);
        }

        private static GameObject BuildTorchPrefab3D(string path, Material stoneMat, Material flameMat)
        {
            var go = new GameObject("PF3D_Torch");
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1.3f, 2f, 1.3f);
            col.center = new Vector3(0f, 1f, 0f);
            PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "Pillar", PrimitiveType.Cylinder, new Vector3(0f, 0.7f, 0f), new Vector3(0.85f, 0.7f, 0.85f), stoneMat);
            var flame = PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "Flame", PrimitiveType.Sphere, new Vector3(0f, 1.65f, 0f), new Vector3(0.45f, 0.65f, 0.45f), flameMat);

            var lightGo = new GameObject("TorchLight");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(1f, 0.66f, 0.28f);
            pt.intensity = 5.5f;
            pt.range = 8.5f;

            var flicker = go.AddComponent<TorchFlicker>();
            flicker.Configure(pt, flame.transform);
            return PocketGridMediaSynth.SavePrefabAndDestroy(go, path);
        }

        private static GameObject BuildHeroPrefab2D(string path, Material mat, HotspotRuntimeSet set, FeedbackEventChannel fb, PrototypeFeedbackPaletteSO pal)
        {
            var go = new GameObject("PF2D_Hero") { tag = "Player" };
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.6f;
            cc.radius = 0.52f;
            cc.center = new Vector3(0f, 0.8f, 0f);
            PocketGridMediaSynth.CreateFlat2DQuadChild(go.transform, "Sprite2D", mat, 1.75f, 0.16f);
            go.AddComponent<HotspotRuntimeBinding>();
            go.AddComponent<TransformPunch>();
            go.AddComponent<HitFlashEffect>();
            var ctrl = go.AddComponent<TopDown2DPlayerController>();
            ctrl.ConfigureReferences(set, fb, pal);
            return PocketGridMediaSynth.SavePrefabAndDestroy(go, path);
        }

        private static GameObject BuildHeroPrefab3D(string path, Material tunicMat, Material shieldMat, Material goldMat, Material darkMat, HotspotRuntimeSet set, FeedbackEventChannel fb, PrototypeFeedbackPaletteSO pal)
        {
            var go = new GameObject("PF3D_Hero") { tag = "Player" };
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.6f;
            cc.radius = 0.46f;
            cc.center = new Vector3(0f, 0.8f, 0f);

            var body = PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "Tunic", PrimitiveType.Capsule, new Vector3(0f, 0.85f, 0f), new Vector3(0.82f, 0.82f, 0.82f), tunicMat);
            PocketGridMediaSynth.CreatePrimitiveChild(body.transform, "Visor", PrimitiveType.Cube, new Vector3(0f, 0.35f, 0.42f), new Vector3(0.62f, 0.22f, 0.28f), darkMat);
            PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "Shield", PrimitiveType.Cube, new Vector3(-0.56f, 0.85f, 0.18f), new Vector3(0.16f, 0.72f, 0.56f), shieldMat);
            PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "Sword", PrimitiveType.Cube, new Vector3(0.56f, 0.82f, 0.35f), new Vector3(0.12f, 0.16f, 1.05f), goldMat);

            go.AddComponent<HotspotRuntimeBinding>();
            go.AddComponent<TransformPunch>();
            go.AddComponent<HitFlashEffect>();
            var ctrl = go.AddComponent<Dungeon3DPlayerController>();
            ctrl.ConfigureReferences(set, fb, pal);
            return PocketGridMediaSynth.SavePrefabAndDestroy(go, path);
        }

        private static GameObject BuildSlimePrefab2D(string path, Material mat, HotspotRuntimeSet set)
        {
            var go = new GameObject("PF2D_Slime");
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.2f;
            cc.radius = 0.52f;
            cc.center = new Vector3(0f, 0.6f, 0f);
            PocketGridMediaSynth.CreateFlat2DQuadChild(go.transform, "Sprite2D", mat, 1.65f, 0.14f);
            go.AddComponent<HotspotRuntimeBinding>();
            go.AddComponent<TransformPunch>();
            go.AddComponent<HitFlashEffect>();
            var ai = go.AddComponent<DungeonEnemyController>();
            ai.Configure(set, topDown2D: true);
            return PocketGridMediaSynth.SavePrefabAndDestroy(go, path);
        }

        private static GameObject BuildSlimePrefab3D(string path, Material slimeMat, Material eyeMat, HotspotRuntimeSet set)
        {
            var go = new GameObject("PF3D_Slime");
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.2f;
            cc.radius = 0.52f;
            cc.center = new Vector3(0f, 0.6f, 0f);

            var body = PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "SlimeBody", PrimitiveType.Sphere, new Vector3(0f, 0.56f, 0f), new Vector3(1.15f, 0.92f, 1.15f), slimeMat);
            PocketGridMediaSynth.CreatePrimitiveChild(body.transform, "EyeL", PrimitiveType.Sphere, new Vector3(-0.22f, 0.14f, 0.42f), new Vector3(0.18f, 0.22f, 0.14f), eyeMat);
            PocketGridMediaSynth.CreatePrimitiveChild(body.transform, "EyeR", PrimitiveType.Sphere, new Vector3(0.22f, 0.14f, 0.42f), new Vector3(0.18f, 0.22f, 0.14f), eyeMat);

            go.AddComponent<HotspotRuntimeBinding>();
            go.AddComponent<TransformPunch>();
            go.AddComponent<HitFlashEffect>();
            var ai = go.AddComponent<DungeonEnemyController>();
            ai.Configure(set, topDown2D: false);
            return PocketGridMediaSynth.SavePrefabAndDestroy(go, path);
        }

        private static GameObject BuildSimple2DPrefab(string path, Material mat, float size)
        {
            var go = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            PocketGridMediaSynth.CreateFlat2DQuadChild(go.transform, "Sprite2D", mat, size, 0.12f);
            go.AddComponent<HotspotRuntimeBinding>();
            go.AddComponent<TransformPunch>();
            return PocketGridMediaSynth.SavePrefabAndDestroy(go, path);
        }

        private static GameObject BuildChestPrefab2D(string path, Material mat)
        {
            var go = new GameObject("PF2D_Chest");
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1.3f, 1.2f, 1.3f);
            col.center = new Vector3(0f, 0.6f, 0f);
            PocketGridMediaSynth.CreateFlat2DQuadChild(go.transform, "Sprite2D", mat, 1.65f, 0.13f);
            go.AddComponent<HotspotRuntimeBinding>();
            go.AddComponent<TransformPunch>();
            return PocketGridMediaSynth.SavePrefabAndDestroy(go, path);
        }

        private static GameObject BuildChestPrefab3D(string path, Material woodMat, Material goldMat)
        {
            var go = new GameObject("PF3D_Chest");
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1.3f, 1.0f, 1.0f);
            col.center = new Vector3(0f, 0.5f, 0f);
            PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "Base", PrimitiveType.Cube, new Vector3(0f, 0.36f, 0f), new Vector3(1.25f, 0.72f, 0.92f), woodMat);
            PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "Lid", PrimitiveType.Cube, new Vector3(0f, 0.80f, 0f), new Vector3(1.32f, 0.24f, 0.98f), goldMat);
            PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "Lock", PrimitiveType.Cube, new Vector3(0f, 0.62f, 0.48f), new Vector3(0.26f, 0.30f, 0.14f), goldMat);
            go.AddComponent<HotspotRuntimeBinding>();
            go.AddComponent<TransformPunch>();
            return PocketGridMediaSynth.SavePrefabAndDestroy(go, path);
        }

        private static GameObject BuildKeyPrefab3D(string path, Material goldMat)
        {
            var go = new GameObject("PF3D_Key");
            PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "Bow", PrimitiveType.Sphere, new Vector3(0f, 1.1f, 0f), new Vector3(0.45f, 0.45f, 0.24f), goldMat);
            PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "Shaft", PrimitiveType.Cube, new Vector3(0f, 0.66f, 0f), new Vector3(0.16f, 0.62f, 0.16f), goldMat);
            PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "Teeth", PrimitiveType.Cube, new Vector3(0.18f, 0.48f, 0f), new Vector3(0.28f, 0.14f, 0.14f), goldMat);
            go.AddComponent<HotspotRuntimeBinding>();
            go.AddComponent<TransformPunch>();
            return PocketGridMediaSynth.SavePrefabAndDestroy(go, path);
        }

        private static GameObject BuildCoinPrefab3D(string path, Material emeraldMat)
        {
            var go = new GameObject("PF3D_Coin");
            var gem = PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "Gem", PrimitiveType.Cube, new Vector3(0f, 0.78f, 0f), new Vector3(0.48f, 0.68f, 0.48f), emeraldMat);
            gem.transform.localRotation = Quaternion.Euler(35f, 45f, 0f);
            go.AddComponent<HotspotRuntimeBinding>();
            go.AddComponent<TransformPunch>();
            return PocketGridMediaSynth.SavePrefabAndDestroy(go, path);
        }

        private static GameObject BuildHeartPrefab3D(string path, Material heartMat)
        {
            var go = new GameObject("PF3D_Heart");
            PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "LobeL", PrimitiveType.Sphere, new Vector3(-0.18f, 0.92f, 0f), new Vector3(0.42f, 0.42f, 0.34f), heartMat);
            PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "LobeR", PrimitiveType.Sphere, new Vector3(0.18f, 0.92f, 0f), new Vector3(0.42f, 0.42f, 0.34f), heartMat);
            var tip = PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "Tip", PrimitiveType.Cube, new Vector3(0f, 0.68f, 0f), new Vector3(0.42f, 0.42f, 0.30f), heartMat);
            tip.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            go.AddComponent<HotspotRuntimeBinding>();
            go.AddComponent<TransformPunch>();
            return PocketGridMediaSynth.SavePrefabAndDestroy(go, path);
        }

        private static GameObject BuildPortalPrefab3D(string path, Material stoneMat, Material portalMat)
        {
            var go = new GameObject("PF3D_Portal");
            PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "Pad", PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(1.65f, 0.12f, 1.65f), stoneMat);
            PocketGridMediaSynth.CreatePrimitiveChild(go.transform, "Vortex", PrimitiveType.Cylinder, new Vector3(0f, 0.22f, 0f), new Vector3(1.22f, 0.08f, 1.22f), portalMat);
            go.AddComponent<HotspotRuntimeBinding>();
            go.AddComponent<TransformPunch>();
            return PocketGridMediaSynth.SavePrefabAndDestroy(go, path);
        }

        // --- Procedural Pixel-Art 16x16 Sprites ---

        private static void GeneratePixelArtTextures()
        {
            // Floor Tile
            PocketGridMediaSynth.WritePixelArtPng(TexFolder + "/Tex2D_Floor.png", new[]
            {
                "bbbbbbbbbbbbbbbb",
                "baaaaaaaaaaaaaab",
                "baacaaaaaaaaaaab",
                "baaaaaaaaaaaaaab",
                "baaaaaaabaaaaaab",
                "baaaaaaaaaaaaaab",
                "baaaaaaaaaacaaab",
                "bbbbbbbbbbbbbbbb",
                "baaaaaaaaaaaaaab",
                "baaaacaaaaaaaaab",
                "baaaaaaaaaaaaaab",
                "baaaaaaabaaaaaab",
                "baaaaaaaaaaaaaab",
                "baaaaaaaaaaaaaab",
                "baacaaaaaaaaaaab",
                "bbbbbbbbbbbbbbbb"
            }, new Dictionary<char, Color32>
            {
                ['a'] = new Color32(42, 54, 48, 255),
                ['b'] = new Color32(30, 38, 35, 255),
                ['c'] = new Color32(52, 68, 60, 255)
            });

            // Dungeon Stone Wall
            PocketGridMediaSynth.WritePixelArtPng(TexFolder + "/Tex2D_Wall.png", new[]
            {
                "dddddddddddddddd",
                "dccccccddccccccd",
                "dccccccddccccccd",
                "dbbbbbbddbbbbbbd",
                "dddddddddddddddd",
                "dccddccccccddccd",
                "dccddccccccddccd",
                "dbbddbbbbbbddbbd",
                "dddddddddddddddd",
                "dccccccddccccccd",
                "dccccccddccccccd",
                "dbbbbbbddbbbbbbd",
                "dddddddddddddddd",
                "dccddccccccddccd",
                "dbbddbbbbbbddbbd",
                "dddddddddddddddd"
            }, new Dictionary<char, Color32>
            {
                ['c'] = new Color32(118, 128, 142, 255),
                ['b'] = new Color32(84, 94, 108, 255),
                ['d'] = new Color32(44, 50, 60, 255)
            });

            // Glowing Brazier / Torch
            PocketGridMediaSynth.WritePixelArtPng(TexFolder + "/Tex2D_Torch.png", new[]
            {
                "......yy........",
                ".....yyyy.......",
                "....yoooo.......",
                "....yoooyy......",
                "...yooroooy.....",
                "...yorrrooy.....",
                "....orrrro......",
                "...dddddddd.....",
                "..dssssssssd....",
                "..dssssssssd....",
                "...dddddddd.....",
                "....dssssd......",
                "....dssssd......",
                "...ddssssdd.....",
                "..dddddddddd....",
                "................"
            }, new Dictionary<char, Color32>
            {
                ['y'] = new Color32(255, 240, 110, 255),
                ['o'] = new Color32(255, 148, 42, 255),
                ['r'] = new Color32(230, 62, 36, 255),
                ['s'] = new Color32(106, 116, 128, 255),
                ['d'] = new Color32(42, 46, 54, 255)
            });

            // Retro Zelda-style Green Tunic Hero
            PocketGridMediaSynth.WritePixelArtPng(TexFolder + "/Tex2D_Hero.png", new[]
            {
                ".....gggggg.....",
                "....gggggggg....",
                "...ggyyyyyygg...",
                "...gssssssssg...",
                "...gsdssssdsg...",
                "...gssssssssg...",
                "....gggggggg....",
                "..bbggggggggyy..",
                "..bbggggggggyy..",
                "..bbggyyyyggyy..",
                "..bbgggggggg....",
                "....gggggggg....",
                "....ggg..ggg....",
                "....ddd..ddd....",
                "...dddd..dddd...",
                "................"
            }, new Dictionary<char, Color32>
            {
                ['g'] = new Color32(52, 186, 94, 255),
                ['y'] = new Color32(255, 212, 68, 255),
                ['s'] = new Color32(252, 206, 168, 255),
                ['d'] = new Color32(42, 34, 34, 255),
                ['b'] = new Color32(62, 142, 240, 255)
            });

            // Bouncy Crimson Slime
            PocketGridMediaSynth.WritePixelArtPng(TexFolder + "/Tex2D_Slime.png", new[]
            {
                "................",
                "................",
                ".....rrrrrr.....",
                "...rrppppprrr...",
                "..rrpprrrrrrrr..",
                "..rrrrrrrrrrrr..",
                ".rrrrwwrrwwrrrr.",
                ".rrrrwdrrwdrrrr.",
                ".rrrrrrrrrrrrrr.",
                ".rrrrrrrrrrrrrr.",
                ".rrddddddddddrr.",
                "..rrrrrrrrrrrr..",
                "..dddddddddddd..",
                "................",
                "................",
                "................"
            }, new Dictionary<char, Color32>
            {
                ['r'] = new Color32(232, 54, 72, 255),
                ['p'] = new Color32(255, 132, 146, 255),
                ['w'] = new Color32(255, 255, 255, 255),
                ['d'] = new Color32(92, 18, 28, 255)
            });

            // Golden Key
            PocketGridMediaSynth.WritePixelArtPng(TexFolder + "/Tex2D_Key.png", new[]
            {
                ".....yyyyyy.....",
                "....yywwwwyy....",
                "...yyw....wyy...",
                "...yyw....wyy...",
                "....yywwwwyy....",
                ".....yyyyyy.....",
                ".......yy.......",
                ".......yy.......",
                ".......yyyyy....",
                ".......yy.......",
                ".......yyyy.....",
                ".......yy.......",
                ".......yy.......",
                ".......dd.......",
                "................",
                "................"
            }, new Dictionary<char, Color32>
            {
                ['y'] = new Color32(255, 206, 46, 255),
                ['w'] = new Color32(255, 248, 178, 255),
                ['d'] = new Color32(168, 114, 18, 255)
            });

            // Emerald Rupee / Coin
            PocketGridMediaSynth.WritePixelArtPng(TexFolder + "/Tex2D_Coin.png", new[]
            {
                ".......gg.......",
                "......gllg......",
                ".....gllllg.....",
                "....gllwwllg....",
                "....gllwwllg....",
                "....gllllllg....",
                "....gllllllg....",
                "....gllllllg....",
                "....gllllllg....",
                "....gllggllg....",
                ".....gllllg.....",
                "......gllg......",
                ".......gg.......",
                "................",
                "................",
                "................"
            }, new Dictionary<char, Color32>
            {
                ['g'] = new Color32(26, 152, 82, 255),
                ['l'] = new Color32(62, 232, 128, 255),
                ['w'] = new Color32(215, 255, 232, 255)
            });

            // Ruby Heart
            PocketGridMediaSynth.WritePixelArtPng(TexFolder + "/Tex2D_Heart.png", new[]
            {
                "................",
                "...rrr....rrr...",
                "..rpppr..rrrrr..",
                ".rppprrrrrrrrrr.",
                ".rppprrrrrrrrrr.",
                ".rrrrrrrrrrrrrr.",
                "..rrrrrrrrrrrr..",
                "...rrrrrrrrrr...",
                "....rrrrrrrr....",
                ".....rrrrrr.....",
                "......rrrr......",
                ".......rr.......",
                "................",
                "................",
                "................",
                "................"
            }, new Dictionary<char, Color32>
            {
                ['r'] = new Color32(242, 48, 92, 255),
                ['p'] = new Color32(255, 168, 188, 255)
            });

            // Locked Chest
            PocketGridMediaSynth.WritePixelArtPng(TexFolder + "/Tex2D_Chest.png", new[]
            {
                "................",
                "..yyyyyyyyyyyy..",
                ".ybbbbbbbbbbbby.",
                ".ybbbbbbbbbbbby.",
                ".ybbbbbbbbbbbby.",
                ".yyyyyyyyyyyyyy.",
                ".ybbbbyyyybbbby.",
                ".ybbbbyddybbbby.",
                ".ybbbbyyyybbbby.",
                ".ybbbbbbbbbbbby.",
                ".ybbbbbbbbbbbby.",
                ".yddddddddddddy.",
                "..yyyyyyyyyyyy..",
                "................",
                "................",
                "................"
            }, new Dictionary<char, Color32>
            {
                ['y'] = new Color32(255, 198, 52, 255),
                ['b'] = new Color32(156, 92, 42, 255),
                ['d'] = new Color32(84, 48, 20, 255)
            });

            // Swirling Exit Portal
            PocketGridMediaSynth.WritePixelArtPng(TexFolder + "/Tex2D_Portal.png", new[]
            {
                "....cccccccc....",
                "..ccbbbbbbbbcc..",
                ".cbbccccccccbbc.",
                ".cbcwwwwwwwwcbc.",
                "cbcwccccccccwcbc",
                "cbcwcbwwwwbcwcbc",
                "cbcwcwccccwcwcbc",
                "cbcwcwcwwcwcwcbc",
                "cbcwcwcwwcwcwcbc",
                "cbcwcwccccwcwcbc",
                "cbcwcbwwwwbcwcbc",
                "cbcwccccccccwcbc",
                ".cbcwwwwwwwwcbc.",
                ".cbbccccccccbbc.",
                "..ccbbbbbbbbcc..",
                "....cccccccc...."
            }, new Dictionary<char, Color32>
            {
                ['c'] = new Color32(48, 224, 246, 255),
                ['b'] = new Color32(34, 92, 168, 255),
                ['w'] = new Color32(228, 252, 255, 255)
            });
        }

        private static void GenerateAudioClips()
        {
            // 2D Retro 8-bit Chiptune SFX
            PocketGridMediaSynth.WriteWav(AudioFolder + "/SFX2D_Slash.wav", 0.14f, (t, d) =>
            {
                float env = 1f - t / d;
                float freq = Mathf.Lerp(980f, 220f, t / d);
                return PocketGridMediaSynth.SquareWave(2f * Mathf.PI * freq * t) * env * 0.32f;
            });
            PocketGridMediaSynth.WriteWav(AudioFolder + "/SFX2D_Hit.wav", 0.15f, (t, d) =>
            {
                float env = 1f - t / d;
                float freq = Mathf.Lerp(320f, 85f, t / d);
                return PocketGridMediaSynth.SquareWave(2f * Mathf.PI * freq * t) * env * 0.42f;
            });
            PocketGridMediaSynth.WriteWav(AudioFolder + "/SFX2D_Pop.wav", 0.22f, (t, d) =>
            {
                float env = 1f - t / d;
                float freq = t < 0.08f ? 440f : 660f;
                return PocketGridMediaSynth.SquareWave(2f * Mathf.PI * freq * t) * env * 0.36f;
            });
            PocketGridMediaSynth.WriteWav(AudioFolder + "/SFX2D_Coin.wav", 0.18f, (t, d) =>
            {
                float env = 1f - t / d;
                float freq = t < 0.06f ? 987.77f : 1318.51f; // Classic B5 -> E6 coin!
                return PocketGridMediaSynth.SquareWave(2f * Mathf.PI * freq * t) * env * 0.32f;
            });
            PocketGridMediaSynth.WriteWav(AudioFolder + "/SFX2D_Key.wav", 0.36f, (t, d) =>
            {
                float env = 1f - t / d;
                float freq = t < 0.10f ? 523.25f : t < 0.20f ? 659.25f : 1046.5f;
                return PocketGridMediaSynth.TriangleWave(2f * Mathf.PI * freq * t) * env * 0.45f;
            });
            PocketGridMediaSynth.WriteWav(AudioFolder + "/SFX2D_Locked.wav", 0.18f, (t, d) =>
            {
                float env = 1f - t / d;
                return PocketGridMediaSynth.SquareWave(2f * Mathf.PI * 130f * t) * env * 0.35f;
            });
            PocketGridMediaSynth.WriteWav(AudioFolder + "/SFX2D_Dash.wav", 0.12f, (t, d) =>
            {
                float env = 1f - t / d;
                float freq = Mathf.Lerp(260f, 620f, t / d);
                return PocketGridMediaSynth.TriangleWave(2f * Mathf.PI * freq * t) * env * 0.35f;
            });

            // 3D Punchy Layered SFX (warmer sub-bass + harmonics)
            PocketGridMediaSynth.WriteWav(AudioFolder + "/SFX3D_Slash.wav", 0.18f, (t, d) =>
            {
                float env = Mathf.Pow(1f - t / d, 1.4f);
                float f = Mathf.Lerp(740f, 140f, t / d);
                return (Mathf.Sin(2f * Mathf.PI * f * t) * 0.5f + PocketGridMediaSynth.TriangleWave(2f * Mathf.PI * f * 1.5f * t) * 0.3f) * env * 0.55f;
            });
            PocketGridMediaSynth.WriteWav(AudioFolder + "/SFX3D_Hit.wav", 0.20f, (t, d) =>
            {
                float env = Mathf.Pow(1f - t / d, 1.5f);
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(170f, 48f, t / d) * t);
                float crunch = PocketGridMediaSynth.SquareWave(2f * Mathf.PI * 240f * t) * 0.25f;
                return (sub * 0.75f + crunch) * env * 0.65f;
            });
            PocketGridMediaSynth.WriteWav(AudioFolder + "/SFX3D_Pop.wav", 0.28f, (t, d) =>
            {
                float env = Mathf.Pow(1f - t / d, 1.3f);
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(210f, 55f, t / d) * t);
                float shimmer = Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.3f;
                return (sub * 0.7f + shimmer) * env * 0.62f;
            });
            PocketGridMediaSynth.WriteWav(AudioFolder + "/SFX3D_Coin.wav", 0.24f, (t, d) =>
            {
                float env = Mathf.Pow(1f - t / d, 1.3f);
                float f = t < 0.08f ? 880f : 1318.5f;
                return (Mathf.Sin(2f * Mathf.PI * f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * f * 2f * t)) * env * 0.42f;
            });
            PocketGridMediaSynth.WriteWav(AudioFolder + "/SFX3D_Key.wav", 0.44f, (t, d) =>
            {
                float env = Mathf.Pow(1f - t / d, 1.2f);
                float f = t < 0.12f ? 523.25f : t < 0.24f ? 783.99f : 1046.5f;
                return (Mathf.Sin(2f * Mathf.PI * f * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * f * 1.5f * t)) * env * 0.45f;
            });
            PocketGridMediaSynth.WriteWav(AudioFolder + "/SFX3D_Locked.wav", 0.22f, (t, d) =>
            {
                float env = 1f - t / d;
                return Mathf.Sin(2f * Mathf.PI * 105f * t) * env * 0.55f;
            });
            PocketGridMediaSynth.WriteWav(AudioFolder + "/SFX3D_Dash.wav", 0.16f, (t, d) =>
            {
                float env = 1f - t / d;
                float f = Mathf.Lerp(180f, 480f, t / d);
                return Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.48f;
            });
        }

        private static void EnsureFolders()
        {
            PocketGridMediaSynth.EnsureFolder(Root);
            PocketGridMediaSynth.EnsureFolder(TexFolder);
            PocketGridMediaSynth.EnsureFolder(MatFolder);
            PocketGridMediaSynth.EnsureFolder(AudioFolder);
            PocketGridMediaSynth.EnsureFolder(VfxFolder);
            PocketGridMediaSynth.EnsureFolder(Prefab2DFolder);
            PocketGridMediaSynth.EnsureFolder(Prefab3DFolder);
            PocketGridMediaSynth.EnsureFolder(DataFolder);
            PocketGridMediaSynth.EnsureFolder(ScenesFolder);
        }
    }
}
#endif
