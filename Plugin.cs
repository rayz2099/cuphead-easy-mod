using BepInEx;
using BepInEx.Logging;
using CupheadEasyMod.Ui;
using HarmonyLib;
using UnityEngine;

namespace CupheadEasyMod;

/// <summary>
/// BepInEx 插件入口，负责初始化配置、注册 Harmony 补丁并挂载常驻 HUD 组件。
/// </summary>
[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    internal static ManualLogSource Log { get; private set; }
    private Harmony harmony;
    private GameObject overlayObj;

    private void Awake()
    {
        Log = Logger;
        ModConfig.Init(Config);

        harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
        harmony.PatchAll();

        // 挂载独立的常驻对象承载 IMGUI 与时间缩放控制，避免随场景切换被销毁。
        overlayObj = new GameObject("CupheadEasyMod_Overlay");
        DontDestroyOnLoad(overlayObj);
        overlayObj.hideFlags = HideFlags.HideAndDontSave;
        overlayObj.AddComponent<ModOverlay>();

        Log.LogInfo(
            $"{MyPluginInfo.PLUGIN_NAME} v{MyPluginInfo.PLUGIN_VERSION} loaded " +
            $"(Enabled={ModConfig.Enabled.Value}, ExtraHP={ModConfig.ExtraHealth.Value}, " +
            $"DmgMult={ModConfig.PlayerDamageMultiplier.Value}, InvMult={ModConfig.InvincibleMultiplier.Value}, " +
            $"TimeScale={ModConfig.CombatTimeScale.Value}, MenuKey={ModConfig.ToggleMenuKey.Value})");
    }

    private void OnDestroy()
    {
        harmony?.UnpatchSelf();
        if (overlayObj != null)
        {
            Destroy(overlayObj);
        }
        // 确保插件卸载时不会残留非正常时间缩放。
        Time.timeScale = 1f;
    }
}
