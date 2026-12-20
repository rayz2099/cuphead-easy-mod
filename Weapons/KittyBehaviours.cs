using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace CupheadEasyMod.Weapons;

/// <summary>
/// 共享工具：查找最近活跃敌人，并在全局关卡切换时维护猫猫炮命中回血计数。
/// </summary>
internal static class KittyCombatUtils
{
    private static readonly Dictionary<PlayerId, int> HitCounters = new Dictionary<PlayerId, int>();
    private static Level lastLevel;

    private static readonly MethodInfo SetSuperMeterMethod =
        AccessTools.PropertySetter(typeof(PlayerStatsManager), nameof(PlayerStatsManager.SuperMeter));
    private static readonly MethodInfo OnSuperChangedMethod =
        AccessTools.Method(typeof(PlayerStatsManager), "OnSuperChanged", new[] { typeof(bool) });

    /// <summary>
    /// 扫描当前场景内启用的敌方 DamageReceiver，返回距离 origin 最近的目标位置。
    /// </summary>
    public static bool TryFindNearestEnemy(Vector2 origin, float maxRange, out Vector2 targetPos)
    {
        targetPos = Vector2.zero;
        DamageReceiver[] receivers = Object.FindObjectsOfType<DamageReceiver>();
        if (receivers == null || receivers.Length == 0)
        {
            return false;
        }

        float bestDistSq = maxRange * maxRange;
        bool found = false;
        for (int i = 0; i < receivers.Length; i++)
        {
            DamageReceiver recv = receivers[i];
            if (recv == null || !recv.enabled || recv.type != DamageReceiver.Type.Enemy)
            {
                continue;
            }

            if (!recv.gameObject.activeInHierarchy)
            {
                continue;
            }

            Vector2 pos = recv.transform.position;
            float distSq = (pos - origin).sqrMagnitude;
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                targetPos = pos;
                found = true;
            }
        }

        return found;
    }

    /// <summary>
    /// 记录一次猫猫炮命中；达到阈值时回复 1 点生命，满血时转为奖励半张牌大招能量。
    /// </summary>
    public static void RegisterHit(PlayerId playerId)
    {
        Level curLevel = Level.Current;
        if (curLevel != lastLevel)
        {
            HitCounters.Clear();
            lastLevel = curLevel;
        }

        if (!HitCounters.TryGetValue(playerId, out int count))
        {
            count = 0;
        }

        count++;
        int threshold = ModConfig.KittyHealHitThreshold.Value;
        if (count < threshold)
        {
            HitCounters[playerId] = count;
            return;
        }

        HitCounters[playerId] = 0;
        AbstractPlayerController player = PlayerManager.GetPlayer(playerId);
        if (player == null || player.IsDead || player.stats == null)
        {
            return;
        }

        PlayerStatsManager stats = player.stats;
        if (stats.Health < stats.HealthMax)
        {
            stats.SetHealth(stats.Health + 1);
            KittyHeartFx.SpawnBurst(player.transform.position + new Vector3(0f, 65f, 0f), 4);
            KittyShockwaveFx.Spawn(player.center, new Color(1f, 0.55f, 0.78f, 0.85f), 0.35f, 2.0f, 0.35f);
            Plugin.Log?.LogInfo($"KittyWeapon heal triggered for {playerId}: HP {stats.Health}/{stats.HealthMax}");
        }
        else if (stats.CanGainSuperMeter && SetSuperMeterMethod != null && OnSuperChangedMethod != null)
        {
            float nextMeter = Mathf.Clamp(stats.SuperMeter + 5f, 0f, stats.SuperMeterMax);
            SetSuperMeterMethod.Invoke(stats, new object[] { nextMeter });
            OnSuperChangedMethod.Invoke(stats, new object[] { true });
            KittyHeartFx.SpawnBurst(player.transform.position + new Vector3(0f, 65f, 0f), 2);
        }
    }

    /// <summary>
    /// 禁用子弹及子节点上的 Animator，避免每帧动画把自定义猫猫 Sprite 覆盖回原版豌豆。
    /// 注意：禁用 Animator 后原版 Die() 的 AnimationEvent 不再触发，必须在行为脚本订阅 OnDie 手动销毁。
    /// </summary>
    public static SpriteRenderer ApplySpriteAndFreezeAnimator(GameObject projObj, Sprite sprite, int sortingOrderOffset)
    {
        Animator[] animators = projObj.GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < animators.Length; i++)
        {
            if (animators[i] != null)
            {
                animators[i].enabled = false;
            }
        }

        SpriteRenderer[] renderers = projObj.GetComponentsInChildren<SpriteRenderer>(true);
        if (renderers == null || renderers.Length == 0 || sprite == null)
        {
            return null;
        }

        // 只保留主渲染器显示自定义贴图，其余子层隐藏以免叠出原版蓝色拖尾。
        renderers[0].sprite = sprite;
        renderers[0].color = Color.white;
        renderers[0].enabled = true;
        renderers[0].sortingOrder += sortingOrderOffset;

        for (int i = 1; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                renderers[i].enabled = false;
            }
        }

        return renderers[0];
    }

    /// <summary>
    /// 适度放大子弹碰撞半径以匹配大号可爱的猫猫头视觉轮廓。
    /// </summary>
    public static void ScaleCollider(GameObject projObj, float factor)
    {
        CircleCollider2D circle = projObj.GetComponent<CircleCollider2D>();
        if (circle != null)
        {
            circle.radius *= factor;
            return;
        }

        BoxCollider2D box = projObj.GetComponent<BoxCollider2D>();
        if (box != null)
        {
            box.size *= factor;
        }
    }
}

/// <summary>
/// 命中与召唤时的复古小爱心特效，自动上浮、弹跳缩放并淡出销毁。
/// </summary>
internal class KittyHeartFx : MonoBehaviour
{
    private float lifeDuration = 0.55f;
    private float elapsed;
    private float baseScale = 1f;
    private Vector3 velocity;
    private SpriteRenderer sr;

    public static void Spawn(Vector3 worldPos, Vector3 initVel, float scale = 1f, float duration = 0.55f, Color? tint = null)
    {
        Sprite heartSprite = KittyAssets.KittyHeart;
        if (heartSprite == null)
        {
            return;
        }

        var go = new GameObject("KittyHeartFx");
        go.transform.position = worldPos;
        go.transform.localScale = new Vector3(scale, scale, 1f);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = heartSprite;
        renderer.color = tint ?? Color.white;
        renderer.sortingOrder = 1005;

        var fx = go.AddComponent<KittyHeartFx>();
        fx.sr = renderer;
        fx.velocity = initVel;
        fx.baseScale = scale;
        fx.lifeDuration = duration;
    }

    public static void SpawnBurst(Vector3 center, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(35f, 145f) * Mathf.Deg2Rad;
            float speed = Random.Range(110f, 220f);
            var vel = new Vector3(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed, 0f);
            Spawn(center + new Vector3(Random.Range(-14f, 14f), Random.Range(-10f, 10f), 0f), vel, Random.Range(0.8f, 1.15f));
        }
    }

    /// <summary>
    /// 360 度均匀放射爱心环，用于 EX 召唤瞬间与黄金猫猫命中爆发。
    /// </summary>
    public static void SpawnRing(Vector3 center, int count, float speed, float scale = 1.0f, float duration = 0.55f, Color? tint = null)
    {
        if (count <= 0)
        {
            return;
        }

        float step = 360f / count;
        float offset = Random.Range(0f, step);
        for (int i = 0; i < count; i++)
        {
            float rad = (offset + i * step) * Mathf.Deg2Rad;
            var vel = new Vector3(Mathf.Cos(rad) * speed, Mathf.Sin(rad) * speed, 0f);
            Spawn(center, vel, scale, duration, tint);
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        elapsed += dt;
        if (elapsed >= lifeDuration)
        {
            Destroy(gameObject);
            return;
        }

        float t = elapsed / lifeDuration;
        transform.position += velocity * dt;
        velocity *= (1f - 2.4f * dt);

        float pop = t < 0.25f
            ? Mathf.Lerp(0.55f, 1.18f, t / 0.25f)
            : Mathf.Lerp(1.18f, 0.72f, (t - 0.25f) / 0.75f);
        float s = baseScale * pop;
        transform.localScale = new Vector3(s, s, 1f);

        if (sr != null)
        {
            Color c = sr.color;
            sr.color = new Color(c.r, c.g, c.b, 1f - t * t);
        }
    }
}

/// <summary>
/// 黄金猫猫头冲刺残影，快速渐隐缩小形成高速拖尾。
/// </summary>
internal class KittyAfterimageFx : MonoBehaviour
{
    private const float LifeDuration = 0.22f;

    private float elapsed;
    private Vector3 startScale;
    private Color startColor;
    private SpriteRenderer sr;

    public static void Spawn(Sprite sprite, Vector3 pos, float rotZ, Vector3 scale, int sortingOrder)
    {
        if (sprite == null)
        {
            return;
        }

        var go = new GameObject("KittyAfterimageFx");
        go.transform.position = pos;
        go.transform.eulerAngles = new Vector3(0f, 0f, rotZ);
        go.transform.localScale = scale;

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        var tint = new Color(1f, 0.88f, 0.35f, 0.58f);
        renderer.color = tint;
        renderer.sortingOrder = sortingOrder - 1;

        var fx = go.AddComponent<KittyAfterimageFx>();
        fx.sr = renderer;
        fx.startScale = scale;
        fx.startColor = tint;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= LifeDuration)
        {
            Destroy(gameObject);
            return;
        }

        float t = elapsed / LifeDuration;
        transform.localScale = Vector3.Lerp(startScale, startScale * 0.55f, t);
        if (sr != null)
        {
            sr.color = new Color(startColor.r, startColor.g, startColor.b, startColor.a * (1f - t));
        }
    }
}

/// <summary>
/// 360 度扩散光环冲击波，用程序生成的抗锯齿圆环贴图渲染，无需外部素材。
/// </summary>
internal class KittyShockwaveFx : MonoBehaviour
{
    private static Sprite cachedRingSprite;

    private float elapsed;
    private float duration;
    private float startScale;
    private float endScale;
    private Color baseColor;
    private SpriteRenderer sr;

    public static void Spawn(Vector3 center, Color color, float fromScale, float toScale, float lifeSeconds = 0.32f)
    {
        EnsureRingSprite();
        var go = new GameObject("KittyShockwaveFx");
        go.transform.position = center;
        go.transform.localScale = new Vector3(fromScale, fromScale, 1f);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = cachedRingSprite;
        renderer.color = color;
        renderer.sortingOrder = 1002;

        var fx = go.AddComponent<KittyShockwaveFx>();
        fx.sr = renderer;
        fx.baseColor = color;
        fx.startScale = fromScale;
        fx.endScale = toScale;
        fx.duration = lifeSeconds;
    }

    private static void EnsureRingSprite()
    {
        if (cachedRingSprite != null)
        {
            return;
        }

        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = (size - 1) * 0.5f;
        float outerR = half - 2f;
        float innerR = outerR - 12f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - half;
                float dy = y - half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = 0f;
                if (dist >= innerR && dist <= outerR)
                {
                    float norm = (dist - innerR) / (outerR - innerR);
                    // 中间实、两侧羽化，形成柔和复古光环。
                    alpha = Mathf.Sin(norm * Mathf.PI);
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        cachedRingSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 1.0f);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= duration)
        {
            Destroy(gameObject);
            return;
        }

        float t = elapsed / duration;
        float eased = 1f - (1f - t) * (1f - t);
        float s = Mathf.Lerp(startScale, endScale, eased);
        transform.localScale = new Vector3(s, s, 1f);

        if (sr != null)
        {
            sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - t));
        }
    }
}

/// <summary>
/// 猫猫炮普攻行为：轻度追踪微调、弹性呼吸感、命中敌人即消失并立即销毁（不依赖被禁用的 Animator）。
/// </summary>
internal class KittyBasicBehaviour : MonoBehaviour
{
    private const float HomingRange = 1100f;

    private BasicProjectile proj;
    private PlayerId ownerId;
    private Vector3 baseScale = Vector3.one;
    private float age;
    private bool subscribed;
    private bool cleanupDone;

    public void Init(BasicProjectile projectile, Sprite sprite, PlayerId playerId)
    {
        proj = projectile;
        ownerId = playerId;
        baseScale = transform.localScale;

        KittyCombatUtils.ApplySpriteAndFreezeAnimator(gameObject, sprite, 2);
        KittyCombatUtils.ScaleCollider(gameObject, 1.35f);

        if (!subscribed)
        {
            proj.OnDealDamageEvent += OnHit;
            proj.OnDie += OnProjectileDie;
            subscribed = true;
        }
    }

    private void FixedUpdate()
    {
        if (proj == null || proj.dead || cleanupDone)
        {
            return;
        }

        float dt = CupheadTime.FixedDelta;
        age += dt;

        // 轻微呼吸弹性缩放，只改视觉尺寸不影响 BasicProjectile 的 right 飞行向量。
        float pulse = 1f + Mathf.Sin(age * 16f) * 0.06f;
        transform.localScale = baseScale * pulse;

        float turnSpeed = ModConfig.KittyTurnSpeed.Value;
        if (turnSpeed <= 0.1f)
        {
            return;
        }

        Vector2 myPos = transform.position;
        if (!KittyCombatUtils.TryFindNearestEnemy(myPos, HomingRange, out Vector2 enemyPos))
        {
            return;
        }

        Vector2 toEnemy = enemyPos - myPos;
        if (toEnemy.sqrMagnitude < 4f)
        {
            return;
        }

        float targetAngle = Mathf.Atan2(toEnemy.y, toEnemy.x) * Mathf.Rad2Deg;
        float curAngle = transform.eulerAngles.z;
        float maxStep = turnSpeed * dt;
        float nextAngle = Mathf.MoveTowardsAngle(curAngle, targetAngle, maxStep);
        transform.eulerAngles = new Vector3(0f, 0f, nextAngle);
    }

    private void OnHit(float damage, DamageReceiver receiver, DamageDealer dealer)
    {
        if (cleanupDone || receiver == null || receiver.type != DamageReceiver.Type.Enemy)
        {
            return;
        }

        cleanupDone = true;
        KittyCombatUtils.RegisterHit(ownerId);
        KittyHeartFx.SpawnBurst(transform.position, 2);
        Destroy(gameObject);
    }

    /// <summary>
    /// 兜底处理撞墙/地面/边界/敌人触发 Die() 后的销毁，修复因禁用 Animator 导致子弹卡死不消失的 Bug。
    /// </summary>
    private void OnProjectileDie(AbstractProjectile deadProj)
    {
        if (cleanupDone)
        {
            return;
        }

        cleanupDone = true;
        KittyHeartFx.Spawn(
            transform.position,
            new Vector3(Random.Range(-55f, 55f), Random.Range(75f, 130f), 0f),
            0.8f,
            0.4f);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (proj != null && subscribed)
        {
            proj.OnDealDamageEvent -= OnHit;
            proj.OnDie -= OnProjectileDie;
            subscribed = false;
        }
    }
}

/// <summary>
/// 升级版 EX 黄金猫猫浮游炮：8 只弹性登场、扩张加速公转、错峰冲刺拖金色残影并爆炸出 360° 爱心与冲击波。
/// </summary>
internal class KittyExDroneBehaviour : MonoBehaviour
{
    private const float OrbitRadiusStart = 38f;
    private const float OrbitRadiusMax = 112f;
    private const float OrbitAngularSpeedStart = 360f;
    private const float OrbitAngularSpeedEnd = 680f;
    private const float DashSpeed = 1420f;
    private const float DashTurnSpeed = 620f;
    private const float AfterimageInterval = 0.035f;
    private const float TrailHeartInterval = 0.07f;
    private const float MaxLifeSeconds = 6.0f;

    private BasicProjectile proj;
    private AbstractPlayerController owner;
    private SpriteRenderer mainRenderer;
    private Sprite droneSprite;
    private float angleDeg;
    private float launchDelay;
    private float timer;
    private float afterimageTimer;
    private float heartTrailTimer;
    private bool dashing;
    private bool subscribed;
    private bool cleanupDone;

    public void Init(BasicProjectile projectile, AbstractPlayerController player, float initialAngleDeg, float delay, Sprite sprite)
    {
        proj = projectile;
        owner = player;
        angleDeg = initialAngleDeg;
        launchDelay = delay;
        droneSprite = sprite;

        mainRenderer = KittyCombatUtils.ApplySpriteAndFreezeAnimator(gameObject, sprite, 12);
        KittyCombatUtils.ScaleCollider(gameObject, 1.85f);

        // 公转期间速度归零，完全由轨道公式控制位置。
        proj.Speed = 0f;
        proj.DamageSource = DamageDealer.DamageSource.Ex;
        proj.DamagesType.PlayerProjectileDefault();
        proj.CollisionDeath.None();

        transform.localScale = new Vector3(0.25f, 0.25f, 1f);

        if (!subscribed)
        {
            proj.OnDealDamageEvent += OnHit;
            proj.OnDie += OnProjectileDie;
            subscribed = true;
        }

        UpdateOrbitPosition(0f);
    }

    private void FixedUpdate()
    {
        if (proj == null || proj.dead || cleanupDone)
        {
            return;
        }

        float dt = CupheadTime.FixedDelta;
        timer += dt;
        if (timer >= MaxLifeSeconds)
        {
            cleanupDone = true;
            Destroy(gameObject);
            return;
        }

        if (!dashing)
        {
            float progress = Mathf.Clamp01(timer / launchDelay);
            float angSpeed = Mathf.Lerp(OrbitAngularSpeedStart, OrbitAngularSpeedEnd, progress);
            angleDeg += angSpeed * dt;
            UpdateOrbitPosition(progress);

            if (timer >= launchDelay)
            {
                dashing = true;
                proj.Speed = DashSpeed;
                transform.localScale = new Vector3(1.18f, 1.18f, 1f);
                if (mainRenderer != null)
                {
                    mainRenderer.color = Color.white;
                }
                KittyShockwaveFx.Spawn(transform.position, new Color(1f, 0.88f, 0.35f, 0.75f), 0.2f, 0.9f, 0.22f);
                AimImmediately();
            }
            return;
        }

        // 冲刺期间留下金色残影与星尘小爱心尾迹。
        afterimageTimer += dt;
        if (afterimageTimer >= AfterimageInterval)
        {
            afterimageTimer = 0f;
            int order = mainRenderer != null ? mainRenderer.sortingOrder : 12;
            KittyAfterimageFx.Spawn(droneSprite, transform.position, transform.eulerAngles.z, transform.localScale, order);
        }

        heartTrailTimer += dt;
        if (heartTrailTimer >= TrailHeartInterval)
        {
            heartTrailTimer = 0f;
            KittyHeartFx.Spawn(
                transform.position,
                new Vector3(Random.Range(-45f, 45f), Random.Range(-45f, 45f), 0f),
                0.55f,
                0.32f,
                new Color(1f, 0.85f, 0.45f, 0.9f));
        }

        Vector2 myPos = transform.position;
        if (KittyCombatUtils.TryFindNearestEnemy(myPos, 1800f, out Vector2 enemyPos))
        {
            Vector2 dir = enemyPos - myPos;
            if (dir.sqrMagnitude > 4f)
            {
                float targetAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                float curAngle = transform.eulerAngles.z;
                float nextAngle = Mathf.MoveTowardsAngle(curAngle, targetAngle, DashTurnSpeed * dt);
                transform.eulerAngles = new Vector3(0f, 0f, nextAngle);
            }
        }
    }

    private void UpdateOrbitPosition(float progress)
    {
        if (owner == null)
        {
            return;
        }

        float rad = angleDeg * Mathf.Deg2Rad;
        float radius = Mathf.Lerp(OrbitRadiusStart, OrbitRadiusMax, 1f - (1f - progress) * (1f - progress));
        Vector3 center = owner.center;
        transform.position = center + new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius, 0f);
        transform.eulerAngles = new Vector3(0f, 0f, angleDeg + 90f);

        // 弹性登场：0.25 -> 1.32 -> 1.05
        float popScale = progress < 0.35f
            ? Mathf.Lerp(0.25f, 1.32f, progress / 0.35f)
            : Mathf.Lerp(1.32f, 1.05f, (progress - 0.35f) / 0.65f);
        transform.localScale = new Vector3(popScale, popScale, 1f);

        if (mainRenderer != null)
        {
            float glow = 0.5f + 0.5f * Mathf.Sin(timer * 24f);
            mainRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.95f, 0.55f, 1f), glow);
        }
    }

    private void AimImmediately()
    {
        Vector2 myPos = transform.position;
        if (KittyCombatUtils.TryFindNearestEnemy(myPos, 1800f, out Vector2 enemyPos))
        {
            Vector2 dir = enemyPos - myPos;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            transform.eulerAngles = new Vector3(0f, 0f, angle);
        }
    }

    private void OnHit(float damage, DamageReceiver receiver, DamageDealer dealer)
    {
        if (cleanupDone || !dashing || receiver == null || receiver.type != DamageReceiver.Type.Enemy)
        {
            return;
        }

        cleanupDone = true;
        SpawnImpactBurst();
        Destroy(gameObject);
    }

    private void OnProjectileDie(AbstractProjectile deadProj)
    {
        if (cleanupDone)
        {
            return;
        }

        cleanupDone = true;
        Destroy(gameObject);
    }

    private void SpawnImpactBurst()
    {
        Vector3 pos = transform.position;
        KittyHeartFx.SpawnRing(pos, 6, 210f, 0.95f, 0.52f);
        KittyShockwaveFx.Spawn(pos, new Color(1f, 0.85f, 0.30f, 0.95f), 0.25f, 1.85f, 0.3f);
        KittyShockwaveFx.Spawn(pos, new Color(1f, 0.55f, 0.78f, 0.75f), 0.15f, 1.25f, 0.24f);
        CupheadLevelCamera.Current?.Shake(3.5f, 0.12f);
    }

    private void OnDestroy()
    {
        if (proj != null && subscribed)
        {
            proj.OnDealDamageEvent -= OnHit;
            proj.OnDie -= OnProjectileDie;
            subscribed = false;
        }
    }
}
