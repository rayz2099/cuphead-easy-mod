using System;
using System.IO;
using BepInEx.Configuration;
using UnityEngine;

namespace CupheadEasyMod;

/// <summary>
/// 集中管理降难度、辅助 HUD 与特殊武器的运行时配置，支持外部改文件热重载与局内持久化。
/// </summary>
internal static class ModConfig
{
    private static ConfigFile configFile;
    private static DateTime lastWriteUtc = DateTime.MinValue;

    public static ConfigEntry<bool> Enabled { get; private set; }
    public static ConfigEntry<int> ExtraHealth { get; private set; }
    public static ConfigEntry<float> PlayerDamageMultiplier { get; private set; }
    public static ConfigEntry<float> InvincibleMultiplier { get; private set; }
    public static ConfigEntry<float> CombatTimeScale { get; private set; }
    public static ConfigEntry<bool> ShowBossHpBar { get; private set; }
    public static ConfigEntry<KeyCode> ToggleMenuKey { get; private set; }
    public static ConfigEntry<bool> KittyWeaponEnabled { get; private set; }
    public static ConfigEntry<int> KittyHealHitThreshold { get; private set; }
    public static ConfigEntry<float> KittyTurnSpeed { get; private set; }

    /// <summary>
    /// 在插件启动阶段绑定所有配置项，确保首次运行自动生成默认配置文件并记录初始时间戳。
    /// </summary>
    public static void Init(ConfigFile cfg)
    {
        configFile = cfg;

        Enabled = cfg.Bind(
            "General",
            "Enabled",
            true,
            "总开关：关闭后所有数值与时间干预立即失效");

        ToggleMenuKey = cfg.Bind(
            "General",
            "ToggleMenuKey",
            KeyCode.F8,
            "局内开关配置面板的热键（同时始终支持反引号键 ` 与手柄 L3+R3 或 LB+RB+Select）");

        ExtraHealth = cfg.Bind(
            "Difficulty",
            "ExtraHealth",
            3,
            new ConfigDescription("额外增加的玩家生命上限（受原版 HUD 限制，总血量最高为 9）", new AcceptableValueRange<int>(0, 6)));

        PlayerDamageMultiplier = cfg.Bind(
            "Difficulty",
            "PlayerDamageMultiplier",
            1.5f,
            new ConfigDescription("仅针对玩家对敌人伤害的倍率", new AcceptableValueRange<float>(0.5f, 5.0f)));

        InvincibleMultiplier = cfg.Bind(
            "Difficulty",
            "InvincibleMultiplier",
            2.0f,
            new ConfigDescription("受击与复活无敌时间倍率（最高钳制到 10 秒）", new AcceptableValueRange<float>(1.0f, 5.0f)));

        CombatTimeScale = cfg.Bind(
            "Difficulty",
            "CombatTimeScale",
            0.9f,
            new ConfigDescription("战斗中的全局时间倍率，仅在未暂停且处于关卡内时生效", new AcceptableValueRange<float>(0.5f, 1.0f)));

        ShowBossHpBar = cfg.Bind(
            "UI",
            "ShowBossHpBar",
            true,
            "在关卡战斗顶部显示 Boss 剩余血量与阶段刻度");

        KittyWeaponEnabled = cfg.Bind(
            "Weapon",
            "KittyWeaponEnabled",
            true,
            "开启后将豌豆枪 (Peashooter) 替换为喵喵猫猫头炮（零侵入，不影响云存档）");

        KittyHealHitThreshold = cfg.Bind(
            "Weapon",
            "KittyHealHitThreshold",
            20,
            new ConfigDescription("猫猫炮普攻累计命中敌人多少次后回复 1 点生命（满血时改为奖励半格大招能量）", new AcceptableValueRange<int>(5, 50)));

        KittyTurnSpeed = cfg.Bind(
            "Weapon",
            "KittyTurnSpeed",
            95f,
            new ConfigDescription("猫猫炮普攻轻度追踪转向速度（度/秒，0 为纯直线）", new AcceptableValueRange<float>(0f, 240f)));

        RefreshLastWriteUtc();
    }

    /// <summary>
    /// 局内修改配置后主动落盘并同步时间戳，避免下一轮轮询把自己刚写的文件当成外部修改重载。
    /// </summary>
    public static void Save()
    {
        if (configFile == null)
        {
            return;
        }

        configFile.Save();
        RefreshLastWriteUtc();
    }

    /// <summary>
    /// 检测外部脚本（如 cuphead-mod CLI）修改配置文件后热重载，省去重启游戏的开销。
    /// </summary>
    public static void ReloadIfChanged()
    {
        if (configFile == null)
        {
            return;
        }

        string path = configFile.ConfigFilePath;
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            return;
        }

        DateTime curUtc = File.GetLastWriteTimeUtc(path);
        if (curUtc <= lastWriteUtc)
        {
            return;
        }

        lastWriteUtc = curUtc;
        configFile.Reload();
        Plugin.Log?.LogInfo(
            $"Config reloaded: Enabled={Enabled.Value}, ExtraHP={ExtraHealth.Value}, " +
            $"DmgMult={PlayerDamageMultiplier.Value}, InvMult={InvincibleMultiplier.Value}, " +
            $"TimeScale={CombatTimeScale.Value}, BossBar={ShowBossHpBar.Value}, " +
            $"KittyWeapon={KittyWeaponEnabled.Value}, MenuKey={ToggleMenuKey.Value}");
    }

    private static void RefreshLastWriteUtc()
    {
        string path = configFile?.ConfigFilePath;
        if (!string.IsNullOrEmpty(path) && File.Exists(path))
        {
            lastWriteUtc = File.GetLastWriteTimeUtc(path);
        }
    }
}
