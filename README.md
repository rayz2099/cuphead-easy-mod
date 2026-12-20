# CupheadEasyMod

English | [简体中文](README.zh-CN.md) | [Developer Guide](docs/DEVELOPMENT.md)

A plug-and-play **BepInEx 5** mod for **Cuphead** featuring configurable difficulty assists, a Boss HP bar, a gamepad-friendly menu, hot-reloadable config, and the cute vintage **Kitty Cannon** weapon replacement for the default Peashooter.

> **Safe for your saves:** Everything works at runtime without modifying Steam Cloud save data or adding custom item IDs. You can disable or remove it anytime with zero leftover issues.

---

## What You Get

- **Difficulty Assists** (all adjustable live in-game):
  - Extra Max HP (`+0` to `+6`, up to Cuphead's HUD max of `9`).
  - Player Damage Multiplier (`0.5x`–`5.0x`, only buffs **your** attacks, never enemies).
  - Longer Invulnerability after taking damage (`1.0x`–`5.0x`, up to `10s`).
  - Optional Combat Slow-Motion (`0.5x`–`1.0x`, pauses cleanly with the game menu).
- **Boss HP Bar**: Clean bar at the top of the screen showing remaining HP, percentage, and phase markers.
- **Kitty Cannon** (replaces default **Peashooter** only — your secondary slot stays vanilla):
  - Fires alternating vintage cartoon **cat heads** and **pink cat paws** with gentle homing and heart hit effects.
  - Every `20` hits restores **`+1 HP`** (or bonus Super meter when at full health).
  - **1–4 cards (`B` / EX)**: Summons **8 golden royal Kitty drones** that orbit and dive-bomb the boss with golden afterimages.
  - **5 cards full (`B` / Super)**: Fires the **Kitty Mega Beam** — a giant golden cat muzzle shooting a full-screen 3-layer laser while you stay invincible (works even if Super I isn't unlocked yet).

---

## Quick Start (3 Steps)

### Step 1: Install BepInEx 5 (`win_x64`)

1. Open Steam -> right-click **Cuphead** -> **Manage** -> **Browse local files**.
   This opens your Cuphead game folder (the one containing `Cuphead.exe`).
2. Download the latest **`BepInEx_win_x64_5.4.x.zip`** from [BepInEx Releases](https://github.com/BepInEx/BepInEx/releases).
   > **Important for Linux / Steam Deck users:** Cuphead runs through Proton, so you **must** download the **`win_x64`** zip — not the Linux build.
3. Extract the zip contents directly into your Cuphead folder so `winhttp.dll` and `doorstop_config.ini` sit right next to `Cuphead.exe`.
4. **Linux / Steam Deck only:** Right-click **Cuphead** in Steam -> **Properties** -> **Launch Options**, and paste:
   ```bash
   WINEDLLOVERRIDES="winhttp=n,b" %command%
   ```

### Step 2: Download & Install This Mod

1. Download your platform zip from [**Releases**](https://github.com/rayz2099/cuphead-easy-mod/releases/latest):
   - **Windows**: `CupheadEasyMod-*-windows.zip`
   - **Linux / Steam Deck (Proton)**: `CupheadEasyMod-*-linux-proton.zip`
2. Unzip it and install (pick either way):
   - **One-click**:
     - Windows: double-click `install-windows.bat`
     - Linux / Steam Deck: run `bash install-linux.sh` (also installs the `cuphead-mod` CLI)
   - **Manual**: copy the `BepInEx/plugins/CupheadEasyMod` folder into your Cuphead folder:

```text
<Cuphead Folder>/
├── Cuphead.exe
├── winhttp.dll
├── doorstop_config.ini
└── BepInEx/
    └── plugins/
        └── CupheadEasyMod/
            ├── CupheadEasyMod.dll
            └── assets/
                ├── kitty_head.png
                ├── kitty_paw.png
                ├── kitty_ex.png
                └── kitty_heart.png
```

> Need to build from source instead? See the [Developer Guide](docs/DEVELOPMENT.md).

### Step 3: Launch & Play

1. Start **Cuphead** from Steam.
2. Equip the default **Peashooter** and enter any boss fight.
3. You should immediately see **cat head/paw shots** and a **Boss HP bar** at the top of the screen.

*(Optional check: `<Cuphead Folder>/BepInEx/LogOutput.log` will contain `CupheadEasyMod ... loaded`.)*

---

## Controls Cheatsheet

### Combat (with Peashooter equipped)
| Action | Xbox Gamepad | What Happens |
| :--- | :--- | :--- |
| Primary Fire | `X` | Alternating cat heads & pink paws; 20 hits = `+1 HP` |
| EX (1–4 cards) | `B` | 8 golden Kitty drones orbit & home in |
| Super (5 cards full) | `B` | Full-screen Kitty Mega Beam (invincible while firing) |

### In-Game Mod Menu
- **Open / Close menu:**
  - Gamepad: Press **`L3 + R3`** together (fallback: hold **`LB + RB`** and press **`Select / View`**)
  - Keyboard: **`~ / \``** (BackQuote) or **`F8`**
- **Navigate with gamepad (no mouse needed):**
  - `D-Pad / Left Stick Up & Down`: Select item
  - `Left & Right`: Adjust values
  - `A`: Toggle switches
  - `B`: Close menu

Changes are saved automatically to `BepInEx/config/CupheadEasyMod.cfg`.

### Edit Config Manually (Hot-Reload)
You can also edit `<Cuphead Folder>/BepInEx/config/CupheadEasyMod.cfg` directly with any text editor — changes reload automatically within **0.5 seconds** while the game is running (no restart needed). Only `ExtraHealth` requires re-entering the level to apply.

---

## FAQ

- **Nothing happens when I launch the game.**
  - Make sure `winhttp.dll` sits in the exact same folder as `Cuphead.exe`.
  - On Linux / Steam Deck, double-check you installed the **`win_x64`** BepInEx build and added `WINEDLLOVERRIDES="winhttp=n,b" %command%` to Steam Launch Options.
- **How do I temporarily switch back to the normal Peashooter?**
  - Open the in-game menu and toggle off `KittyWeaponEnabled`, or set `KittyWeaponEnabled = false` in `BepInEx/config/CupheadEasyMod.cfg`.
- **How do I uninstall cleanly?**
  - Simply delete `<Cuphead Folder>/BepInEx/plugins/CupheadEasyMod/`. Your saves stay untouched.

---

## Developer Documentation

Building from source, code architecture, remote Linux deployment, `cuphead-mod` CLI helper, and Unity/Cuphead technical notes are maintained separately in:

- [Developer Guide (English)](docs/DEVELOPMENT.md)
- [开发文档 (简体中文)](docs/DEVELOPMENT.zh-CN.md)

## License

MIT
