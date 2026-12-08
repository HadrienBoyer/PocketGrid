# PocketGrid

**PocketGrid** is a **PICO-8-inspired, 100% UI Toolkit** 2D & 3D grid game maker for **Unity 6 URP** — designed for beginner Unity developers, students, hobbyists, and game jammers.

Paint **one** Block grid in a clean, distraction-free editor and play it **both** as a juicy retro 2D top-down dungeon AND as a dynamic 3D Dungeon Remix!

## Highlights

- **PICO-8 Dedicated Windows (Zero Clutter)**:
  - **Cartridge Hub** (`Tools > PocketGrid > Cartridge Hub`) — 1-click Play & Edit for starter games.
  - **1. Map Blockout** — Big 64×64 Block pictograms, rich hover tooltips, clickable 30-second guides, **Level Coach** hints, and **zero** audio/VFX/animation pollution while designing layouts.
  - **2. Blocks & Rules** — Simple gameplay sliders (HP, speed, damage, keys, solid walls) with an optional *Advanced* foldout.
  - **3. World Flow** — Visual node graph for linking rooms and events.
  - **4. Juice & FX** — Separate polish window for swapping 2D & 3D prefabs, sound effects, and particle bursts.
- **3 Playable Starter Cartridges (1-Click Autonomous Generation)**:
  1. **2D Dungeon Crawler** — Classic single-screen top-down Zelda-style dungeon room with pixel-art sprites, sweeping sword slash arc, micro hit-stop, hit-flash, golden key, locked chest, particles, and chiptune SFX.
  2. **3D Dungeon Crawler (3D Remix!)** — Reads the **EXACT SAME grid data (`DungeonRoom_01.asset`)** as Demo 1, remixed in 3D with carved stone walls, flickering torches, 3D knight & slimes, heavy multi-axis camera shakes, FOV impact punch, and 3D VFX bursts!
  3. **SokoBanana** — Funky grid-stepped banana Sokoban puzzle with monkey hero, pushable banana crates, golden targets, squash-and-stretch bounces, and `Z` Undo.

## Installation (Unity 6 URP)

1. Open a Unity **6000.6+** URP project.
2. Open **Window > Package Management > Package Manager**.
3. Click **+ > Install package from git URL...** and enter:
   ```text
   https://github.com/HadrienBoyer/PocketGrid.git
   ```
4. Ensure **Active Input Handling** is set to **Input System Package (New)** or **Both** in **Project Settings > Player**.
5. Open **`Tools > PocketGrid > Cartridge Hub`** and click **`▶ Play 2D`**, **`▶ Play 3D`**, or **`▶ Play SokoBanana`**!

## Controls

| Action | 2D / 3D Dungeon | SokoBanana |
| --- | --- | --- |
| Move | `WASD` / Arrows / Left Stick | `WASD` / Arrows / D-Pad |
| Sword Slash | `Space` / Left Click / `J` / `Z` | — |
| Dash | `Shift` / Right Click / `K` | — |
| Interact (Chest/Door) | `E` | — |
| Undo Move | — | `Z` / `Backspace` |
| Restart Room | `R` | `R` |

## License

MIT License — see [LICENSE.md](LICENSE.md).
