# 开发文档（CupheadEasyMod）

[English](DEVELOPMENT.md) | 简体中文 | [新手使用指南](../README.zh-CN.md)

本文档面向开发者，说明工程结构、本地编译、远程 Linux/Proton 部署、`cuphead-mod` CLI 调试，以及茶杯头（Unity 2017.4 / Mono）开发中的关键实现与避坑记录。

---

## 项目结构

```text
cuphead-easy-mod/
├── CupheadEasyMod.csproj        # 目标框架 net35，依赖 BepInEx.Core 5.4.21
├── NuGet.Config                 # nuget.org + BepInEx NuGet 源
├── Plugin.cs                    # BepInEx 入口、注册 Harmony 补丁、挂载常驻 HUD 对象
├── ModConfig.cs                 # ConfigEntry 绑定、Save() 与基于 mtime 的 ReloadIfChanged() 热重载
├── Patches/
│   ├── PlayerPatches.cs         # ExtraHealthMax（钳制 <= 9）与受击/复活无敌时间延长
│   ├── CombatPatches.cs         # 严格阵营隔离的 DamageDealer.DealDamage 增伤与倍率还原
│   └── KittyWeaponPatches.cs    # 拦截豌豆枪普攻/EX 及双大招 StartSuper/StartEx
├── Weapons/
│   ├── KittyAssets.cs           # 懒加载 PNG -> Sprite（按 Cuphead 像素级坐标系校准 pixelsPerUnit）
│   ├── KittyBehaviours.cs       # 普攻追踪/立即销毁、命中回血计数、特效与 8 只黄金猫猫 EX 舰队
│   └── KittyMegaBeam.cs         # 程序生成三层软边全屏激光炮 Super 及幂等清理
├── Ui/
│   └── ModOverlay.cs            # Boss 血条、手柄/键盘 IMGUI 菜单、慢动作保护与热重载轮询
├── assets/                      # 随 DLL 部署的 128x128 RGBA 透明 PNG 贴图
└── scripts/
    ├── deploy.sh                # 构建并同步 DLL / assets / 源码到远程 Linux 主机并创建 CLI 软链
    └── cuphead-mod              # 远程 bash 调试工具（查看日志与热改配置）
```

---

## 编译前置条件

1. **.NET SDK**（7 / 8 / 9+ 均可，工程通过 `Microsoft.NETFramework.ReferenceAssemblies.net35` 跨平台编译 `net35`）。
2. **可选反编译工具**（排查 `Assembly-CSharp.dll` 符号签名）：
   ```bash
   dotnet tool install -g ilspycmd --version 9.1.0.7988   # .NET 9 下配合 DOTNET_ROLL_FORWARD=Major 使用
   ```
3. **编译期游戏引用**（严禁提交到 Git）：从 `<Cuphead>/Cuphead_Data/Managed/` 复制以下 DLL 到 `libs/`：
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

所有游戏 DLL 均配置为 `<Private>false</Private>`，运行时由游戏本体目录提供。

---

## 构建与部署

### 本地构建
```bash
dotnet build -c Release
```
产物路径：`bin/Release/net35/CupheadEasyMod.dll`。

> 说明：`Patches/CombatPatches.cs` 中有 2 条 `Harmony003` 警告属于 `BepInEx.Analyzers` 对 `struct __state` 字段读取的已知误报，不影响运行。

### 本地打包双平台 Release（Windows & Linux/Proton）
```bash
bash scripts/package-release.sh v0.2.0
```
会在 `dist/` 生成：
- `CupheadEasyMod-v0.2.0-windows.zip`（含 `install-windows.bat` 一键安装脚本）
- `CupheadEasyMod-v0.2.0-linux-proton.zip`（含 `install-linux.sh` 自动寻址脚本与 `bin/cuphead-mod`）
- `SHA256SUMS.txt`

### GitHub Actions 自动 Release Workflow
[.github/workflows/release.yml](../.github/workflows/release.yml) 会在推送 `v*` tag 或手动触发 `workflow_dispatch` 时自动构建双平台包并发布 Release。

CI 使用 BepInEx 官方 NuGet 的 `UnityEngine.Modules 2017.4.9` 与 `stubs/` 下的最小编译期存根完成零版权依赖构建，**无需配置任何 GitHub Secret**：
```bash
dotnet build -c Release -p:UseGameStubs=true
USE_GAME_STUBS=true bash scripts/package-release.sh v0.2.0
```
本地默认仍引用 `libs/Assembly-CSharp.dll` 与 `libs/Rewired_Core.dll`，只有显式传 `-p:UseGameStubs=true` 才切换为存根模式。

### 远程 Linux / Proton 一键部署
按需调整 [scripts/deploy.sh](../scripts/deploy.sh) 中的 `REMOTE_HOST`、`REMOTE_PLUGIN_DIR` 和 `DOTNET_BIN` 后执行：
```bash
bash scripts/deploy.sh
```
脚本会完成 Release 编译、推送 `CupheadEasyMod.dll` 与 `assets/*.png` 到 `BepInEx/plugins/CupheadEasyMod/`、同步纯净源码到 `~/workspace/game/cuphead-easy-mod/`，并将 `cuphead-mod` 软链注册到 `~/.local/bin/cuphead-mod`。

### `cuphead-mod` CLI 命令（远程 Linux 直接执行，兼容 `bash` / `fish`）
```bash
cuphead-mod status          # 查看当前配置、进程状态与最近日志
cuphead-mod on | off        # 一键启用或关闭 Mod 总开关
cuphead-mod kitty on | off  # 开关喵喵猫猫头炮（替换豌豆枪）
cuphead-mod hp <0-6>        # 修改额外生命上限（重进关卡生效）
cuphead-mod dmg <0.5-5.0>   # 修改玩家伤害倍率（热重载）
cuphead-mod inv <1.0-5.0>   # 修改无敌时间倍率（热重载）
cuphead-mod speed <0.5-1.0> # 修改战斗时间倍率（热重载）
cuphead-mod bossbar on|off  # 开关顶部 Boss 血条（热重载）
cuphead-mod key <KeyCode>   # 修改键盘菜单热键
cuphead-mod log             # 实时跟踪 BepInEx/LogOutput.log
```

---

## 关键实现细节与避坑记录

1. **Cuphead 近像素级世界坐标系（`pixelsPerUnit`）**
   - 原版坐标接近屏幕像素（如 `WeaponPeashot.Y_POS = 20f`）。如果用 Unity 默认 `pixelsPerUnit = 100`，`128px` 贴图会被缩成 `1.28` 单位几乎不可见。`KittyAssets.cs` 中按 `1.9f–4.0f` 缩放。
2. **禁用 `Animator` 会导致原版子弹 `Die()` 无法销毁**
   - 为了防止动画每帧把自定义猫猫头 Sprite 覆盖回原版豌豆，必须禁用子节点 `Animator`。
   - 但 `AbstractProjectile.Die()` 依赖 `OnDeath` 动画末帧的 AnimationEvent 回调 `OnDieAnimationComplete()` 来调用 `Destroy(gameObject)`。因此 `KittyBasicBehaviour` 与 `KittyExDroneBehaviour` 都显式订阅了 `AbstractProjectile.OnDie` 并手动立即销毁，防止子弹卡死滞留。
3. **`DamageDealer` 阵营隔离与倍率还原**
   - `CombatPatches` 严格校验 `damageTypes.Enemies && !damageTypes.Player` 且接收器 `type == Enemy`，才在 `Prefix` 临时放大 `DamageMultiplier`，并在 `Postfix` 立即还原。这样可杜绝误伤玩家、避免多段判定子弹指数级累乘，且维持 `PlayerStatsManager.OnDealDamage` 的大招能量公式稳定。
4. **暂停安全的战斗慢动作**
   - 原版通过 `PauseManager.state` 和 `CupheadTime.GlobalSpeed`（`CupheadTime.IsPaused()`）管理暂停。`ModOverlay` 仅在非暂停的活跃关卡战斗中调节 `Time.timeScale`，离开战斗/暂停/卸载时立刻恢复 `1f`。
5. **自定义激光必须驱动 `DamageDealer.FixedUpdate()`**
   - 独立创建的 `DamageDealer`（如 `KittyMegaBeamBehaviour`）必须在 `FixedUpdate()` 中主动调用 `damageDealer.FixedUpdate()`，否则伤害间隔计时器不会前进，只会结算第一跳伤害。
