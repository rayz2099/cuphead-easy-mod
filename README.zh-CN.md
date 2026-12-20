# CupheadEasyMod（茶杯头降难度 + 喵喵猫猫头炮 Mod）

[English](README.md) | 简体中文

面向 **Cuphead（茶杯头）**（Unity 2017.4 / Mono）的轻量级 **BepInEx 5** Mod，集成可配置降难度辅助、Boss 血条、手柄友好局内菜单、配置热重载 CLI，以及替换默认豌豆枪的原创复古卡通武器——**喵喵猫猫头炮（Kitty Cannon）**。

> **零存档污染**：猫猫炮完全在运行时通过 HarmonyX 补丁替换豌豆枪行为，不新增任何自定义枚举 ID，不会污染 Steam 云存档，卸载零残留。

## 功能亮点

### 1. 降难度辅助与 Boss 血条
- **额外生命上限**：支持 `+0` 至 `+6` 点额外血量上限（遵循原版 HUD 贴图上限，最高钳制为 `9` 血）。
- **玩家伤害倍率**：仅放大玩家对敌人的伤害（`0.5x`–`5.0x`），基于 `damageTypes.Enemies && !damageTypes.Player` 严格阵营隔离，不会误增 Boss 伤害；单次结算后立即还原 `DamageMultiplier`，避免持续伤害累乘并保持大招能量获取节奏。
- **无敌时间延长**：按倍率延长受击与复活无敌帧（`1.0x`–`5.0x`，最高钳制到 `10` 秒）。
- **战斗慢动作**：可选 `Time.timeScale` 时间倍率（`0.5x`–`1.0x`），仅在活跃战斗且未暂停时生效（兼容 `CupheadTime.IsPaused()`）。
- **Boss 顶部血条**：直接读取 `Level.Current.timeline`，实时显示剩余血量、百分比与转阶段刻度线。

### 2. 喵喵猫猫头炮（替换默认豌豆枪 Peashooter）
- **1930 年代复古卡通贴图**：运行时懒加载 4 张 `128x128` 透明背景 RGBA PNG（`assets/*.png`）：
  - `kitty_head.png` / `kitty_paw.png`：普攻交替发射圆润奶油白猫猫头与粉色猫爪，带轻度追踪、弹性呼吸感、命中即销毁与爱心爆裂特效。
  - **命中回血**：累计命中 `20` 次（可配置）自动回复 `1` 点生命值；满血时改为奖励 `+5` 点大招能量。
- **双大招共存（手柄默认 `B`）**：
  - **1–4 张牌按 `B`（EX）**：召唤 **8 只皇冠黄金猫猫浮游炮**，弹性放大登场、扩张加速公转后错峰冲刺追踪敌人，拖出金色残影并在命中时炸开爱心环与双层扩散光环。
  - **5 张牌满按 `B`（Super）**：释放 **终极巨型猫猫彩虹激光炮**——前方浮现超大号黄金猫猫炮口，轰出贯穿全屏的三层渐变光束（粉晕/暖金/炽白核心），释放期间角色无敌，带连续震屏、爱心星尘喷涌与高频多段伤害（兼容尚未解锁原版 Super I 的存档）。

### 3. 手柄控制与热重载 CLI
- **局内面板开关（四选一，零冲突）**：
  - 手柄：**`L3 + R3`**，或 **`LB + RB + Select`**（Rewired 通用兜底）
  - 键盘：**`` ` ``**（反引号）或 **`F8`**
- **纯手柄导航（无需鼠标）**：
  - 十字键 / 左摇杆 `上下`：选择配置项
  - `左右`：实时增减数值
  - `A`：切换布尔开关
  - `B`：关闭面板
- **配置热重载**：修改 `BepInEx/config/CupheadEasyMod.cfg` 后，游戏内约 `0.5` 秒自动热重载，无需重启。
- **Linux CLI 助手**（[scripts/cuphead-mod](scripts/cuphead-mod)）：
  ```bash
  cuphead-mod status          # 查看当前配置、进程状态与最近日志
  cuphead-mod on | off        # 一键启用或关闭 Mod 总开关
  cuphead-mod kitty on | off  # 开关喵喵猫猫头炮（替换豌豆枪）
  cuphead-mod hp 6            # 修改额外生命上限 (0–6，重进关卡生效)
  cuphead-mod dmg 2.0         # 修改玩家伤害倍率 (0.5–5.0)
  cuphead-mod inv 3.0         # 修改无敌时间倍率 (1.0–5.0)
  cuphead-mod speed 0.85      # 修改战斗时间倍率 (0.5–1.0)
  cuphead-mod bossbar on|off  # 开关顶部 Boss 血条
  cuphead-mod log             # 实时跟踪 BepInEx LogOutput.log
  ```

## 安装与挂载

1. 将 **BepInEx 5 (win_x64)**（`v5.4.23.x`）解压到 Cuphead 游戏根目录（`Cuphead.exe` 同级）。
   - **Linux / Steam Proton 用户**：必须安装 **`win_x64`** 版本（不要装 Linux 版），并在 Steam 右键 Cuphead -> 属性 -> 启动选项中添加：
     ```bash
     WINEDLLOVERRIDES="winhttp=n,b" %command%
     ```
2. 将 `CupheadEasyMod.dll` 与 `assets/` 目录放到：
   ```text
   <Cuphead>/BepInEx/plugins/CupheadEasyMod/
   ├── CupheadEasyMod.dll
   └── assets/
       ├── kitty_head.png
       ├── kitty_paw.png
       ├── kitty_ex.png
       └── kitty_heart.png
   ```
3. 启动游戏并装备默认**豌豆枪（Peashooter）**即可体验。

## 从源码构建

本仓库**不包含**任何游戏本体程序集。请先从 `<Cuphead>/Cuphead_Data/Managed/` 复制以下 DLL 到 `libs/`：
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

随后执行构建（目标框架 `net35`）：
```bash
dotnet build -c Release
```

## 开源协议

MIT
