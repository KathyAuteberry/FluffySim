using System;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative;

public static class KetudukeActions
{
    private static readonly VulnSpec MagicallyVulnerable = VulnerableTo(StatusId.MagicVulnerabilityUp);

    public static readonly EnemyAction TidalRoar = new(ActionId.TidalRoar) { Cast = new() { FaceTarget = false } };

    public static readonly EnemyAction TidalRoarHit = new(ActionId.TidalRoarHit)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(), ApplyStatus(StatusId.Dropsy, 12f)],
        Timing = new() { DamageDelay = 0f },
    };

    public static readonly EnemyAction SpringCrystals = new(ActionId.SpringCrystals) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction CrystalAppear = new(ActionId.SpringCrystalRectAppear) { Cast = new() { FaceTarget = false } };

    public static readonly EnemyAction BubbleNet = new(ActionId.BubbleNet) { Cast = new() { FaceTarget = false } };

    public static readonly EnemyAction BubbleNetHit = new(ActionId.BubbleNetHit)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage()],
    };

    public static readonly EnemyAction Hydrobullet = new(ActionId.Hydrobullet) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction Hydrofall = new(ActionId.Hydrofall) { Cast = new() { FaceTarget = false } };

    public static readonly EnemyAction HydrobulletHit = new(ActionId.HydrobulletHit)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(MagicallyVulnerable), ApplyStatus(StatusId.MagicVulnerabilityUp, 1.38f)],
        Timing = new() { DamageDelay = 0f },
        DeathExplanation = "caught in two Hydrobullet spreads",
    };

    public static readonly EnemyAction HydrofallHit = new(ActionId.HydrofallHit)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(MagicallyVulnerable, split: Stack(2)), ApplyStatus(StatusId.MagicVulnerabilityUp, 1.38f)],
        Timing = new() { DamageDelay = 0f },
        DeathExplanation = "a Hydrofall stack was not shared by two, or two stacks overlapped",
    };

    public static readonly EnemyAction FlukeGale = new(ActionId.FlukeGale) { Cast = new() { FaceTarget = false } };

    // The rect's knockback runs along the caster's facing, which a Knockback effect (away from the
    // caster) would bend, so the scenario pushes along the facing itself.
    public static EnemyAction FlukeGaleSquare(uint actionId, Action<EnemyActionContext> push) => new(actionId)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Resolve(push)],
        Timing = new() { DamageDelay = 0f },
    };

    public static readonly EnemyAction Saturate = new(ActionId.SaturateRect)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0f },
        DeathExplanation = "in a spring crystal's line",
    };

    public static readonly EnemyAction HydrofallSecond = new(ActionId.HydrofallSecond) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction BlowingBubbles = new(ActionId.BlowingBubbles) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction Hydrobomb = new(ActionId.Hydrobomb) { Cast = new() { FaceTarget = false } };

    // UNVERIFIED: the damage and vulnerability; no retail player stood in one. Puddles land 2 s apart,
    // so here a second one in a row kills.
    public static readonly EnemyAction HydrobombPuddle = new(ActionId.HydrobombPuddle)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(MagicallyVulnerable), ApplyStatus(StatusId.MagicVulnerabilityUp, 2.96f)],
        Timing = new() { DamageDelay = 0f },
        DeathExplanation = "in a Hydrobomb puddle while still vulnerable",
    };

    public static readonly EnemyAction StrewnBubbles = new(ActionId.StrewnBubbles) { Cast = new() { FaceTarget = false } };

    public static readonly EnemyAction SphereShatter = new(ActionId.SphereShatter)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0f },
        DeathExplanation = "in a line of strewn bubbles",
    };

    private const float TideHole = 8f;

    // UNVERIFIED: that the tides kill; nobody was caught by one in retail.
    public static readonly EnemyAction RecedingTwintides = new(ActionId.RecedingTwintides)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(Lethal)],
        DeathExplanation = "inside Receding Twintides",
    };

    public static readonly EnemyAction EncroachingTwintides = new(ActionId.EncroachingTwintides)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { Size = TideHole },
        Effects = [Damage(Lethal)],
        DeathExplanation = "outside Encroaching Twintides' safe centre",
    };

    public static readonly EnemyAction FarTide = new(ActionId.FarTide)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { Size = TideHole },
        Effects = [Damage(Lethal)],
        DeathExplanation = "outside Far Tide's safe centre",
    };

    public static readonly EnemyAction NearTide = new(ActionId.NearTide)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(Lethal)],
        DeathExplanation = "inside Near Tide",
    };

    public static readonly EnemyAction Roar = new(ActionId.Roar) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction BubbleNetSecond = new(ActionId.BubbleNetSecond) { Cast = new() { FaceTarget = false } };

    public static readonly EnemyAction BubbleNetSecondHit = new(ActionId.BubbleNetSecondHit)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage()],
    };

    public static readonly EnemyAction Updraft = new(ActionId.Updraft) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction UpdraftHit = new(ActionId.UpdraftHit) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction HundredLashingsLifted = new(ActionId.HundredLashingsLifted) { Cast = new() { FaceTarget = false } };

    // Each zaratan cleaves the half in front of it, turned to the player closest to it.
    public static EnemyAction HundredLashings(uint actionId) => new(actionId)
    {
        Cast = new() { FaceTarget = true },
        Effects = [OnTarget(Damage()), OnOthers(Damage(Lethal))],
        DeathExplanation = "in a zaratan's Hundred Lashings meant for someone else",
    };

    public static readonly EnemyAction AngrySeas = new(ActionId.AngrySeas) { Cast = new() { FaceTarget = false } };

    // Row 171 pushes 12 y to the side of the caster's line, which a Knockback effect (away from the
    // caster) would bend, so the scenario pushes sideways itself.
    public static EnemyAction AngrySeasHit(Action<EnemyActionContext> push) => new(ActionId.AngrySeasHit)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(), Resolve(push)],
        Timing = new() { DamageDelay = 0f },
    };

    public static readonly EnemyAction CrystalSphereAppear = new(ActionId.SpringCrystalSphereAppear) { Cast = new() { FaceTarget = false } };

    public static readonly EnemyAction SaturateSphere = new(ActionId.SaturateSphere)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0f },
        DeathExplanation = "inside a spring crystal's burst",
    };

    public static readonly EnemyAction FlukeTyphoon = new(ActionId.FlukeTyphoon) { Cast = new() { FaceTarget = false } };

    // The typhoon carries whatever floats 20 y along its facing (BossMod); see FlukeGaleSquare.
    public static EnemyAction FlukeTyphoonHit(Action<EnemyActionContext> push) => new(ActionId.FlukeTyphoonHit)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Resolve(push)],
        Timing = new() { DamageDelay = 0f },
    };

    public static readonly EnemyAction Riptide = new(ActionId.Riptide) { Cast = new() { FaceTarget = false } };

    public static readonly EnemyAction Burst = new(ActionId.Burst)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage()],
        Timing = new() { DamageDelay = 0f },
    };

    public static readonly EnemyAction BigBurst = new(ActionId.BigBurst)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0f },
        DeathExplanation = "a tower went unsoaked",
    };
}
