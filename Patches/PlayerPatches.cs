using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace CupheadEasyMod.Patches;

/// <summary>
/// 拦截玩家生命上限与受击无敌时间，降低容错惩罚而不破坏原版 HUD 契约。
/// </summary>
[HarmonyPatch]
internal static class PlayerPatches
{
    private const float MaxInvincibleSeconds = 10f;

    // 缓存私有 setter，避免每次初始化关卡都执行反射查找。
    private static readonly MethodInfo SetHealthMaxMethod =
        AccessTools.PropertySetter(typeof(PlayerStatsManager), nameof(PlayerStatsManager.HealthMax));

    /// <summary>
    /// 在原版计算血量上限后叠加 ExtraHealth，并遵守原版 HEALTH_TRUE_MAX=9 的贴图上限。
    /// </summary>
    [HarmonyPatch(typeof(PlayerStatsManager), "CalculateHealthMax")]
    [HarmonyPostfix]
    private static void PostfixCalculateHealthMax(PlayerStatsManager __instance)
    {
        if (!ModConfig.Enabled.Value)
        {
            return;
        }

        int extra = ModConfig.ExtraHealth.Value;
        if (extra <= 0 || SetHealthMaxMethod == null)
        {
            return;
        }

        int nextMax = Mathf.Clamp(__instance.HealthMax + extra, 1, PlayerStatsManager.HEALTH_TRUE_MAX);
        SetHealthMaxMethod.Invoke(__instance, new object[] { nextMax });
    }

    /// <summary>
    /// 延长受击和复活触发的无敌时长，为新手留出更宽的走位恢复窗口。
    /// </summary>
    [HarmonyPatch(typeof(PlayerDamageReceiver), nameof(PlayerDamageReceiver.Invulnerable))]
    [HarmonyPrefix]
    private static void PrefixInvulnerable(ref float time)
    {
        if (!ModConfig.Enabled.Value || time <= 0f)
        {
            return;
        }

        float mult = ModConfig.InvincibleMultiplier.Value;
        if (mult <= 1.001f)
        {
            return;
        }

        float scaled = time * mult;
        time = Mathf.Clamp(scaled, time, MaxInvincibleSeconds);
    }
}
