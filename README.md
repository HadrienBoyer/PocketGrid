# PocketGrid — Lite Edition

**PocketGrid** is a **PICO-8-inspired, 100% UI Toolkit** standalone 2D & 3D grid game maker for **Unity 6 URP** — designed for beginner Unity developers, students, hobbyists, and game jammers.

Paint **one** Block grid in a single unified Studio window and play it **both** as a juicy retro 2D top-down dungeon AND as a dynamic 3D Dungeon Remix!

## Highlights

- **Unified PICO-8 Studio Window (`Tools > PocketGrid > PocketGrid Studio (Hub)`)**:
  - **First-Time Big-Arrow Beginner Walkthrough** — Automatically greets new users with spotlight cutouts, big curved arrows, and plain-English tooltips for every module, finishing with a showcase of your first two games (2D & 3D Dungeon) and why sharing 1 grid is so cool! Replay anytime via **`Tour`** or **`Tools > PocketGrid > Restart Beginner Tutorial`**.
  - **Beginner Safety Lock (`⚙ Settings`)** — **`DO NOT let me look for Advanced Inspector`** is **ON by default** so beginners cannot accidentally break their game by changing raw Unity parameters, alongside plain-English hints, rich hover tooltips, Play Mode edit reminders, and destructive-action confirmations.
  - **Hub** — 1-click Play & Edit for starter games, your custom Cartridges, a Quick Controls Cheat Sheet, and **`+ New Blank Cartridge`** (instantly creates a playable 12×8 room for 2D & 3D).
  - **1. Map** — Big 64×64 Block pictograms, rich hover tooltips, `+ Room` creator, live `Cols × Rows` resizer, `1 / 2 / 3` tool shortcuts, **Level Coach** hints, and zero audio/VFX clutter while sketching layouts.
  - **2. Blocks** — Simple gameplay rules (HP, speed, damage, keys, solid walls), `+ New Block` quick creators, plain-English hints, and the **Beginner Safety Lock** protecting you from raw Unity fields.
  - **3. Juice** — 2D & 3D prefab swaps, 1-click **Juice Presets** (*Retro Crisp*, *Heavy 3D*, *Funky Bounce*), and in-editor **`▶ Test SFX`** preview.
  - **Plain-English Glossary & Built-in Contacts** — Never get lost in Unity jargon (`? Guide → Plain-English Glossary`), and reach Discord, Email, or GitHub from anywhere in the Studio.
- **Contextual Play Bar**: Automatically adapts (`▶ Play 2D` / `▶ Play 3D` for Dungeon & custom cartridges, `▶ Play Puzzle` for SokoBanana, `■ Stop` during Play Mode).
- **3 Playable Starter Cartridges (1-Click Autonomous Generation)**:
  1. **2D Dungeon Crawler** — Single-screen Zelda-style 2D dungeon room with pixel-art sprites, sweeping sword slash arc, hit-stop, hit-flash, golden key, locked chest, particles, and chiptune SFX.
  2. **3D Dungeon Crawler (3D Remix!)** — Reads the **EXACT SAME grid data (`DungeonRoom_01.asset`)** as Demo 1, remixed in 3D with carved stone walls, flickering torches, 3D knight & slimes, heavy multi-axis camera shakes, and 3D VFX bursts.
  3. **SokoBanana** — Funky grid-stepped banana Sokoban puzzle with monkey hero, pushable banana crates, golden targets, squash-and-stretch bounces, and `Z` Undo.
- **Lightweight Runtime HUD (`PocketGridHud`)**: Clean UI Toolkit top bar, victory/defeat modal, and `Esc` mini-pause menu with SFX volume slider.

## Installation (Unity 6 URP)

1. Open a Unity **6000.6+** URP project.
2. Open **Window > Package Management > Package Manager**.
3. Click **+ > Install package from git URL...** and enter:
   ```text
   https://github.com/HadrienBoyer/PocketGrid.git
   ```
4. Ensure **Active Input Handling** is set to **Input System Package (New)** or **Both** in **Project Settings > Player**.
5. Open **`Tools > PocketGrid > PocketGrid Studio (Hub)`** and follow the Big-Arrow Beginner Tour, or click **`▶ Play 2D`**, **`▶ Play 3D`**, or **`▶ Play SokoBanana`**!

## Controls

| Action | 2D / 3D Dungeon | SokoBanana |
| --- | --- | --- |
| Move | `WASD` / Arrows / Left Stick | `WASD` / Arrows / D-Pad |
| Sword Slash | `Space` / Left Click / `J` / `Z` | — |
| Dash | `Shift` / Right Click / `K` | — |
| Interact (Chest/Door) | `E` | — |
| Undo Move | — | `Z` / `Backspace` |
| Restart Room | `R` | `R` |
| Pause / SFX Volume | `Esc` / Start | `Esc` / Start |

## Need Help? Contacts & Free Forever Promise ❤️

- **PocketGrid Lite will remain FREE FOREVER ❤️**
- **Free personal help** is included with a PocketGrid license — and beginners are always welcome to ask questions!
- Access **Discord**, **Email**, **Copy Email**, and **GitHub** directly inside Unity via **`Tools > PocketGrid > Help & Contacts (Discord / Email)`** or the **`Help / Discord`** button in the Studio top bar.
- *(Maintainers: update your live Discord invite & Email in `Editor/PocketGrid/PocketGridSupport.cs`.)*

## License

MIT License — see [LICENSE.md](LICENSE.md).
