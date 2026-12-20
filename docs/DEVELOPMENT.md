# Developer Guide

English | [简体中文](DEVELOPMENT.zh-CN.md) | [User Guide](../README.md)

This document covers architecture, local compilation, remote Linux/Proton deployment, CLI tooling, and Cuphead/Unity 2017.4 implementation caveats.

---

## Project Structure

```text
cuphead-easy-mod/
├── CupheadEasyMod.csproj        # Targets net35 with BepInEx.Core 5.4.21
├── NuGet.Config                 # nuget.org + BepInEx NuGet feed
├── Plugin.cs                    # BepInEx entry point, Harmony patch registration & overlay host
├── ModConfig.cs                 # ConfigEntry bindings, Save() & mtime-based ReloadIfChanged()
├── Patches/
│   ├── PlayerPatches.cs         # ExtraHealthMax (+clamped <= 9) & Invulnerable duration multiplier
│   ├── CombatPatches.cs         # Faction-isolated DamageDealer.DealDamage multiplier with restore
│   └── KittyWeaponPatches.cs    # Peashooter basic/EX hooks + dual ultimate StartSuper/StartEx hooks
├── Weapons/
│   ├── KittyAssets.cs           # Lazy PNG -> Sprite loader (pixelsPerUnit tuned for Cuphead world)
│   ├── KittyBehaviours.cs       # Homing/cleanup basic proj, hit-to-heal tracker, VFX & 8-cat EX fleet
│   └── KittyMegaBeam.cs         # Procedural 3-layer full-screen laser Super with safe cleanup
├── Ui/
│   └── ModOverlay.cs            # Boss HP bar, gamepad/keyboard IMGUI menu, timeScale & reload polling
├── assets/                      # 128x128 transparent RGBA PNG sprites deployed next to DLL
└── scripts/
    ├── deploy.sh                # Build, rsync DLL/assets/src to remote Linux host & link CLI
    └── cuphead-mod              # Remote bash helper to inspect logs & live-edit cfg
```

---

## Prerequisites

1. **.NET SDK** (7 / 8 / 9+ works; project builds against `Microsoft.NETFramework.ReferenceAssemblies.net35`).
2. **Optional decompiler**: `ilspycmd` for inspecting `Assembly-CSharp.dll`.
   ```bash
   dotnet tool install -g ilspycmd --version 9.1.0.7988   # compatible with .NET 9 via DOTNET_ROLL_FORWARD=Major
   ```
3. **Compile-time game assemblies** (never committed to Git): copy the following DLLs from `<Cuphead>/Cuphead_Data/Managed/` into `libs/`:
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

All game DLLs are referenced with `<Private>false</Private>`.

---

## Build & Deploy

### Local Build
```bash
dotnet build -c Release
```
Output: `bin/Release/net35/CupheadEasyMod.dll`.

> Note: `BepInEx.Analyzers` emits 2 benign `Harmony003` warnings on struct `__state` reads in `Patches/CombatPatches.cs`.

### Packaging Release Archives (Windows & Linux/Proton)
```bash
bash scripts/package-release.sh v0.2.0
```
Outputs to `dist/`:
- `CupheadEasyMod-v0.2.0-windows.zip` (with `install-windows.bat`)
- `CupheadEasyMod-v0.2.0-linux-proton.zip` (with `install-linux.sh` and `bin/cuphead-mod`)
- `SHA256SUMS.txt`

### Automated GitHub Actions Release Workflow
[.github/workflows/release.yml](../.github/workflows/release.yml) builds both platform zips and publishes a GitHub Release on any pushed `v*` tag or manual `workflow_dispatch`.

CI builds with zero copyrighted game files using `UnityEngine.Modules 2017.4.9` (from BepInEx NuGet) and minimal compile-only stubs under `stubs/`:
```bash
dotnet build -c Release -p:UseGameStubs=true
USE_GAME_STUBS=true bash scripts/package-release.sh v0.2.0
```
No repository secrets are required. Local builds continue to reference `libs/Assembly-CSharp.dll` and `libs/Rewired_Core.dll` by default.

### Remote Linux / Proton Workflow
Edit the remote variables (`REMOTE_HOST`, `REMOTE_PLUGIN_DIR`, `DOTNET_BIN`) in [scripts/deploy.sh](../scripts/deploy.sh), then run:
```bash
bash scripts/deploy.sh
```
This builds Release, pushes `CupheadEasyMod.dll` and `assets/*.png` to `BepInEx/plugins/CupheadEasyMod/`, syncs clean source to `~/workspace/game/cuphead-easy-mod/`, and symlinks `~/.local/bin/cuphead-mod`.

### `cuphead-mod` CLI Reference
Runs on the Linux host (compatible with both `bash` and `fish`):
```bash
cuphead-mod status          # Show config, running process & recent mod logs
cuphead-mod on | off        # Master enable/disable
cuphead-mod kitty on | off  # Toggle Kitty Cannon replacement
cuphead-mod hp <0-6>        # Extra max HP (applies on next level entry)
cuphead-mod dmg <0.5-5.0>   # Player damage multiplier (hot-reloads)
cuphead-mod inv <1.0-5.0>   # Invulnerability multiplier (hot-reloads)
cuphead-mod speed <0.5-1.0> # Combat time scale (hot-reloads)
cuphead-mod bossbar on|off  # Toggle Boss HP bar (hot-reloads)
cuphead-mod key <KeyCode>   # Change keyboard menu hotkey
cuphead-mod log             # Tail BepInEx/LogOutput.log
```

---

## Key Technical Notes & Pitfalls

1. **Cuphead World Scale (`pixelsPerUnit`)**
   - Cuphead operates near screen-pixel coordinates (e.g., `WeaponPeashot.Y_POS = 20f`). Using Unity's default `pixelsPerUnit = 100` shrinks a `128px` sprite to `1.28` units (invisible). `KittyAssets.cs` uses `1.9f–4.0f` to match visual bullet scale.
2. **Disabling `Animator` breaks `AbstractProjectile.Die()` cleanup**
   - Replacing projectile sprites requires disabling child `Animator` components so animations don't overwrite the custom `Sprite` every frame.
   - However, vanilla `Die()` relies on an `OnDeath` animation event calling `OnDieAnimationComplete()` to invoke `Destroy(gameObject)`. Both `KittyBasicBehaviour` and `KittyExDroneBehaviour` therefore subscribe to `AbstractProjectile.OnDie` and destroy the object immediately.
3. **DamageDealer Faction Isolation & Non-Compounding Multipliers**
   - `CombatPatches` checks `damageTypes.Enemies && !damageTypes.Player` and verifies receiver `type == DamageReceiver.Type.Enemy` before scaling `DamageMultiplier`, then restores the original multiplier in `Postfix`. This avoids buffing enemy damage, prevents compounding on multi-hit beams, and keeps `PlayerStatsManager.OnDealDamage` Super meter math unchanged.
4. **Pause-Safe Slow Motion**
   - Cuphead tracks pauses via `PauseManager.state` and `CupheadTime.GlobalSpeed` (`CupheadTime.IsPaused()`). `ModOverlay` scales `Time.timeScale` only during active unpaused combat and resets it to `1f` whenever paused, outside combat, or destroyed.
5. **Driving `DamageDealer` on Custom Lasers**
   - Standalone `DamageDealer` instances (like `KittyMegaBeamBehaviour`) must call `damageDealer.FixedUpdate()` every physics step; otherwise hit-rate timers never advance past the first hit.
