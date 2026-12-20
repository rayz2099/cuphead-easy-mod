using UnityEngine;

namespace CupheadEasyMod.Weapons;

/// <summary>
/// 终极巨型猫猫彩虹激光炮（5 张牌满触发，参考茶杯头/圣杯小姐 Super I 激光）：
/// 蓄力召唤超大皇冠黄金猫猫炮口 -> 全屏 3 层软边金粉激光高频多段轰击 -> 爱心环收尾。
/// </summary>
internal class KittyMegaBeamBehaviour : MonoBehaviour
{
    private const float ChargeDuration = 0.28f;
    private const float FireDuration = 1.65f;
    private const float FadeDuration = 0.25f;
    private const float BeamLength = 1800f;
    private const float BeamHitHeight = 210f;
    private const float MuzzleOffsetX = 95f;
    private const float MuzzleOffsetY = 12f;

    private static Sprite cachedBeamSprite;
    private static bool activeBeamRunning;

    public static bool IsRunning => activeBeamRunning;

    private LevelPlayerController player;
    private DamageDealer damageDealer;
    private Transform muzzleObj;
    private SpriteRenderer muzzleSr;
    private Transform beamRoot;
    private SpriteRenderer outerBeamSr;
    private SpriteRenderer midBeamSr;
    private SpriteRenderer coreBeamSr;

    private float elapsed;
    private float facing = 1f;
    private float heartEmitTimer;
    private float ringEmitTimer;
    private float shakeTimer;
    private bool fireStarted;
    private bool endStarted;
    private bool loopPlaying;
    private bool cleaned;

    /// <summary>
    /// 启动终极激光炮，确保同一时刻最多存在一道激光并进入安全无敌态。
    /// </summary>
    public static void Launch(LevelPlayerController player, LevelPlayerWeaponManager wm)
    {
        if (player == null || activeBeamRunning)
        {
            return;
        }

        KittyAssets.EnsureLoaded();
        EnsureBeamSprite();

        activeBeamRunning = true;
        wm?.CurrentWeapon?.EndBasic();

        // 扣满能量槽并开启无敌，参考 LevelPlayerWeaponManager.StartSuper。
        player.stats.OnSuper();
        player.stats.SetInvincible(true);

        var go = new GameObject("KittyMegaBeam");
        var beam = go.AddComponent<KittyMegaBeamBehaviour>();
        beam.Init(player);
    }

    private void Init(LevelPlayerController owner)
    {
        player = owner;
        facing = owner.transform.localScale.x >= 0f ? 1f : -1f;

        BuildVisuals();
        UpdateAnchor();

        AudioManager.Play("player_super_beam_start");
        Vector3 muzzlePos = muzzleObj.position;
        KittyShockwaveFx.Spawn(muzzlePos, new Color(1f, 0.85f, 0.30f, 0.92f), 2.2f, 0.4f, ChargeDuration);
        KittyShockwaveFx.Spawn(muzzlePos, new Color(1f, 0.55f, 0.78f, 0.82f), 1.6f, 0.25f, ChargeDuration);
        KittyHeartFx.SpawnRing(muzzlePos, 8, 170f, 0.95f, 0.45f);
    }

    private void BuildVisuals()
    {
        // 超大号皇冠黄金猫猫头炮口
        var mGo = new GameObject("MuzzleKitty");
        mGo.transform.SetParent(transform, false);
        muzzleObj = mGo.transform;
        muzzleSr = mGo.AddComponent<SpriteRenderer>();
        muzzleSr.sprite = KittyAssets.KittyEx;
        muzzleSr.sortingOrder = 995;
        muzzleObj.localScale = new Vector3(0.4f, 0.4f, 1f);

        // 三层叠加激光柱（外层粉晕、中层暖金、内层炽白核心）
        var bRoot = new GameObject("BeamRoot");
        bRoot.transform.SetParent(transform, false);
        beamRoot = bRoot.transform;

        outerBeamSr = CreateBeamLayer("OuterPink", new Color(1f, 0.45f, 0.76f, 0.88f), 990);
        midBeamSr = CreateBeamLayer("MidGold", new Color(1f, 0.86f, 0.28f, 0.95f), 991);
        coreBeamSr = CreateBeamLayer("InnerWhite", new Color(1f, 0.99f, 0.92f, 1f), 992);

        SetBeamVisible(false);
    }

    private SpriteRenderer CreateBeamLayer(string name, Color color, int sortingOrder)
    {
        var layerGo = new GameObject(name);
        layerGo.transform.SetParent(beamRoot, false);
        var sr = layerGo.AddComponent<SpriteRenderer>();
        sr.sprite = cachedBeamSprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        return sr;
    }

    private void SetBeamVisible(bool visible)
    {
        if (outerBeamSr != null) outerBeamSr.enabled = visible;
        if (midBeamSr != null) midBeamSr.enabled = visible;
        if (coreBeamSr != null) coreBeamSr.enabled = visible;
    }

    private void UpdateAnchor()
    {
        if (player == null)
        {
            return;
        }

        facing = player.transform.localScale.x >= 0f ? 1f : -1f;
        Vector3 muzzlePos = player.center + new Vector3(facing * MuzzleOffsetX, MuzzleOffsetY, 0f);
        muzzleObj.position = muzzlePos;
        muzzleObj.localScale = new Vector3(facing * Mathf.Abs(muzzleObj.localScale.x), muzzleObj.localScale.y, 1f);

        beamRoot.position = muzzlePos;
        beamRoot.localEulerAngles = new Vector3(0f, 0f, facing >= 0f ? 0f : 180f);
    }

    private void Update()
    {
        if (cleaned)
        {
            return;
        }

        if (player == null || player.IsDead || Level.Current == null || Level.Current.Ending)
        {
            Cleanup();
            Destroy(gameObject);
            return;
        }

        float dt = CupheadTime.Delta;
        elapsed += dt;
        UpdateAnchor();

        if (elapsed < ChargeDuration)
        {
            UpdateChargePhase();
            return;
        }

        float fireElapsed = elapsed - ChargeDuration;
        if (fireElapsed < FireDuration)
        {
            if (!fireStarted)
            {
                BeginFirePhase();
            }
            UpdateFirePhase(fireElapsed, dt);
            return;
        }

        float fadeElapsed = fireElapsed - FireDuration;
        if (fadeElapsed < FadeDuration)
        {
            if (!endStarted)
            {
                BeginEndPhase();
            }
            UpdateFadePhase(fadeElapsed / FadeDuration);
            return;
        }

        Cleanup();
        Destroy(gameObject);
    }

    private void UpdateChargePhase()
    {
        float p = Mathf.Clamp01(elapsed / ChargeDuration);
        float s = Mathf.Lerp(0.45f, 2.75f, 1f - (1f - p) * (1f - p));
        muzzleObj.localScale = new Vector3(facing * s, s, 1f);
        muzzleSr.color = Color.Lerp(Color.white, new Color(1f, 0.94f, 0.55f, 1f), 0.5f + 0.5f * Mathf.Sin(elapsed * 45f));
    }

    private void BeginFirePhase()
    {
        fireStarted = true;
        SetBeamVisible(true);

        AudioManager.Play("player_superbeam_firing_loop");
        AudioManager.Play("player_superbeam_milk_explosion");
        loopPlaying = true;

        float baseDmg = WeaponProperties.LevelSuperBeam.damage * 1.15f;
        damageDealer = new DamageDealer(
            baseDmg,
            0.075f,
            DamageDealer.DamageSource.Super,
            damagesPlayer: false,
            damagesEnemy: true,
            damagesOther: true);
        damageDealer.DamageMultiplier *= PlayerManager.DamageMultiplier;
        damageDealer.PlayerId = player.id;
        damageDealer.OnDealDamage += OnBeamHitEnemy;

        var tracker = new MeterScoreTracker(MeterScoreTracker.Type.Super);
        tracker.Add(damageDealer);

        KittyShockwaveFx.Spawn(muzzleObj.position, new Color(1f, 0.85f, 0.30f, 0.95f), 0.35f, 3.2f, 0.4f);
        CupheadLevelCamera.Current?.Shake(9f, 0.3f);
    }

    private void UpdateFirePhase(float fireElapsed, float dt)
    {
        float pulse = 1f + Mathf.Sin(fireElapsed * 42f) * 0.14f;
        float muzzleScale = 2.55f + Mathf.Sin(fireElapsed * 30f) * 0.18f;
        muzzleObj.localScale = new Vector3(facing * muzzleScale, muzzleScale, 1f);

        // 光带贴图原始尺寸 64x128 (pixelsPerUnit=1)，按目标长度与高度缩放。
        float lenScale = BeamLength / 64f;
        outerBeamSr.transform.localScale = new Vector3(lenScale, (240f * pulse) / 128f, 1f);
        midBeamSr.transform.localScale = new Vector3(lenScale, (145f * pulse) / 128f, 1f);
        coreBeamSr.transform.localScale = new Vector3(lenScale, (68f * (1f + Mathf.Sin(fireElapsed * 56f) * 0.12f)) / 128f, 1f);

        // 持续沿光束向前喷涌爱心星尘与光环。
        heartEmitTimer += dt;
        if (heartEmitTimer >= 0.045f)
        {
            heartEmitTimer = 0f;
            Vector3 spawnPos = muzzleObj.position + new Vector3(facing * Random.Range(20f, 220f), Random.Range(-85f, 85f), 0f);
            Vector3 vel = new Vector3(facing * Random.Range(650f, 1250f), Random.Range(-90f, 90f), 0f);
            Color tint = Random.value > 0.5f ? Color.white : new Color(1f, 0.9f, 0.45f, 1f);
            KittyHeartFx.Spawn(spawnPos, vel, Random.Range(0.75f, 1.25f), 0.42f, tint);
        }

        ringEmitTimer += dt;
        if (ringEmitTimer >= 0.16f)
        {
            ringEmitTimer = 0f;
            KittyShockwaveFx.Spawn(muzzleObj.position, new Color(1f, 0.55f, 0.78f, 0.7f), 0.3f, 2.2f, 0.28f);
        }

        shakeTimer += dt;
        if (shakeTimer >= 0.11f)
        {
            shakeTimer = 0f;
            CupheadLevelCamera.Current?.Shake(4.5f, 0.12f);
        }
    }

    private void BeginEndPhase()
    {
        endStarted = true;
        StopLoopAudio();
        AudioManager.Play("player_super_beam_end_ground");
        KittyHeartFx.SpawnRing(muzzleObj.position, 10, 260f, 1.05f, 0.58f);
        KittyShockwaveFx.Spawn(muzzleObj.position, new Color(1f, 0.85f, 0.30f, 0.9f), 0.3f, 2.6f, 0.35f);
    }

    private void UpdateFadePhase(float t)
    {
        float remain = 1f - t;
        float lenScale = BeamLength / 64f;
        outerBeamSr.transform.localScale = new Vector3(lenScale, (240f * remain) / 128f, 1f);
        midBeamSr.transform.localScale = new Vector3(lenScale, (145f * remain) / 128f, 1f);
        coreBeamSr.transform.localScale = new Vector3(lenScale, (68f * remain) / 128f, 1f);

        outerBeamSr.color = new Color(1f, 0.45f, 0.76f, 0.88f * remain);
        midBeamSr.color = new Color(1f, 0.86f, 0.28f, 0.95f * remain);
        coreBeamSr.color = new Color(1f, 0.99f, 0.92f, remain);

        float ms = Mathf.Lerp(2.55f, 0.2f, t);
        muzzleObj.localScale = new Vector3(facing * ms, ms, 1f);
        muzzleSr.color = new Color(1f, 1f, 1f, remain);
    }

    private void FixedUpdate()
    {
        if (!fireStarted || endStarted || damageDealer == null || cleaned)
        {
            return;
        }

        // 必须驱动 DamageDealer.FixedUpdate()，否则 damageRate 计时器永不前进只会结算第一跳伤害。
        damageDealer.FixedUpdate();

        Vector2 boxCenter = (Vector2)muzzleObj.position + new Vector2(facing * BeamLength * 0.5f, 0f);
        var boxSize = new Vector2(BeamLength, BeamHitHeight);
        Collider2D[] hits = Physics2D.OverlapBoxAll(boxCenter, boxSize, 0f);
        if (hits == null)
        {
            return;
        }

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i];
            if (col != null && col.gameObject != null)
            {
                damageDealer.DealDamage(col.gameObject);
            }
        }
    }

    private void OnBeamHitEnemy(float damage, DamageReceiver receiver, DamageDealer dealer)
    {
        if (receiver == null || receiver.type != DamageReceiver.Type.Enemy)
        {
            return;
        }

        Vector3 hitPos = receiver.transform.position + new Vector3(Random.Range(-35f, 35f), Random.Range(-45f, 45f), 0f);
        KittyHeartFx.SpawnBurst(hitPos, 2);
    }

    private void StopLoopAudio()
    {
        if (!loopPlaying)
        {
            return;
        }

        loopPlaying = false;
        AudioManager.Stop("player_superbeam_firing_loop");
    }

    private void Cleanup()
    {
        if (cleaned)
        {
            return;
        }

        cleaned = true;
        activeBeamRunning = false;
        StopLoopAudio();

        if (damageDealer != null)
        {
            damageDealer.OnDealDamage -= OnBeamHitEnemy;
            damageDealer = null;
        }

        if (player != null && player.stats != null)
        {
            player.stats.SetInvincible(false);
            player.stats.OnSuperEnd();
        }
    }

    private void OnDestroy()
    {
        Cleanup();
    }

    private static void EnsureBeamSprite()
    {
        if (cachedBeamSprite != null)
        {
            return;
        }

        const int width = 64;
        const int height = 128;
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        for (int y = 0; y < height; y++)
        {
            float v = y / (float)(height - 1);
            // 垂直方向平滑羽化，中心实心发光、上下边缘柔和过渡。
            float alpha = Mathf.Pow(Mathf.Sin(v * Mathf.PI), 0.7f);
            for (int x = 0; x < width; x++)
            {
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        // pivot 设在左中 (0, 0.5)，使激光从猫猫头炮口单向延伸至屏幕边缘。
        cachedBeamSprite = Sprite.Create(tex, new Rect(0f, 0f, width, height), new Vector2(0f, 0.5f), 1.0f);
    }
}
