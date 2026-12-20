using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace CupheadEasyMod.Patches;

/// <summary>
/// 仅在确认是玩家侧攻击命中敌人时放大伤害倍率，防止误伤玩家或破坏持续伤害的倍率状态。
/// </summary>
[HarmonyPatch(typeof(DamageDealer), nameof(DamageDealer.DealDamage))]
internal static class CombatPatches
{
    private static readonly FieldInfo DamageTypesField =
        AccessTools.Field(typeof(DamageDealer), "damageTypes");

    private struct DamageRestoreState
    {
        public bool Modified;
        public float OriginalMultiplier;
    }

    /// <summary>
    /// 临时放大单次 DealDamage 的 DamageMultiplier，借助原版公式维持大招能量获取速度稳定。
    /// </summary>
    [HarmonyPrefix]
    private static void PrefixDealDamage(DamageDealer __instance, GameObject hit, out DamageRestoreState __state)
    {
        __state = default;
        if (!ModConfig.Enabled.Value || hit == null || DamageTypesField == null)
        {
            return;
        }

        float mult = ModConfig.PlayerDamageMultiplier.Value;
        if (Mathf.Approximately(mult, 1f))
        {
            return;
        }

        var dTypes = DamageTypesField.GetValue(__instance) as DamageDealer.DamageTypesManager;
        // 严格阵营隔离：仅允许只伤害敌方且不伤害玩家的攻击源参与增伤。
        if (dTypes == null || !dTypes.Enemies || dTypes.Player)
        {
            return;
        }

        DamageReceiver receiver = ResolveReceiver(hit);
        if (receiver == null || receiver.type != DamageReceiver.Type.Enemy)
        {
            return;
        }

        float origMult = __instance.DamageMultiplier;
        __state = new DamageRestoreState
        {
            Modified = true,
            OriginalMultiplier = origMult
        };
        __instance.DamageMultiplier = origMult * mult;
    }

    /// <summary>
    /// 立即恢复原版 DamageMultiplier，避免激光等高频判定子弹产生指数级累乘。
    /// </summary>
    [HarmonyPostfix]
    private static void PostfixDealDamage(DamageDealer __instance, DamageRestoreState __state)
    {
        if (!__state.Modified)
        {
            return;
        }

        __instance.DamageMultiplier = __state.OriginalMultiplier;
    }

    /// <summary>
    /// 与原版 DealDamage 保持一致的接收器解析顺序，兼容挂在子碰撞体上的 DamageReceiverChild。
    /// </summary>
    private static DamageReceiver ResolveReceiver(GameObject hit)
    {
        var direct = hit.GetComponent<DamageReceiver>();
        if (direct != null)
        {
            return direct;
        }

        var child = hit.GetComponent<DamageReceiverChild>();
        if (child != null && child.enabled)
        {
            return child.Receiver;
        }

        return null;
    }
}
