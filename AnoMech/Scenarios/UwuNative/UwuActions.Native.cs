using System.Linq;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.UserActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Scenarios.Uwu;

// FluffySim Native additions to the upstream type, kept here so the upstream file stays as upstream ships it.
public static partial class UwuActions
{
    // Static initializers of the two UwuActions files run in compile order, which differs between
    // build hosts. Fields here must not read the upstream file's statics during initialization:
    // either define their own, or read them lazily.
    private static readonly AreaSpec SparesGaoledNative = new() { AdjustTargets = Targets.NotHavingStatus(StatusId.Fetters) };

    // Ultimate Predation's afterburn, which Elemental takes under shields and three party mitigations.
    // Simplified: the mitigation it needs is not checked, so it never kills.
    public static readonly EnemyAction CrimsonCycloneAfterburn = new(ActionId.CrimsonCycloneAwaken)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.6f },
    };

    // -- Primal phases --
    // Avoidable hits are Lethal here as a practice signal; retail single hits of Slipstream, Feather
    // Rain, Eruption, Weight of the Land and Landslide take roughly 20-60% of a player's HP.
    public static readonly EnemyAction Slipstream = new(ActionId.Slipstream)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = float.DegreesToRadians(45) },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f }, // UNVERIFIED
    };

    public static readonly EnemyAction Downburst = new(ActionId.Downburst)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = float.DegreesToRadians(45) },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.6f }, // UNVERIFIED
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
        Timing = new() { ImpactDelay = 0.4f },
    };

    public static readonly EnemyAction Cyclone = new(ActionId.Cyclone)
    {
        Cast = new() { AnimationLock = 0.6f },
        Effects = [Damage(TankBuster)],
        Timing = new() { ImpactDelay = 0.5f }, // UNVERIFIED
    };

    public static readonly EnemyAction Gigastorm = new(ActionId.Gigastorm)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.5f }, // UNVERIFIED
    };

    public static readonly EnemyAction Friction = new(ActionId.Friction)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.4f }, // UNVERIFIED
    };

    public static readonly EnemyAction AerialBlast = Raidwide(ActionId.AerialBlast, 2.1f, damage: 1.0f);

    public static readonly EnemyAction EyeOfTheStormNative = new(ActionId.EyeOfTheStorm)
    {
        Cast = new() { AnimationLock = 0.1f },
        Area = new() { CastTypeOverride = CastType.Donut, Size = 12f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.6f }, // UNVERIFIED
    };

    public static readonly EnemyAction Hellfire = Raidwide(ActionId.Hellfire, 2.1f, damage: 1.0f);

    // Shields that stop the damage stop the knockback too; the sim only spares Arm's Length and
    // Surecast.
    public static readonly EnemyAction VulcanBurst = new(ActionId.VulcanBurst)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [Damage(), Push((_, target) => KnockbackImmunity.Has(target) ? null : 15f, speed: 20)], // UNVERIFIED push speed
        Timing = new() { ImpactDelay = 0.6f },
    };

    public static readonly EnemyAction Incinerate = new(ActionId.Incinerate)
    {
        Cast = new() { AnimationLock = 1.1f },
        Area = new() { Size = float.DegreesToRadians(60) },
        Effects = [Damage(TankBuster), ApplyStatus(StatusId.FireResistanceDownII, 5f, atImpact: true)],
        Timing = new() { ImpactDelay = 0.6f }, // UNVERIFIED
    };

    // Annihilation's Mesohigh lands on its holder without Thermal Low and raises a Super Cyclone;
    // UNVERIFIED: anyone standing with the holder is treated as killed.
    public static readonly EnemyAction AnnihilationMesohigh = new(ActionId.Mesohigh)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [OnTarget(Damage()), OnOthers(Damage(Lethal))],
        Timing = new() { ImpactDelay = 0.99f },
        DeathExplanation = "stood with the Mesohigh tether holder",
    };

    public static EnemyAction AnnihilationSuperCyclone => SuperCyclone(1);

    // UNVERIFIED: how hard an orb hits; retail only shows who it caught (2, 2, 1, 1 in Elemental).
    public static readonly EnemyAction AetheroplasmBurst = new(ActionId.AetheroplasmBurst)
    {
        Cast = new() { AnimationLock = 0.6f, FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0.5f },
    };

    public static readonly EnemyAction InfernoHowlNative = new(ActionId.InfernoHowl)
    {
        Cast = new() { AnimationLock = 1.1f },
    };

    public static readonly EnemyAction SearingWindNative = new(ActionId.SearingWind)
    {
        Cast = new() { AnimationLock = 0.1f },
        Area = new() { CastTypeOverride = CastType.Circle, AdjustTargets = Targets.ExceptOnCasterSpot },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.5f }, // UNVERIFIED
    };

    public static readonly EnemyAction InfernalSurge = Raidwide(ActionId.InfernalSurge, 0.6f, damage: 0.5f);

    public static readonly EnemyAction GeocrushLanding = new(ActionId.GeocrushLanding)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(split: Distribution.Falloff(lethalWithin: 16f))],
        Timing = new() { ImpactDelay = 0.6f },
    };

    public static readonly EnemyAction Geocrush = new(ActionId.Geocrush)
    {
        Cast = new() { AnimationLock = 2.1f, FaceTarget = false },
        Effects = [Damage(split: Distribution.Falloff(lethalWithin: 22f))],
        Timing = new() { ImpactDelay = 0.6f },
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
        Timing = new() { ImpactDelay = 0.6f },
    };

    public static readonly EnemyAction WeightOfTheLandTitan = new(ActionId.WeightOfTheLandTitan)
    {
        Cast = new() { AnimationLock = 0.6f },
    };

    public static readonly EnemyAction WeightOfTheLandNative = new(ActionId.WeightOfTheLand)
    {
        Cast = new() { AnimationLock = 0.1f },
        Area = SparesGaoledNative,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.5f }, // UNVERIFIED
    };

    public static readonly EnemyAction UpheavalNative = new(ActionId.Upheaval)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(), Push(distance: 24, speed: 24), ApplyStatus(StatusId.Stun, 2f)], // UNVERIFIED push speed
        Timing = new() { ImpactDelay = 0.6f },
    };

    // Breaks the gaols it catches instead of hurting their prisoners.
    public static EnemyAction BurstSparesGaoled => burstSparesGaoled ??= Burst with { Area = SparesGaoledNative };
    private static EnemyAction? burstSparesGaoled;

    // The hit is decided the moment the boulder lands, about half a second after it appears.
    public static EnemyAction BuryNative => buryNative ??= Bury with { DeathExplanation = "stood where a boulder dropped" };
    private static EnemyAction? buryNative;

    public static readonly EnemyAction FreefireNative = new(ActionId.Freefire)
    {
        Cast = new() { AnimationLock = 0.1f },
        Area = SparesGaoledNative,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.5f }, // UNVERIFIED
    };

    // Cancelled before it goes off: the gaols always break in time.
    public static readonly EnemyAction GraniteImpact = new(ActionId.GraniteImpact);

    public static readonly EnemyAction GraniteImpactLongNative = new(ActionId.GraniteImpactLong);

    public static readonly EnemyAction LandslideBossLethal = LandslideLethal(ActionId.LandslideBoss);
    public static readonly EnemyAction LandslideHelperLethal = LandslideLethal(ActionId.LandslideLine);
    public static readonly EnemyAction LandslideBossAwakenedLethal = LandslideLethal(ActionId.LandslideTitan);
    public static readonly EnemyAction LandslideAwakenedLethal = LandslideLethal(ActionId.LandslideAwaken);

    private static EnemyAction LandslideLethal(uint actionId) => new(actionId)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Area = SparesGaoledNative,
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.5f }, // UNVERIFIED
    };

    // Woken Ifrit's dash in Annihilation leaves it behind.
    public static readonly EnemyAction CrimsonCycloneCross = new(ActionId.CrimsonCycloneAwaken)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0.66f },
        DeathExplanation = "stood in the cross Ifrit's dash leaves",
    };

    // One hit split evenly, about 62,000 before mitigation: five full-health players live through it
    // without any, four only just and only untouched. An invulnerable tank can take it alone.
    public static readonly EnemyAction ViscousAetheroplasmNative = new(ActionId.ViscousAetheroplasmEffect)
    {
        Cast = new() { AnimationLock = 1.1f },
        Effects = [
            Damage(VulnerableTo(StatusId.ViscousVuln), split: Distribution.Stack(5, understacked: TankBuster.MinMit(1f))),
            ApplyStatus(StatusId.ViscousVuln, 1f),
        ],
        Timing = new() { ImpactDelay = 0.6f },
    };

    // -- Primal Roulette --
    public static readonly EnemyAction UltimaRaidwide = new(ActionId.Ultima)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(VulnSpec.None.ProtectedByLevelThree(), Lethal)],
        Timing = new() { ImpactDelay = 1.0f }, // UNVERIFIED
        DeathExplanation = "Ultima hit without a tank limit break 3",
    };

    // Shields that stop the damage stop the knockback too; the sim only spares Arm's Length and
    // Surecast.
    public static readonly EnemyAction AethericBoom = new(ActionId.AethericBoom)
    {
        Cast = new() { AnimationLock = 2.1f },
        Effects = [Damage(), Push((_, target) => KnockbackImmunity.Has(target) ? null : 10f, speed: 20)], // UNVERIFIED push speed
        Timing = new() { ImpactDelay = 1.0f },
    };

    // One hit split between everyone in it: a tank lives through it alone, others need company.
    public static readonly EnemyAction UltimaplasmBurst = new(ActionId.UltimaplasmBurst)
    {
        Cast = new() { AnimationLock = 0.6f, FaceTarget = false },
        Effects = [Damage(split: Distribution.Stack(3, understacked: TankBuster))],
        Timing = new() { ImpactDelay = 0.5f }, // UNVERIFIED
    };

    public static readonly EnemyAction FusionBurst = new(ActionId.FusionBurst)
    {
        Cast = new() { AnimationLock = 1.1f, FaceTarget = false },
        Effects = [Damage(InstantDeath)],
        Timing = new() { ImpactDelay = 0.6f }, // UNVERIFIED
        DeathExplanation = "two tethered orbs met",
    };

    // Thermal Low is consumed by UwuThermalLow's own Cleanse, which counts the stacks first.
    public static EnemyAction MesohighNative => mesohighNative ??= Mesohigh with
    {
        Effects = [Damage(ProtectedBy(StatusId.ThermalLow), Lethal)],
    };
    private static EnemyAction? mesohighNative;
}
