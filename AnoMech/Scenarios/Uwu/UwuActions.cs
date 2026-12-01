using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.UserActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Scenarios.Uwu;

public static class UwuActions
{

    private static readonly AreaSpec SparesGaoled = new() { AdjustTargets = (_, hits) =>
        hits.Where(h => !h.HasStatus(StatusId.Fetters)).ToList() };

    // TODO: find proper delay and knockbackId; a push until the row is known
    private static readonly IEnemyActionEffect LandslideKnockback = Push(distance: 30, speed: 50, pushDelay: 0.7f);

    // -- Shared --
    public static readonly EnemyAction FeatherRain = new(ActionId.FeatherRain)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.72f },
    };

    public static readonly EnemyAction EruptionPuddle = new(ActionId.EruptionPuddle)
    {
        Cast = new() { AnimationLock = 0.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.96f }, // TODO: verify with replay
    };

    public static readonly EnemyAction LandslideLine = Landslide(ActionId.LandslideLine, 2.1f);
    public static readonly EnemyAction LandslideAwaken = Landslide(ActionId.LandslideAwaken, 1.1f);
    public static readonly EnemyAction LandslideLineUltima = Landslide(ActionId.LandslideLineUltima, 1.1f);

    private static EnemyAction Landslide(uint actionId, float animationLock) => new(actionId)
    {
        Cast = new() { AnimationLock = animationLock },
        // TODO: add damage as well and verify damage delay
        Effects = [LandslideKnockback],
        Timing = new() { DamageDelay = 1.03f }, // TODO: verify with replay
    };

    // -- Ultima --
    public static readonly EnemyAction UltimaAttack = new(ActionId.UltimaAttack)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 1.16f },
    };

    public static readonly EnemyAction ViscousAetheroplasmUltima = new(ActionId.ViscousAetheroplasmUltima) 
    {
       Cast = new() { AnimationLock = 2.1f },
       Effects = [Damage(), ApplyStatus(1532, 10, delayToEffectResult: true)], 
       Timing = new() { DamageDelay = 1.1f },
    };
    
    public static readonly EnemyAction ViscousAetheroplasm = new(ActionId.ViscousAetheroplasmEffect)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [
            Damage(VulnerableTo(StatusId.ViscousVuln), split: Distribution.Stack(8, understacked: TankBuster.MinMit(1f))),
            ApplyStatus(StatusId.ViscousVuln, 1f),
        ],
        Timing = new() { DamageDelay = 0.6f },
    };
        
    public static readonly EnemyAction CeruleumVent = new(ActionId.CeruleumVent)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.6f }, // TODO: verify with replay
    };

    public static readonly EnemyAction RadiantPlumePuddle = new(ActionId.RadiantPlumePuddle)
    {
        Cast = new() { AnimationLock = 0.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.86f }, // TODO: verify with replay
    };

    public static readonly EnemyAction HomingLasers = new(ActionId.HomingLasers)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(TankBuster)],
        Timing = new() { DamageDelay = 2.92f },
    };

    // TODO: real tank-purge damage
    public static readonly EnemyAction TankPurge = Raidwide(ActionId.TankPurge, 2.1f, 1.12f);

    public static readonly EnemyAction LightPillarCircle = new(ActionId.LightPillarCircle)
    {
        Cast = new() { AnimationLock = 0.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.9f }, // TODO: verify with replay
    };

    public static readonly EnemyAction AetherochemicalLaserCenter = AetherochemicalLaser(ActionId.AetherochemicalLaserCenter, 0f);
    public static readonly EnemyAction AetherochemicalLaserRight = AetherochemicalLaser(ActionId.AetherochemicalLaserRight, -45f);
    public static readonly EnemyAction AetherochemicalLaserLeft = AetherochemicalLaser(ActionId.AetherochemicalLaserLeft, 45f);

    public static EnemyAction AetherochemicalLaserById(uint actionId) => actionId switch
    {
        ActionId.AetherochemicalLaserRight => AetherochemicalLaserRight,
        ActionId.AetherochemicalLaserLeft => AetherochemicalLaserLeft,
        _ => AetherochemicalLaserCenter,
    };

    private static EnemyAction AetherochemicalLaser(uint actionId, float rotationDegrees) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f, Rotation = float.DegreesToRadians(rotationDegrees) },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.8f }, // TODO: verify with replay
    };

    // -- Garuda --
    public static readonly EnemyAction WickedWheelAwaken = new(ActionId.WickedWheelAwaken)
    {
        Cast = new() { AnimationLock = 2.8f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 1.31f }, // TODO: verify with replay
    };

    // The donut's inner radius is Wicked Wheel's reach.
    public static readonly EnemyAction WickedTornado = new(ActionId.WickedTornado)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { Size = 8.7f }, 
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.5f }, // TODO: verify with replay
    };

    public static readonly EnemyAction WickedWheel = new(ActionId.WickedWheel)
    {
        Cast = new() { AnimationLock = 2.8f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 1.37f }, // TODO: verify with replay
    };

    public static readonly EnemyAction MistralShriek = Raidwide(ActionId.MistralShriek, 2.3f, damage: 1.23f);

    public static readonly EnemyAction MistralSong = new(ActionId.MistralSong)
    {
        Cast = new() { AnimationLock = 1.8f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.6f }, // TODO: verify with replay
    };
    public static readonly EnemyAction MistralSongSuparnaChirada = new(ActionId.MistralSongSuparnaChirada)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { CastTypeOverride = CastType.Cone2 },
        Effects = [
            Damage(split: Distribution.WildCharge(front: 1, frontHit: new Hit(VulnerableTo(StatusId.MistralSongVuln), TankBuster))),
            OnFront(1, ApplyStatus(StatusId.MistralSongVuln, 1f)),
        ],
        Timing = new() { DamageDelay = 0.4f },
    };
    public static readonly EnemyAction GreatWhirlwind = new(ActionId.GreatWhirlwind)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.6f }, // TODO: verify with replay
    };
    public static readonly EnemyAction Mesohigh = new(ActionId.Mesohigh)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [
            Damage(ProtectedBy(StatusId.ThermalLow), Lethal),
        ],
        Timing = new() { DamageDelay = 0.99f },
    };

    public static EnemyAction SuperCyclone(int thermalLowStacks) => thermalLowStacks switch
    {
        1 => SuperCyclone1,
        2 => SuperCyclone2,
        _ => SuperCyclone3,
    };

    private static readonly IEnemyActionEffect SuperCycloneRazorPlumeKnockback =
        OnNpcs(BNpcBaseId.RazorPlume, Knockback(KnockbackId.SuperCyclone, knockbackDelay: 0.6f));

    private static readonly EnemyAction SuperCyclone1 = new(ActionId.SuperCyclone1)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(), SuperCycloneRazorPlumeKnockback],
        Timing = new() { DamageDelay = 0.5f },
    };

    private static readonly EnemyAction SuperCyclone2 = new(ActionId.SuperCyclone2)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [
            Damage(VulnerableTo(StatusId.SuperCycloneVuln)),
            ApplyStatus(StatusId.SuperCycloneVuln, 2f),
            SuperCycloneRazorPlumeKnockback,
        ],
        Timing = new() { DamageDelay = 0.5f }, 
    };

    private static readonly EnemyAction SuperCyclone3 = new(ActionId.SuperCyclone3)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal), SuperCycloneRazorPlumeKnockback],
        Timing = new() { DamageDelay = 0.5f }, 
    };

    public static readonly EnemyAction Featherlance = new(ActionId.Featherlance)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal), DefeatCaster()],
        Timing = new() { DamageDelay = 0.5f }, // TODO: verify with replay
    };

    // -- Ifrit --
    public static readonly EnemyAction CrimsonCyclone = new(ActionId.CrimsonCyclone)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.67f },
    };

    public static readonly EnemyAction CrimsonCycloneAwaken = new(ActionId.CrimsonCycloneAwaken)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.6f },
        DeathExplanation = "Awaken",
    };

    // Ultimate Predation's afterburn, which Elemental takes under shields and three party mitigations.
    // Simplified: the mitigation it needs is not checked, so it never kills.
    public static readonly EnemyAction CrimsonCycloneAfterburn = new(ActionId.CrimsonCycloneAwaken)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction FlamingCrush = new(ActionId.FlamingCrush)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [
            Damage(split: Distribution.Stack(6)), 
            ApplyStatus(StatusId.AccursedFlame, 3f)
        ],
        Timing = new() { DamageDelay = 0.93f },
    };

    // -- Titan --
    public static readonly EnemyAction Tumult = Raidwide(ActionId.Tumult, 1.1f, damage: 0.9f);

    // Cancelled before it goes off: the sim always breaks the gaol in time.
    public static readonly EnemyAction GraniteImpact = new(ActionId.GraniteImpact);

    public static readonly EnemyAction RockThrow = new(ActionId.RockThrow)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
    };

    public static readonly EnemyAction Bury = new(ActionId.Bury)
    {
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.53f }, // TODO: verify with replay
    };

    public static readonly EnemyAction Burst = new(ActionId.Burst)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.46f }, // TODO: verify with replay
    };

    // -- Primal phases --
    // Avoidable hits are Lethal here as a practice signal; retail single hits of Slipstream, Feather
    // Rain, Eruption, Weight of the Land and Landslide take roughly 20-60% of a player's HP.
    public static readonly EnemyAction Slipstream = new(ActionId.Slipstream)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = float.DegreesToRadians(45) },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.6f }, // UNVERIFIED
    };

    public static readonly EnemyAction Downburst = new(ActionId.Downburst)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = float.DegreesToRadians(45) },
        Effects = [Damage(TankBuster)],
        Timing = new() { DamageDelay = 0.6f }, // UNVERIFIED
    };

    // A 150° cone whose nearest target takes the tank hit (Tuufless). BossMod draws it as a 10 y wide
    // wild charge instead.
    public static readonly EnemyAction MistralSongGaruda = MistralSongCone(ActionId.MistralSongGaruda);
    public static readonly EnemyAction MistralSongSister = MistralSongCone(ActionId.MistralSongSuparnaChirada);

    private static EnemyAction MistralSongCone(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 2.1f },
        Area = new() { CastTypeOverride = CastType.Cone2, Size = float.DegreesToRadians(75) },
        Effects = [Damage(split: Distribution.WildCharge(front: 1, frontHit: TankBuster))],
        Timing = new() { DamageDelay = 0.4f },
    };

    public static readonly EnemyAction Cyclone = new(ActionId.Cyclone)
    {
        Cast = new() { AnimationLock = 0.6f },
        Effects = [Damage(TankBuster)],
        Timing = new() { DamageDelay = 0.5f }, // UNVERIFIED
    };

    public static readonly EnemyAction Gigastorm = new(ActionId.Gigastorm)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.5f }, // UNVERIFIED
    };

    public static readonly EnemyAction Friction = new(ActionId.Friction)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.4f }, // UNVERIFIED
    };

    public static readonly EnemyAction AerialBlast = Raidwide(ActionId.AerialBlast, 2.1f, damage: 1.0f);

    public static readonly EnemyAction EyeOfTheStorm = new(ActionId.EyeOfTheStorm)
    {
        Cast = new() { AnimationLock = 0.1f },
        Area = new() { CastTypeOverride = CastType.Donut, Size = 12f },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.6f }, // UNVERIFIED
    };

    public static readonly EnemyAction Hellfire = Raidwide(ActionId.Hellfire, 2.1f, damage: 1.0f);

    // Shields that stop the damage stop the knockback too; the sim only spares Arm's Length and
    // Surecast.
    public static readonly EnemyAction VulcanBurst = new(ActionId.VulcanBurst)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(), Push((_, target) => KnockbackImmunity.Has(target) ? null : 15f, speed: 20)], // UNVERIFIED push speed
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction Incinerate = new(ActionId.Incinerate)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = float.DegreesToRadians(60) },
        Effects = [Damage(TankBuster), ApplyStatus(StatusId.FireResistanceDownII, 5f, delayToEffectResult: true)],
        Timing = new() { DamageDelay = 0.6f }, // UNVERIFIED
    };

    // Annihilation's Mesohigh lands on its holder without Thermal Low and raises a Super Cyclone;
    // UNVERIFIED: anyone standing with the holder is treated as killed.
    public static readonly EnemyAction AnnihilationMesohigh = new(ActionId.Mesohigh)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [OnTarget(Damage()), OnOthers(Damage(Lethal))],
        Timing = new() { DamageDelay = 0.99f },
        DeathExplanation = "stood with the Mesohigh tether holder",
    };

    public static readonly EnemyAction AnnihilationSuperCyclone = SuperCyclone(1);

    // UNVERIFIED: how hard an orb hits; retail only shows who it caught (2, 2, 1, 1 in Elemental).
    public static readonly EnemyAction AetheroplasmBurst = new(ActionId.AetheroplasmBurst)
    {
        Cast = new() { AnimationLock = 0.6f, FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0.5f },
    };

    public static readonly EnemyAction InfernoHowl = new(ActionId.InfernoHowl)
    {
        Cast = new() { AnimationLock = 1.1f },
    };

    public static readonly EnemyAction SearingWind = new(ActionId.SearingWind)
    {
        Cast = new() { AnimationLock = 0.1f },
        Area = new() { CastTypeOverride = CastType.Circle, ExcludeCaster = true },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.5f }, // UNVERIFIED
    };

    public static readonly EnemyAction InfernalSurge = Raidwide(ActionId.InfernalSurge, 0.6f, damage: 0.5f);

    public static readonly EnemyAction GeocrushLanding = new(ActionId.GeocrushLanding)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(split: Distribution.Falloff(lethalWithin: 16f))],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction Geocrush = new(ActionId.Geocrush)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [Damage(split: Distribution.Falloff(lethalWithin: 22f))],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction EarthenFury = Raidwide(ActionId.EarthenFury, 2.1f, damage: 1.0f);

    public static readonly EnemyAction RockBuster = Buster(ActionId.RockBuster);
    public static readonly EnemyAction MountainBuster = Buster(ActionId.MountainBuster);

    // UNVERIFIED cone width: no source states it.
    private static EnemyAction Buster(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = float.DegreesToRadians(45) },
        Effects = [Damage(TankBuster)],
        Timing = new() { DamageDelay = 0.6f },
    };

    public static readonly EnemyAction WeightOfTheLandTitan = new(ActionId.WeightOfTheLandTitan)
    {
        Cast = new() { AnimationLock = 0.6f },
    };

    public static readonly EnemyAction WeightOfTheLand = new(ActionId.WeightOfTheLand)
    {
        Cast = new() { AnimationLock = 0.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.5f }, // UNVERIFIED
    };

    public static readonly EnemyAction Upheaval = new(ActionId.Upheaval)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(), Push(distance: 24, speed: 24), ApplyStatus(StatusId.Stun, 2f)], // UNVERIFIED push speed
        Timing = new() { DamageDelay = 0.6f },
    };

    // Breaks the gaols it catches instead of hurting their prisoners.
    public static readonly EnemyAction BurstSparesGaoled = Burst with { Area = SparesGaoled };

    public static readonly EnemyAction Freefire = new(ActionId.Freefire)
    {
        Cast = new() { AnimationLock = 0.1f },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.5f }, // UNVERIFIED
    };

    // Cancelled before it goes off: the gaols always break in time.
    public static readonly EnemyAction GraniteImpactLong = new(ActionId.GraniteImpactLong);

    public static readonly EnemyAction LandslideBossLethal = LandslideLethal(ActionId.LandslideBoss);
    public static readonly EnemyAction LandslideHelperLethal = LandslideLethal(ActionId.LandslideLine);
    public static readonly EnemyAction LandslideBossAwakenedLethal = LandslideLethal(ActionId.LandslideTitan);
    public static readonly EnemyAction LandslideAwakenedLethal = LandslideLethal(ActionId.LandslideAwaken);

    private static EnemyAction LandslideLethal(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Area = SparesGaoled,
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0.5f }, // UNVERIFIED
    };

    private static EnemyAction Raidwide(uint actionId, float animationLock, float damage) => new(actionId)
    {
        Cast = new() { AnimationLock = animationLock },
        Effects = [Damage()],
        Timing = new() { DamageDelay = damage },
    };
}
