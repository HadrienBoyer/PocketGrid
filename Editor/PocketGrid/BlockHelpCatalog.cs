#if UNITY_EDITOR
using System.Collections.Generic;
using TappyTale.GameEditor.Data;

namespace TappyTale.PocketGrid
{
    /// <summary>
    /// Built-in pedagogical help catalog: rich tooltips for every Block type
    /// plus clickable 30-second micro-guides accessible directly inside Unity.
    /// </summary>
    public static class BlockHelpCatalog
    {
        public sealed class BlockTip
        {
            public string GuideId;
            public string Title;
            public string RoleBadge;
            public string ShortSummary;
            public string HowToUse;
            public string ProTip;
        }

        public sealed class MicroGuide
        {
            public string Id;
            public string Title;
            public string Subtitle;
            public string[] Steps;
        }

        public static BlockTip ForKind(HotspotKind kind) => kind switch
        {
            HotspotKind.Player => new BlockTip
            {
                GuideId = "first-room",
                Title = "Hero Block (Player Spawn)",
                RoleBadge = "PLAYER SPAWN",
                ShortSummary = "Sets where your Hero starts when you press Play. Place exactly 1 Hero Block per room.",
                HowToUse = "1. Click this Block in the palette.\n2. Click any empty floor cell on the grid.\n3. Press Play 2D or Play 3D to control your Hero!",
                ProTip = "Move speed, max HP, and sword damage live in the '2. Blocks & Rules' window."
            },
            HotspotKind.Obstacle => new BlockTip
            {
                GuideId = "first-room",
                Title = "Wall / Prop Block",
                RoleBadge = "SOLID WALL",
                ShortSummary = "Solid dungeon walls, pillars, or torches that block both the Hero and Enemies.",
                HowToUse = "1. Select Paint (or click this tile).\n2. Click & drag across the grid to draw rooms, corridors, or alcoves.",
                ProTip = "In 2D mode it renders as a crisp retro stone tile; in 3D mode the exact same cell becomes a 3D carved block!"
            },
            HotspotKind.Enemy => new BlockTip
            {
                GuideId = "combat",
                Title = "Enemy Block (Slime / Foe)",
                RoleBadge = "HAZARD",
                ShortSummary = "Patrols the room, chases your Hero on sight, and drops coins when defeated.",
                HowToUse = "1. Paint 1–4 Enemies in open floor spaces.\n2. Attack with Space / Left Click / J in Play Mode.",
                ProTip = "Enemies flash white and bounce back on hit automatically in both 2D and 3D!"
            },
            HotspotKind.Boss => new BlockTip
            {
                GuideId = "combat",
                Title = "Boss Block",
                RoleBadge = "BOSS",
                ShortSummary = "Tougher enemy with extra health and bigger coin rewards. Defeating the final boss wins the run!",
                HowToUse = "Place in a spacious room with at least one Heart Block nearby for fair playtesting.",
                ProTip = "Tune boss HP and contact damage in '2. Blocks & Rules'."
            },
            HotspotKind.Pickable => new BlockTip
            {
                GuideId = "keys-chests",
                Title = "Loot & Key Block",
                RoleBadge = "COLLECTIBLE",
                ShortSummary = "Walk over it to collect Coins, Hearts, or a Golden Key that unlocks matching Chests & Doors.",
                HowToUse = "1. Drop a Key Block in one corner of the room.\n2. Drop a Chest Block in another corner linked to that Key.",
                ProTip = "Pickups bob gently and spawn juicy sparkles + chimes automatically."
            },
            HotspotKind.Interactable => new BlockTip
            {
                GuideId = "keys-chests",
                Title = "Chest / Door / Crate Block",
                RoleBadge = "INTERACTABLE",
                ShortSummary = "Press [E] nearby to open a Chest or Door (can require a Key!). In SokoBanana, these are pushable Banana Crates.",
                HowToUse = "1. Place the Chest on the grid.\n2. Pick a Required Key in the right panel if you want it locked.",
                ProTip = "Trying to open a locked chest without the key plays a rattle feedback and shows 'LOCKED'."
            },
            HotspotKind.Trigger => new BlockTip
            {
                GuideId = "miracle-2d-3d",
                Title = "Portal / Goal Block",
                RoleBadge = "GOAL / TRIGGER",
                ShortSummary = "Stepping on a Portal ends the room with a Victory celebration (or warps to the next room). In SokoBanana, this marks a Golden Target Pad.",
                HowToUse = "Place at the end of your dungeon room so players have a clear, rewarding goal.",
                ProTip = "You can also connect multiple rooms visually in '3. World Flow'."
            },
            _ => new BlockTip
            {
                GuideId = "first-room",
                Title = "Grid Block",
                RoleBadge = "BLOCK",
                ShortSummary = "A reusable building block you can paint onto any cell of your level grid.",
                HowToUse = "Click to pick it as your brush, then paint on the grid.",
                ProTip = "Right-click any cell on the grid for quick rotate, disable, or delete actions."
            }
        };

        public static BlockTip ForDefinition(HotspotDefinition def)
        {
            if (def == null) return ForKind(HotspotKind.Trigger);
            var tip = ForKind(def.Kind);
            if (!string.IsNullOrWhiteSpace(def.displayName))
                tip.Title = def.displayName;
            if (!string.IsNullOrWhiteSpace(def.description))
                tip.ShortSummary = def.description;
            return tip;
        }

        public static readonly IReadOnlyList<MicroGuide> Guides = new[]
        {
            new MicroGuide
            {
                Id = "first-room",
                Title = "1. Build Your First Room (30s)",
                Subtitle = "Blockout first — zero VFX or animation clutter!",
                Steps = new[]
                {
                    "Click a Wall Block on the left and drag around the edges of the grid to sketch a room.",
                    "Place exactly 1 Hero Block where you want the player to spawn.",
                    "Add 2–3 Enemy Blocks, a few Coins, and an Exit Portal Block.",
                    "Click the green PLAY button at the top right — your room is instantly playable!"
                }
            },
            new MicroGuide
            {
                Id = "keys-chests",
                Title = "2. Keys, Locked Chests & Doors",
                Subtitle = "Classic Zelda puzzle loop in 2 clicks",
                Steps = new[]
                {
                    "Place a Golden Key Block in a guarded alcove of your room.",
                    "Place a Treasure Chest (or Door) Block on the opposite side.",
                    "Select the Chest in '2. Blocks & Rules' and verify its Required Key points to the Golden Key.",
                    "Press Play: collect the key, walk up to the chest, and press [E] to unlock it!"
                }
            },
            new MicroGuide
            {
                Id = "miracle-2d-3d",
                Title = "3. The 2D ↔ 3D Miracle",
                Subtitle = "One grid layout, two completely different games",
                Steps = new[]
                {
                    "Both '2D Dungeon Crawler' and '3D Dungeon Crawler' read the EXACT SAME LevelDefinition grid.",
                    "Open '1. Map Blockout' and move a Slime, paint 3 Walls, or hide the Key in a new corner.",
                    "Click 'Play 2D' to test your edit as a crisp retro Zelda single-screen dungeon.",
                    "Now click 'Play 3D' — your exact room explodes into 3D with torches, shadows, and heavy screen shakes!"
                }
            },
            new MicroGuide
            {
                Id = "combat",
                Title = "4. Combat & Game Feel (Juice)",
                Subtitle = "Keep blockout clean; polish in the dedicated Juice window",
                Steps = new[]
                {
                    "While sketching levels in '1. Map Blockout', audio/VFX fields stay hidden so you focus on fun layouts.",
                    "Controls in Play Mode: WASD / Arrows to move, Space / Left Click / J to slash, Shift to dash, E to interact.",
                    "When your layout feels great, open '4. Juice & FX' to swap 2D/3D prefabs, sound effects, and particle bursts."
                }
            },
            new MicroGuide
            {
                Id = "sokobanana",
                Title = "5. Designing a SokoBanana Puzzle",
                Subtitle = "Funky grid-stepped banana Sokoban",
                Steps = new[]
                {
                    "Open the SokoBanana cartridge from the Cartridge Hub.",
                    "Wall Blocks = Jungle Walls, Chest/Interactable Blocks = Banana Crates, Portal/Trigger Blocks = Golden Target Pads.",
                    "Make sure the number of Banana Crates matches the number of Golden Target Pads!",
                    "In Play Mode: WASD / Arrows to push crates, [Z] or Backspace to Undo a move, [R] to restart."
                }
            }
        };

        public static MicroGuide FindGuide(string id)
        {
            for (int i = 0; i < Guides.Count; i++)
            {
                if (Guides[i].Id == id) return Guides[i];
            }
            return Guides[0];
        }
    }
}
#endif
