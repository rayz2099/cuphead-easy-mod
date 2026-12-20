using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 编译期最小存根，仅供无游戏目录的 CI 构建使用；所有签名严格对齐 Cuphead Assembly-CSharp.dll，
/// 运行时由游戏本体提供真实实现（绝不打包进发布产物）。
/// </summary>
public abstract class AbstractMonoBehaviour : MonoBehaviour
{
}

public abstract class AbstractPausableComponent : AbstractMonoBehaviour
{
}

public abstract class AbstractCollidableObject : AbstractPausableComponent
{
}

public abstract class AbstractCupheadGameCamera : AbstractMonoBehaviour
{
    public void Shake(float amount, float time, bool bypassEvent = false) => throw null;
}

public class CupheadLevelCamera : AbstractCupheadGameCamera
{
    public static CupheadLevelCamera Current { get; private set; }
}

public enum PlayerId
{
    PlayerOne = 0,
    PlayerTwo = 1,
    Any = 2147483646,
    None = int.MaxValue
}

public enum Weapon
{
    level_weapon_peashot = 1456773641,
    None = int.MaxValue
}

public enum CupheadButton
{
    MoveHorizontal = 0,
    MoveVertical = 1,
    Jump = 2,
    Shoot = 3,
    Super = 4,
    SwitchWeapon = 5,
    Lock = 6,
    Dash = 7,
    Pause = 8,
    NextPage = 11,
    PreviousPage = 12,
    Accept = 13,
    Cancel = 14,
    EquipMenu = 15,
    MenuUp = 16,
    MenuLeft = 18,
    MenuDown = 19,
    MenuRight = 20,
    Debug = 21,
    MenuHorizontal = 22,
    MenuVertical = 23,
    Swap = 26,
    None = 100000
}

public static class CupheadTime
{
    public class DeltaObject
    {
        public static implicit operator float(DeltaObject d) => throw null;
    }

    public static DeltaObject Delta => throw null;
    public static float FixedDelta => throw null;
    public static bool IsPaused() => throw null;
}

public static class AudioManager
{
    public static void Play(string key) => throw null;
    public static void Stop(string key) => throw null;
}

public class MeterScoreTracker
{
    public enum Type
    {
        Super,
        Ex
    }

    public MeterScoreTracker(Type type) => throw null;
    public void Add(DamageDealer damageDealer) => throw null;
}

public class DamageReceiver : AbstractPausableComponent
{
    public enum Type
    {
        Enemy,
        Player,
        Other
    }

    public Type type;
}

public class DamageReceiverChild : AbstractMonoBehaviour
{
    public DamageReceiver Receiver => throw null;
}

public class PlayerDamageReceiver : DamageReceiver
{
    public void Invulnerable(float time) => throw null;
}

public class DamageDealer
{
    public enum DamageSource
    {
        Neutral,
        Enemy,
        Ex,
        SmallPlane,
        Super,
        Pit
    }

    public delegate void OnDealDamageHandler(float damage, DamageReceiver receiver, DamageDealer dealer);

    public class DamageTypesManager
    {
        public bool Player;
        public bool Enemies;
        public bool Other;

        public void SetAll(bool b) => throw null;
        public void PlayerProjectileDefault() => throw null;
    }

    public float DamageMultiplier { get; set; }
    public PlayerId PlayerId { get; set; }

    public event OnDealDamageHandler OnDealDamage;

    public DamageDealer(
        float damage,
        float damageRate,
        DamageSource damageSource,
        bool damagesPlayer,
        bool damagesEnemy,
        bool damagesOther) => throw null;

    public float DealDamage(GameObject hit) => throw null;
    public void FixedUpdate() => throw null;
}

public class PlayerStatsManager : AbstractMonoBehaviour
{
    public const int HEALTH_TRUE_MAX = 9;

    public int HealthMax { get; private set; }
    public int Health { get; private set; }
    public float SuperMeterMax { get; private set; }
    public float SuperMeter { get; private set; }
    public bool CanGainSuperMeter => throw null;
    public bool ChaliceShieldOn { get; private set; }

    public void SetHealth(int health) => throw null;
    public void SetInvincible(bool superInvincible) => throw null;
    public void OnSuper() => throw null;
    public void OnSuperEnd() => throw null;
}

public abstract class AbstractPlayerController : AbstractPausableComponent
{
    public PlayerStatsManager stats;
    public PlayerId id { get; private set; }
    public bool IsDead => throw null;
    public virtual Vector3 center => throw null;
}

public class LevelPlayerController : AbstractPlayerController
{
}

public static class PlayerManager
{
    public static float DamageMultiplier => throw null;
    public static AbstractPlayerController GetPlayer(PlayerId id) => throw null;
}

public class Level : AbstractPausableComponent
{
    public class Timeline
    {
        public class Event
        {
            public string name { get; private set; }
            public float percentage { get; private set; }
        }

        public float health;
        public float damage { get; private set; }
        public List<Event> events { get; private set; }
    }

    public static Level Current { get; private set; }
    public bool Started { get; private set; }
    public bool Ending { get; protected set; }
    public Timeline timeline { get; protected set; }
}

public abstract class AbstractProjectile : AbstractCollidableObject
{
    public class CollisionProperties
    {
        public bool Enemies;
        public void None() => throw null;
    }

    public float Damage = 1f;
    public float DamageRate;
    public PlayerId PlayerId = PlayerId.None;
    public DamageDealer.DamageTypesManager DamagesType;
    public CollisionProperties CollisionDeath;

    public bool dead { get; private set; }
    public DamageDealer.DamageSource DamageSource { get; set; }

    public event DamageDealer.OnDealDamageHandler OnDealDamageEvent;
    public event Action<AbstractProjectile> OnDie;
}

public class BasicProjectile : AbstractProjectile
{
    public float Speed;

    public virtual BasicProjectile Create(Vector2 position, float rotation, float speed) => throw null;
}

public class WeaponPeashotExProjectile : AbstractProjectile
{
    public float moveSpeed;
    public float maxDamage;
}

public abstract class AbstractLevelWeapon : AbstractPausableComponent
{
    public Weapon id { get; private set; }
    public virtual void EndBasic() => throw null;
}

public class WeaponPeashot : AbstractLevelWeapon
{
}

public class LevelPlayerWeaponManager : AbstractMonoBehaviour
{
    public AbstractLevelWeapon CurrentWeapon => throw null;
}

public static class WeaponProperties
{
    public static class LevelWeaponPeashot
    {
        public static class Ex
        {
            public static readonly float damage = 8.334f;
        }
    }

    public static class LevelSuperBeam
    {
        public static readonly float damage = 14.5f;
    }
}
