using System.Reflection;
using CupheadEasyMod.Weapons;
using HarmonyLib;
using UnityEngine;

namespace CupheadEasyMod.Patches;

/// <summary>
/// 零侵入拦截豌豆枪 (WeaponPeashot) 的普攻与 EX 发射逻辑，变身为喵喵猫猫头炮而不修改云存档枚举。
/// </summary>
[HarmonyPatch(typeof(WeaponPeashot))]
internal static class KittyWeaponPatches
{
    private const int ExFleetCount = 8;
    private const float ExBaseDelay = 0.36f;
    private const float ExStaggerStep = 0.065f;
    private static int shotIndex;

    private static readonly FieldInfo BasicPrefabField =
        AccessTools.Field(typeof(AbstractLevelWeapon), "basicPrefab");

    private static readonly FieldInfo AllowSuperField =
        AccessTools.Field(typeof(LevelPlayerWeaponManager), "allowSuper");

    /// <summary>
    /// 5 张牌满且装备豌豆枪时，按 B（StartSuper）改为释放终极巨型猫猫激光炮。
    /// </summary>
    [HarmonyPatch(typeof(LevelPlayerWeaponManager), "StartSuper")]
    [HarmonyPrefix]
    private static bool PrefixStartSuper(LevelPlayerWeaponManager __instance)
    {
        return !TryLaunchMegaBeam(__instance);
    }

    /// <summary>
    /// 兼容尚未解锁原版 Super 的存档：5 张牌满按 B 误走 StartEx 时也升级为巨型猫猫激光炮。
    /// </summary>
    [HarmonyPatch(typeof(LevelPlayerWeaponManager), "StartEx")]
    [HarmonyPrefix]
    private static bool PrefixStartEx(LevelPlayerWeaponManager __instance)
    {
        return !TryLaunchMegaBeam(__instance);
    }

    private static bool TryLaunchMegaBeam(LevelPlayerWeaponManager wm)
    {
        if (!ModConfig.Enabled.Value || !ModConfig.KittyWeaponEnabled.Value || wm == null)
        {
            return false;
        }

        if (KittyMegaBeamBehaviour.IsRunning)
        {
            return true;
        }

        AbstractLevelWeapon curWeapon = wm.CurrentWeapon;
        if (curWeapon == null || curWeapon.id != Weapon.level_weapon_peashot)
        {
            return false;
        }

        var player = wm.GetComponent<LevelPlayerController>();
        if (player == null || player.stats == null)
        {
            return false;
        }

        if (player.stats.SuperMeter < player.stats.SuperMeterMax || player.stats.ChaliceShieldOn)
        {
            return false;
        }

        if (AllowSuperField != null && !(bool)AllowSuperField.GetValue(wm))
        {
            return false;
        }

        KittyMegaBeamBehaviour.Launch(player, wm);
        return true;
    }

    /// <summary>
    /// 改造豌豆枪普攻：交替发射大号猫猫头与粉色猫爪，附带轻度追踪、命中即消失与累计命中回血。
    /// </summary>
    [HarmonyPatch("fireBasic")]
    [HarmonyPostfix]
    private static void PostfixFireBasic(WeaponPeashot __instance, AbstractProjectile __result)
    {
        if (!ModConfig.Enabled.Value || !ModConfig.KittyWeaponEnabled.Value)
        {
            return;
        }

        var basicProj = __result as BasicProjectile;
        if (basicProj == null)
        {
            return;
        }

        KittyAssets.EnsureLoaded();
        Sprite chosen = (shotIndex % 2 == 0) ? KittyAssets.KittyHead : KittyAssets.KittyPaw;
        shotIndex++;

        basicProj.Speed *= 0.92f;
        basicProj.Damage *= 1.25f;
        // 保持命中敌人即消失，由 KittyBasicBehaviour 负责立即 Destroy，避免禁用 Animator 后子弹滞留。
        basicProj.CollisionDeath.Enemies = true;

        var behaviour = basicProj.gameObject.AddComponent<KittyBasicBehaviour>();
        behaviour.Init(basicProj, chosen, basicProj.PlayerId);
    }

    /// <summary>
    /// 改造豌豆枪 EX：禁用原版单颗大豌豆，召唤 8 只浮游炮式皇冠黄金猫猫舰队并触发爱心召唤环。
    /// </summary>
    [HarmonyPatch("fireEx")]
    [HarmonyPostfix]
    private static void PostfixFireEx(WeaponPeashot __instance, AbstractProjectile __result)
    {
        if (!ModConfig.Enabled.Value || !ModConfig.KittyWeaponEnabled.Value)
        {
            return;
        }

        if (__result == null)
        {
            return;
        }

        KittyAssets.EnsureLoaded();
        var basicPrefab = BasicPrefabField?.GetValue(__instance) as BasicProjectile;
        if (basicPrefab == null)
        {
            return;
        }

        PlayerId pid = __result.PlayerId;
        AbstractPlayerController player = PlayerManager.GetPlayer(pid);
        if (player == null)
        {
            return;
        }

        // 保留返回值对象防止调用方空引用，仅关闭其判定与视觉并延时清理。
        DisableOriginalEx(__result);

        // 召唤瞬间爆发 360° 爱心环、双层扩散光环与震屏增强仪式感。
        Vector3 center = player.center;
        KittyHeartFx.SpawnRing(center, 8, 220f, 1.05f, 0.58f);
        KittyShockwaveFx.Spawn(center, new Color(1f, 0.85f, 0.30f, 0.90f), 0.3f, 2.8f, 0.42f);
        KittyShockwaveFx.Spawn(center, new Color(1f, 0.55f, 0.78f, 0.75f), 0.2f, 2.1f, 0.32f);
        CupheadLevelCamera.Current?.Shake(8f, 0.35f);

        float exPerCat = WeaponProperties.LevelWeaponPeashot.Ex.damage * 0.55f;
        for (int i = 0; i < ExFleetCount; i++)
        {
            float initAngle = i * (360f / ExFleetCount);
            float launchDelay = ExBaseDelay + i * ExStaggerStep;
            BasicProjectile droneProj = basicPrefab.Create(center, initAngle, 0f);
            droneProj.Damage = exPerCat;
            droneProj.DamageRate = 0.1f;
            droneProj.PlayerId = pid;

            var drone = droneProj.gameObject.AddComponent<KittyExDroneBehaviour>();
            drone.Init(droneProj, player, initAngle, launchDelay, KittyAssets.KittyEx);
        }
    }

    private static void DisableOriginalEx(AbstractProjectile origEx)
    {
        origEx.Damage = 0f;
        origEx.DamagesType.SetAll(false);
        origEx.CollisionDeath.None();

        var exProj = origEx as WeaponPeashotExProjectile;
        if (exProj != null)
        {
            exProj.moveSpeed = 0f;
            exProj.maxDamage = 0f;
        }

        Collider2D[] cols = origEx.GetComponentsInChildren<Collider2D>(true);
        for (int i = 0; i < cols.Length; i++)
        {
            cols[i].enabled = false;
        }

        SpriteRenderer[] renderers = origEx.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].enabled = false;
        }

        Object.Destroy(origEx.gameObject, 0.05f);
    }
}
