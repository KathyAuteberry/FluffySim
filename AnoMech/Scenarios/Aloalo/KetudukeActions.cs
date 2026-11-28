using System;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Aloalo.AloaloConstants;

namespace AnoMech.Scenarios.Aloalo;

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
}
