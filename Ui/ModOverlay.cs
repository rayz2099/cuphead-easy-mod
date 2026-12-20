using Rewired;
using UnityEngine;

namespace CupheadEasyMod.Ui;

/// <summary>
/// 承担局内 Boss 血条、支持键鼠与手柄双模式导航的配置面板、配置热重载轮询与战斗慢动作控制。
/// </summary>
internal class ModOverlay : MonoBehaviour
{
    private const int MenuItemCount = 7;
    private const float ReloadPollInterval = 0.5f;
    private const float ToggleCooldown = 0.25f;

    private bool showMenu;
    private int selectedIdx;
    private float reloadTimer;
    private float lastToggleTime = -10f;
    private Rect windowRect = new Rect(24f, 64f, 390f, 365f);
    private Texture2D solidTex;

    private void Awake()
    {
        solidTex = new Texture2D(1, 1);
        solidTex.SetPixel(0, 0, Color.white);
        solidTex.Apply();
    }

    private void Update()
    {
        PollConfigHotReload();
        HandleToggleInput();

        if (showMenu)
        {
            HandleMenuNavigation();
        }

        UpdateCombatTimeScale();
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        if (solidTex != null)
        {
            Destroy(solidTex);
        }
    }

    /// <summary>
    /// 按固定周期检查配置文件是否被外部 CLI 修改，使用非缩放时间确保暂停时也能热重载。
    /// </summary>
    private void PollConfigHotReload()
    {
        reloadTimer += Time.unscaledDeltaTime;
        if (reloadTimer < ReloadPollInterval)
        {
            return;
        }

        reloadTimer = 0f;
        ModConfig.ReloadIfChanged();
    }

    /// <summary>
    /// 并行监听键盘（F8 / 反引号）与手柄组合键（L3+R3 或 LB+RB+Select），兼容无键鼠客厅场景。
    /// </summary>
    private void HandleToggleInput()
    {
        if (Time.unscaledTime - lastToggleTime < ToggleCooldown)
        {
            return;
        }

        bool kbToggle =
            Input.GetKeyDown(ModConfig.ToggleMenuKey.Value) ||
            Input.GetKeyDown(KeyCode.BackQuote);

        // XInput 标准：L3=JoystickButton8, R3=JoystickButton9
        bool l3Down = Input.GetKeyDown(KeyCode.JoystickButton8);
        bool r3Down = Input.GetKeyDown(KeyCode.JoystickButton9);
        bool l3Held = Input.GetKey(KeyCode.JoystickButton8);
        bool r3Held = Input.GetKey(KeyCode.JoystickButton9);
        bool stickCombo = (l3Held && r3Down) || (l3Down && r3Held);

        // Rewired 通用兜底：按住 LB(SwitchWeapon) + RB(Lock) 时按下 Select(EquipMenu)
        bool rewiredCombo = false;
        Player p1 = GetRewiredPlayerOne();
        if (p1 != null)
        {
            bool lbHeld = p1.GetButton((int)CupheadButton.SwitchWeapon);
            bool rbHeld = p1.GetButton((int)CupheadButton.Lock);
            bool equipDown = p1.GetButtonDown((int)CupheadButton.EquipMenu);
            rewiredCombo = lbHeld && rbHeld && equipDown;
        }

        if (kbToggle || stickCombo || rewiredCombo)
        {
            showMenu = !showMenu;
            lastToggleTime = Time.unscaledTime;
        }
    }

    /// <summary>
    /// 在面板打开期间接管方向键/十字键/A/B 导航，全程无需鼠标即可调参。
    /// </summary>
    private void HandleMenuNavigation()
    {
        Player p1 = GetRewiredPlayerOne();

        bool up = Input.GetKeyDown(KeyCode.UpArrow) || (p1 != null && p1.GetButtonDown((int)CupheadButton.MenuUp));
        bool down = Input.GetKeyDown(KeyCode.DownArrow) || (p1 != null && p1.GetButtonDown((int)CupheadButton.MenuDown));
        bool left = Input.GetKeyDown(KeyCode.LeftArrow) || (p1 != null && p1.GetButtonDown((int)CupheadButton.MenuLeft));
        bool right = Input.GetKeyDown(KeyCode.RightArrow) || (p1 != null && p1.GetButtonDown((int)CupheadButton.MenuRight));
        bool accept = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || (p1 != null && p1.GetButtonDown((int)CupheadButton.Accept));
        bool cancel = Input.GetKeyDown(KeyCode.Escape) || (p1 != null && p1.GetButtonDown((int)CupheadButton.Cancel));

        if (cancel)
        {
            showMenu = false;
            lastToggleTime = Time.unscaledTime;
            return;
        }

        if (up)
        {
            selectedIdx = (selectedIdx + MenuItemCount - 1) % MenuItemCount;
        }
        else if (down)
        {
            selectedIdx = (selectedIdx + 1) % MenuItemCount;
        }

        if (left)
        {
            AdjustSelectedItem(-1);
        }
        else if (right)
        {
            AdjustSelectedItem(1);
        }
        else if (accept)
        {
            ToggleSelectedBool();
        }
    }

    private void ToggleSelectedBool()
    {
        if (selectedIdx == 0)
        {
            ModConfig.Enabled.Value = !ModConfig.Enabled.Value;
            ModConfig.Save();
        }
        else if (selectedIdx == 1)
        {
            ModConfig.ShowBossHpBar.Value = !ModConfig.ShowBossHpBar.Value;
            ModConfig.Save();
        }
        else if (selectedIdx == 2)
        {
            ModConfig.KittyWeaponEnabled.Value = !ModConfig.KittyWeaponEnabled.Value;
            ModConfig.Save();
        }
    }

    private void AdjustSelectedItem(int dir)
    {
        bool changed = false;

        switch (selectedIdx)
        {
            case 0:
                ModConfig.Enabled.Value = dir > 0;
                changed = true;
                break;
            case 1:
                ModConfig.ShowBossHpBar.Value = dir > 0;
                changed = true;
                break;
            case 2:
                ModConfig.KittyWeaponEnabled.Value = dir > 0;
                changed = true;
                break;
            case 3:
                int nextHp = Mathf.Clamp(ModConfig.ExtraHealth.Value + dir, 0, 6);
                if (nextHp != ModConfig.ExtraHealth.Value)
                {
                    ModConfig.ExtraHealth.Value = nextHp;
                    changed = true;
                }
                break;
            case 4:
                float nextDmg = Mathf.Clamp(Mathf.Round((ModConfig.PlayerDamageMultiplier.Value + dir * 0.25f) * 4f) / 4f, 0.5f, 5.0f);
                if (!Mathf.Approximately(nextDmg, ModConfig.PlayerDamageMultiplier.Value))
                {
                    ModConfig.PlayerDamageMultiplier.Value = nextDmg;
                    changed = true;
                }
                break;
            case 5:
                float nextInv = Mathf.Clamp(Mathf.Round((ModConfig.InvincibleMultiplier.Value + dir * 0.5f) * 2f) / 2f, 1.0f, 5.0f);
                if (!Mathf.Approximately(nextInv, ModConfig.InvincibleMultiplier.Value))
                {
                    ModConfig.InvincibleMultiplier.Value = nextInv;
                    changed = true;
                }
                break;
            case 6:
                float nextTs = Mathf.Clamp(Mathf.Round((ModConfig.CombatTimeScale.Value + dir * 0.05f) * 20f) / 20f, 0.5f, 1.0f);
                if (!Mathf.Approximately(nextTs, ModConfig.CombatTimeScale.Value))
                {
                    ModConfig.CombatTimeScale.Value = nextTs;
                    changed = true;
                }
                break;
        }

        if (changed)
        {
            ModConfig.Save();
        }
    }

    private static Player GetRewiredPlayerOne()
    {
        if (!ReInput.isReady || ReInput.players == null)
        {
            return null;
        }

        return ReInput.players.GetPlayer(0);
    }

    /// <summary>
    /// 仅在非暂停的关卡战斗内调节 Time.timeScale，避免污染 CupheadTime.GlobalSpeed 或破坏暂停菜单。
    /// </summary>
    private void UpdateCombatTimeScale()
    {
        Level curLevel = Level.Current;
        bool inActiveCombat =
            curLevel != null &&
            curLevel.Started &&
            !curLevel.Ending &&
            !CupheadTime.IsPaused();

        float targetScale = (ModConfig.Enabled.Value && inActiveCombat)
            ? ModConfig.CombatTimeScale.Value
            : 1f;

        if (!Mathf.Approximately(Time.timeScale, targetScale))
        {
            Time.timeScale = targetScale;
        }
    }

    private void OnGUI()
    {
        if (ModConfig.Enabled.Value && ModConfig.ShowBossHpBar.Value)
        {
            DrawBossHpBar();
        }

        if (showMenu)
        {
            windowRect = GUI.Window(268910, windowRect, DrawConfigWindow, "Cuphead Easy Mod");
        }
    }

    /// <summary>
    /// 基于原版 Level.Current.timeline 绘制顶部居中 Boss 血条与转阶段刻度。
    /// </summary>
    private void DrawBossHpBar()
    {
        Level curLevel = Level.Current;
        if (curLevel == null || !curLevel.Started || curLevel.timeline == null)
        {
            return;
        }

        float maxHp = curLevel.timeline.health;
        if (maxHp <= 0f)
        {
            return;
        }

        float remHp = Mathf.Clamp(maxHp - curLevel.timeline.damage, 0f, maxHp);
        float ratio = remHp / maxHp;

        float barW = Mathf.Min(Screen.width * 0.48f, 520f);
        float barH = 18f;
        float barX = (Screen.width - barW) * 0.5f;
        float barY = 18f;

        Color prevColor = GUI.color;

        GUI.color = new Color(0f, 0f, 0f, 0.65f);
        GUI.DrawTexture(new Rect(barX - 2f, barY - 2f, barW + 4f, barH + 4f), solidTex);

        GUI.color = new Color(0.92f, 0.28f, 0.24f, 0.92f);
        GUI.DrawTexture(new Rect(barX, barY, barW * ratio, barH), solidTex);

        // 阶段刻度线（timeline.events[].percentage 表示已损失血量比例）
        var events = curLevel.timeline.events;
        if (events != null)
        {
            GUI.color = new Color(1f, 0.95f, 0.6f, 0.9f);
            for (int i = 0; i < events.Count; i++)
            {
                float remainPct = 1f - events[i].percentage;
                if (remainPct <= 0.01f || remainPct >= 0.99f)
                {
                    continue;
                }

                float tickX = barX + barW * remainPct;
                GUI.DrawTexture(new Rect(tickX - 1f, barY, 2f, barH), solidTex);
            }
        }

        GUI.color = Color.white;
        var labelStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 12,
            fontStyle = FontStyle.Bold
        };
        string hpText = $"{Mathf.CeilToInt(remHp)} / {Mathf.CeilToInt(maxHp)}  ({ratio * 100f:0.0}%)";
        GUI.Label(new Rect(barX, barY, barW, barH), hpText, labelStyle);

        GUI.color = prevColor;
    }

    /// <summary>
    /// 渲染同时支持手柄高亮导航与鼠标拖拽滑块的局内控制面板。
    /// </summary>
    private void DrawConfigWindow(int id)
    {
        bool dirty = false;
        Color origColor = GUI.color;

        GUILayout.Space(6f);

        GUI.color = selectedIdx == 0 ? Color.yellow : origColor;
        string p0 = selectedIdx == 0 ? "> " : "  ";
        bool nextEnabled = GUILayout.Toggle(ModConfig.Enabled.Value, $"{p0}启用 Mod 总开关");
        if (nextEnabled != ModConfig.Enabled.Value)
        {
            ModConfig.Enabled.Value = nextEnabled;
            selectedIdx = 0;
            dirty = true;
        }

        GUI.color = selectedIdx == 1 ? Color.yellow : origColor;
        string p1 = selectedIdx == 1 ? "> " : "  ";
        bool nextBar = GUILayout.Toggle(ModConfig.ShowBossHpBar.Value, $"{p1}显示 Boss 血条");
        if (nextBar != ModConfig.ShowBossHpBar.Value)
        {
            ModConfig.ShowBossHpBar.Value = nextBar;
            selectedIdx = 1;
            dirty = true;
        }

        GUI.color = selectedIdx == 2 ? Color.yellow : origColor;
        string pKitty = selectedIdx == 2 ? "> " : "  ";
        bool nextKitty = GUILayout.Toggle(ModConfig.KittyWeaponEnabled.Value, $"{pKitty}喵喵猫猫头炮 (替换豌豆枪)");
        if (nextKitty != ModConfig.KittyWeaponEnabled.Value)
        {
            ModConfig.KittyWeaponEnabled.Value = nextKitty;
            selectedIdx = 2;
            dirty = true;
        }

        GUILayout.Space(6f);
        GUI.color = selectedIdx == 3 ? Color.yellow : origColor;
        string p3 = selectedIdx == 3 ? "> " : "  ";
        int curHp = ModConfig.ExtraHealth.Value;
        GUILayout.Label($"{p3}额外生命上限: +{curHp} (重进关卡生效，上限 9 血)");
        int nextHp = Mathf.RoundToInt(GUILayout.HorizontalSlider(curHp, 0f, 6f));
        if (nextHp != curHp)
        {
            ModConfig.ExtraHealth.Value = nextHp;
            selectedIdx = 3;
            dirty = true;
        }

        GUILayout.Space(4f);
        GUI.color = selectedIdx == 4 ? Color.yellow : origColor;
        string p4 = selectedIdx == 4 ? "> " : "  ";
        float curDmg = ModConfig.PlayerDamageMultiplier.Value;
        GUILayout.Label($"{p4}玩家伤害倍率: {curDmg:0.00}x");
        float nextDmg = Mathf.Round(GUILayout.HorizontalSlider(curDmg, 0.5f, 5.0f) * 20f) / 20f;
        if (!Mathf.Approximately(nextDmg, curDmg))
        {
            ModConfig.PlayerDamageMultiplier.Value = nextDmg;
            selectedIdx = 4;
            dirty = true;
        }

        GUILayout.Space(4f);
        GUI.color = selectedIdx == 5 ? Color.yellow : origColor;
        string p5 = selectedIdx == 5 ? "> " : "  ";
        float curInv = ModConfig.InvincibleMultiplier.Value;
        GUILayout.Label($"{p5}无敌时间倍率: {curInv:0.0}x");
        float nextInv = Mathf.Round(GUILayout.HorizontalSlider(curInv, 1.0f, 5.0f) * 10f) / 10f;
        if (!Mathf.Approximately(nextInv, curInv))
        {
            ModConfig.InvincibleMultiplier.Value = nextInv;
            selectedIdx = 5;
            dirty = true;
        }

        GUILayout.Space(4f);
        GUI.color = selectedIdx == 6 ? Color.yellow : origColor;
        string p6 = selectedIdx == 6 ? "> " : "  ";
        float curTs = ModConfig.CombatTimeScale.Value;
        GUILayout.Label($"{p6}战斗时间倍率: {curTs:0.00}x");
        float nextTs = Mathf.Round(GUILayout.HorizontalSlider(curTs, 0.5f, 1.0f) * 20f) / 20f;
        if (!Mathf.Approximately(nextTs, curTs))
        {
            ModConfig.CombatTimeScale.Value = nextTs;
            selectedIdx = 6;
            dirty = true;
        }

        GUI.color = origColor;
        GUILayout.Space(8f);
        GUILayout.Label($"开关: {ModConfig.ToggleMenuKey.Value} / ` / L3+R3 / LB+RB+Select");
        GUILayout.Label("手柄: 十字键上下选 / 左右调 / A切换 / B关闭");
        GUI.DragWindow(new Rect(0f, 0f, 10000f, 24f));

        if (dirty)
        {
            ModConfig.Save();
        }
    }
}
