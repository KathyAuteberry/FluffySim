using System;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;

namespace AnoMech.Scenarios.FruNative;

public static class FruActions
{
    // Shown only: the actions that give it kill whoever takes a second hit by their own rules.
    public static IEnemyActionEffect MagicVulnerabilityUp(float seconds) => ApplyStatus(FruConstants.StatusId.MagicVulnerabilityUp, seconds);

    public static readonly EnemyAction LightRampant = new(FruConstants.ActionId.LightRampant)
    {
        Effects = [Damage()],
    };
    public static readonly EnemyAction LuminousHammer = new(FruConstants.ActionId.LuminousHammer)
    {
        Effects = [OnTarget(Damage()), OnOthers(Damage(Severity.Lethal)), MagicVulnerabilityUp(1f)],
        Timing = new() { ImpactDelay = 0f },
    };
    public static readonly EnemyAction Burst = new(FruConstants.ActionId.Burst)
    {
        Effects = [Damage(Severity.Lethal)],
        Timing = new() { ImpactDelay = 0f },
    };
    public static readonly EnemyAction BanishSpread = new(FruConstants.ActionId.BanishSpreadHit)
    {
        Effects = [OnTarget(Damage()), OnOthers(Damage(Severity.Lethal)), MagicVulnerabilityUp(2f)],
        Timing = new() { ImpactDelay = 0f },
    };
    public static readonly EnemyAction BanishPairs = new(FruConstants.ActionId.BanishPairsHit)
    {
        Effects = [Damage(split: Distribution.Stack(2)), MagicVulnerabilityUp(2f)],
        Timing = new() { ImpactDelay = 0f },
    };
    public static readonly EnemyAction HouseOfLight = new(FruConstants.ActionId.HouseOfLightHit)
    {
        Area = new() { Size = global::AnoMech.Scenarios.FruNative.LightRampant.FruLightRampantRules.HouseOfLightHalfAngle },
        Effects = [OnTarget(Damage()), OnOthers(Damage(Severity.Lethal)), MagicVulnerabilityUp(2f)],
        Timing = new() { ImpactDelay = 0f },
    };

    // 225°: the whole half on the wing's side plus 45° past the facing.
    public static readonly EnemyAction WingsCleaveLight = Fru.FruActions.WingsCleaveLight with
    {
        Cast = new() { AnimationLock = 3.6f, Rotation = 3f * MathF.PI / 8f },
        Area = new() { Size = 5f * MathF.PI / 8f },
    };

    public static readonly EnemyAction WingsCleaveDark = Fru.FruActions.WingsCleaveDark with
    {
        Cast = new() { AnimationLock = 3.6f, Rotation = -3f * MathF.PI / 8f },
        Area = new() { Size = 5f * MathF.PI / 8f },
    };
}
