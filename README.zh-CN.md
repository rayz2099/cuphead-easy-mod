# CupheadEasyMod（茶杯头降难度 + 喵喵猫猫头炮 Mod）

[English](README.md) | 简体中文 | [开发文档](docs/DEVELOPMENT.zh-CN.md)

开箱即用的 **Cuphead（茶杯头）** **BepInEx 5** Mod，提供可实时调节的降难度辅助、顶部 Boss 血条、纯手柄可操作菜单、配置文件热重载，以及替换默认豌豆枪的复古卡通武器——**喵喵猫猫头炮（Kitty Cannon）**。

> **存档安全**：所有改动仅在游戏运行时生效，不修改 Steam 云存档、不新增自定义存档枚举。随时关闭或删除即可无痕还原。

---

## 你能获得什么

- **降难度辅助**（全部支持局内实时开关和调参）：
  - **额外血量上限**：`+0` ~ `+6`（遵循原版 HUD 限制，最高 `9` 血）。
  - **玩家伤害倍率**：`0.5x` ~ `5.0x`（**只强化你打 Boss**，不会提高 Boss 对你的伤害）。
  - **受击无敌延长**：`1.0x` ~ `5.0x`（最高 `10` 秒）。
  - **战斗慢动作**：`0.5x` ~ `1.0x`（暂停菜单时自动恢复正常）。
- **顶部 Boss 血条**：显示 Boss 剩余血量、百分比与转阶段刻度线。
- **喵喵猫猫头炮**（仅替换默认**豌豆枪**，副武器槽位保持原版）：
  - 普攻交替发射复古手绘风**猫猫头**与**粉色猫爪**，带轻度追踪和爱心命中特效。
  - **累计命中 20 次自动回 1 血**（满血时改为奖励大招能量）。
  - **1~4 张牌按 `B`（EX）**：召唤 **8 只皇冠黄金猫猫浮游炮**绕身公转后错峰轰炸 Boss，拖出金色残影。
  - **5 张牌攒满按 `B`（Super）**：释放 **终极巨型猫猫彩虹激光炮**——超大黄金猫猫炮口发射贯穿全屏的三层光束，释放期间无敌（即使没解锁原版 Super I 也能触发）。

---

## 3 步快速上手（新手向）

### 第 1 步：安装 BepInEx 5（`win_x64`）

1. 在 Steam 右键 **Cuphead** -> **管理** -> **浏览本地文件**，打开游戏根目录（能看到 `Cuphead.exe` 的目录）。
2. 前往 [BepInEx Releases](https://github.com/BepInEx/BepInEx/releases) 下载最新版 **`BepInEx_win_x64_5.4.x.zip`**。
   > **Linux / Steam Deck 注意**：茶杯头在 Linux 下通过 Proton 运行，**必须下载 `win_x64` 版本**，不要下载 Linux 版。
3. 把压缩包内容**直接解压到游戏根目录**，确保 `winhttp.dll`、`doorstop_config.ini` 与 `Cuphead.exe` 在同一层。
4. **仅 Linux / Steam Deck 需要额外做这一步**：右键 Steam 里的 **Cuphead** -> **属性** -> **启动选项**，粘贴：
   ```bash
   WINEDLLOVERRIDES="winhttp=n,b" %command%
   ```

### 第 2 步：下载并安装 Mod 压缩包

1. 前往 [**Releases 页面**](https://github.com/rayz2099/cuphead-easy-mod/releases/latest) 下载对应系统的预编译包：
   - **Windows**：`CupheadEasyMod-*-windows.zip`
   - **Linux / Steam Deck (Proton)**：`CupheadEasyMod-*-linux-proton.zip`
2. 解压后任选一种方式安装：
   - **一键脚本（推荐）**：
     - Windows：双击运行 `install-windows.bat`
     - Linux / Steam Deck：执行 `bash install-linux.sh`（会自动定位 Steam 库并顺带安装 `cuphead-mod` CLI）
   - **手动复制**：将压缩包里的 `BepInEx/plugins/CupheadEasyMod` 文件夹复制到游戏根目录，最终结构如下：

```text
<Cuphead 游戏根目录>/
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

> 想自己从源码编译？请看独立的 [开发文档](docs/DEVELOPMENT.zh-CN.md)。

### 第 3 步：启动游戏验证

1. 从 Steam 正常启动 **Cuphead**。
2. 装备默认**豌豆枪（Peashooter）**进入任意关卡。
3. 看到**猫猫头/猫爪子弹**以及屏幕顶部的 **Boss 血条**，就说明安装成功了。

*（可选确认：打开 `<游戏根目录>/BepInEx/LogOutput.log`，应能看到 `CupheadEasyMod ... loaded` 日志。）*

---

## 操作速查

### 战斗操作（装备豌豆枪时）
| 操作 | Xbox 手柄 | 效果 |
| :--- | :--- | :--- |
| 普通攻击 | `X` | 交替发射猫猫头与粉色猫爪；累计命中 20 次回 1 血 |
| EX（1~4 张牌） | `B` | 召唤 8 只皇冠黄金猫猫浮游炮绕身追踪轰炸 |
| 终极技（5 张牌满） | `B` | 释放全屏巨型猫猫彩虹激光炮（期间无敌） |

### 局内 Mod 菜单
- **开关菜单（任意一种都可以）**：
  - 手柄：同时按下 **`L3 + R3`**（兜底：按住 **`LB + RB`** 再按 **`Select / View`**）
  - 键盘：反引号 **`` ` ``** 或 **`F8`**
- **手柄操作（无需鼠标）**：
  - `十字键 / 左摇杆 上下`：选择选项
  - `左右`：增减数值
  - `A`：切换开关
  - `B`：关闭菜单

每次调整都会自动保存到 `BepInEx/config/CupheadEasyMod.cfg`。

### 直接改配置文件（免重启热重载）
用任意文本编辑器修改 `<游戏根目录>/BepInEx/config/CupheadEasyMod.cfg`，游戏运行中约 **0.5 秒自动生效**（只有 `ExtraHealth` 额外血量需要重进关卡生效）。

---

## 常见问题（FAQ）

- **进游戏后完全没生效怎么办？**
  - 检查 `winhttp.dll` 是否和 `Cuphead.exe` 在同一目录（不要多套一层文件夹）。
  - Linux / Steam Deck 用户确认安装的是 **`win_x64`** 版 BepInEx，且已添加启动选项 `WINEDLLOVERRIDES="winhttp=n,b" %command%`。
- **想临时切回原版豌豆枪怎么办？**
  - 打开局内菜单关掉「喵喵猫猫头炮」，或在 `BepInEx/config/CupheadEasyMod.cfg` 中把 `KittyWeaponEnabled` 改为 `false`。
- **如何彻底卸载？**
  - 直接删除 `<游戏根目录>/BepInEx/plugins/CupheadEasyMod/` 目录即可，存档不会受到任何影响。

---

## 开发文档

源码构建、项目架构、远程 Linux 一键部署、`cuphead-mod` CLI 调试及技术踩坑记录，请查看独立文档：

- [开发文档（简体中文）](docs/DEVELOPMENT.zh-CN.md)
- [Developer Guide (English)](docs/DEVELOPMENT.md)

## 开源协议

MIT
