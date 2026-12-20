# CupheadEasyMod

English | [简体中文](README.zh-CN.md)

A lightweight **BepInEx 5** mod for **Cuphead** (Unity 2017.4 / Mono) that combines configurable difficulty assists, a Boss HP bar, a gamepad-friendly in-game menu, hot-reloadable CLI control, and a custom **Kitty Cannon** weapon replacement for the default Peashooter.

> Zero save-file pollution: the Kitty Cannon replaces Peashooter behavior strictly at runtime via HarmonyX patches without adding custom enum IDs to Steam Cloud saves.

## Features

### 1. Difficulty Assists & Boss HUD
- **Extra Max HP**: Adds `+0` to `+6` max HP (clamped to Cuphead's native HUD limit of `9`).
- **Player Damage Multiplier**: Scales **only** player-to-enemy damage (`0.5x`–`5.0x`) with strict faction isolation (`damageTypes.Enemies && !damageTypes.Player`). Restores `DamageMultiplier` immediately after each hit to avoid compounding on multi-hit projectiles and preserve Super meter pacing.
- **Invulnerability Extension**: Multiplies hit and revive invulnerability frames (`1.0x`–`5.0x`, capped at `10s`).
- **Combat Slow-Motion**: Optional `Time.timeScale` scaling (`0.5x`–`1.0x`) strictly active during unpaused combat (`CupheadTime.IsPaused()` safe).
- **Boss HP Bar**: Displays remaining HP, percentage, and phase transition ticks directly from `Level.Current.timeline`.

### 2. Kitty Cannon (Replaces Peashooter)
- **Vintage 1930s Cartoon Sprites**: 4 transparent `128x128` RGBA sprites (`assets/*.png`) loaded at runtime:
  - `kitty_head.png` / `kitty_paw.png`: Alternating primary projectiles with gentle homing, subtle bounce scaling, immediate hit cleanup, and heart burst particles.
  - **Hit-to-Heal**: Every `20` hits (configurable) restores `+1 HP` (or grants `+5` Super meter when at full HP).
- **Dual Ultimate System (Gamepad `B`)**:
  - **1–4 cards (`EX`)**: Summons **8 golden royal Kitty drones** that orbit outward, launch in staggered waves with golden afterimages, home onto the nearest enemy, and burst into heart rings & shockwaves.
  - **5 cards full (`Super`)**: Fires the **Kitty Mega Beam** — a giant golden cat muzzle charging into a 3-layer full-screen pink/gold/white laser beam with invulnerability, heart streams, camera shake, and rapid multi-hit damage (works even if vanilla Super I is not yet unlocked).

### 3. Controls & Hot-Reload CLI
- **Toggle In-Game Menu** (all active simultaneously):
  - Gamepad: **`L3 + R3`**, or **`LB + RB + Select`** (Rewired fallback)
  - Keyboard: **`` ` ``** (BackQuote) or **`F8`**
- **Navigate Menu without a mouse**:
  - D-Pad / Left Stick `Up`/`Down`: Select option
  - `Left`/`Right`: Adjust values
  - `A`: Toggle switches
  - `B`: Close menu
- **Hot-Reload Config**: Editing `BepInEx/config/CupheadEasyMod.cfg` automatically reloads in-game within `0.5s` without restarting.
- **Linux CLI helper** ([scripts/cuphead-mod](scripts/cuphead-mod)):
  ```bash
  cuphead-mod status          # Show config, game process & recent logs
  cuphead-mod on | off        # Toggle mod master switch
  cuphead-mod kitty on | off  # Toggle Kitty Cannon replacement
  cuphead-mod hp 6            # Extra HP (0–6, applies on next level entry)
  cuphead-mod dmg 2.0         # Player damage multiplier (0.5–5.0)
  cuphead-mod inv 3.0         # Invulnerability multiplier (1.0–5.0)
  cuphead-mod speed 0.85      # Combat time scale (0.5–1.0)
  cuphead-mod bossbar on|off  # Toggle Boss HP bar
  cuphead-mod log             # Tail BepInEx LogOutput.log
  ```

## Installation

1. Install **BepInEx 5 (win_x64)** (`v5.4.23.x`) into your Cuphead directory (where `Cuphead.exe` lives).
   - *Linux / Steam Proton*: use the **`win_x64`** BepInEx build (not Linux build) and set Steam Launch Options to:
     ```bash
     WINEDLLOVERRIDES="winhttp=n,b" %command%
     ```
2. Place `CupheadEasyMod.dll` and the `assets/` folder into:
   ```text
   <Cuphead>/BepInEx/plugins/CupheadEasyMod/
   ├── CupheadEasyMod.dll
   └── assets/
       ├── kitty_head.png
       ├── kitty_paw.png
       ├── kitty_ex.png
       └── kitty_heart.png
   ```
3. Launch Cuphead and equip the default **Peashooter**.

## Building from Source

Game assemblies are **not** included in this repository. Copy the following DLLs from `<Cuphead>/Cuphead_Data/Managed/` into `libs/`:
- `Assembly-CSharp.dll`
- `Rewired_Core.dll`
- `UnityEngine.dll`
- `UnityEngine.AnimationModule.dll`
- `UnityEngine.CoreModule.dll`
- `UnityEngine.IMGUIModule.dll`
- `UnityEngine.ImageConversionModule.dll`
- `UnityEngine.InputModule.dll`
- `UnityEngine.Physics2DModule.dll`
- `UnityEngine.TextRenderingModule.dll`

Then build targeting `net35`:
```bash
dotnet build -c Release
```

## License

MIT
