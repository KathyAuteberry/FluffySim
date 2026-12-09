using System;
using System.Collections.Generic;
using AnoMech.Core.SimObjects;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative;

public static class LalaActions
{
    private static readonly VulnSpec MagicallyVulnerable = VulnerableTo(StatusId.MagicVulnerabilityUp);

    public static readonly EnemyAction InfernoTheorem = new(LalaActionId.InfernoTheorem)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage()],
    };

    public static EnemyAction AngularAddition(int multiplier) =>
        new(multiplier == 3 ? LalaActionId.AngularAdditionThree : LalaActionId.AngularAdditionFive) { Cast = new() { FaceTarget = false } };

    // 0 front, 1 back, 2 left, 3 right of Lala.
    public static EnemyAction ArcaneBlight(int side) => new(LalaActionId.ArcaneBlightFront + (uint)side) { Cast = new() { FaceTarget = false } };

    public static readonly EnemyAction ArcaneBlightCone = new(LalaActionId.ArcaneBlightCone)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { Size = 3f * MathF.PI / 4f },
        Effects = [Damage(Lethal)],
        DeathExplanation = "inside Arcane Blight; the quarter it spares is where its side lands after the turns",
    };

    public static readonly EnemyAction Analysis = new(LalaActionId.Analysis) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction ArcaneArray = new(LalaActionId.ArcaneArray) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction TargetedLight = new(LalaActionId.TargetedLight) { Cast = new() { FaceTarget = false } };

    // UNVERIFIED: that a pulse kills; nobody stood in one in retail.
    public static EnemyAction BrightPulse(bool first) => new(first ? LalaActionId.BrightPulseFirst : LalaActionId.BrightPulse)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0f },
        DeathExplanation = "in a Bright Pulse square",
    };

    // A light lands harmlessly on whoever has it in their unseen quarter; anyone else takes Damage
    // Down (Targeted Light also knocks them back), as in retail.
    public static EnemyAction UnseenLight(uint actionId, Action<EnemyActionContext> judge) => new(actionId)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(), Resolve(judge)],
        Timing = new() { ImpactDelay = 0f },
    };

    public static readonly EnemyAction PlanarTactics = new(LalaActionId.PlanarTactics) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction ArcaneMine = new(LalaActionId.ArcaneMine) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction ArcaneMineTile = new(LalaActionId.ArcaneMineTile) { Cast = new() { FaceTarget = false } };

    public static readonly EnemyAction ArcaneCombustion = new(LalaActionId.ArcaneCombustion)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { AdjustTargets = Targets.Custom((ctx, _) => ctx.Target is { } t ? [t] : []) },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0f },
    };

    public static readonly EnemyAction MassiveExplosion = new(LalaActionId.MassiveExplosion)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0f },
        DeathExplanation = "stepped on a mine with no Subtractive Suppressor stacks left",
    };

    // UNVERIFIED: that 34973 is what punishes stacks left at the end, and that it kills; nobody kept any in retail.
    public static readonly EnemyAction LeftoverExplosion = new(LalaActionId.LeftoverExplosion)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { AdjustTargets = Targets.Custom((ctx, _) => ctx.Target is { } t ? [t] : []) },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0f },
        DeathExplanation = "Subtractive Suppressor stacks were left over; each needs its own mine",
    };

    public static readonly EnemyAction SymmetricSurgePair = new(LalaActionId.SymmetricSurgePair)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(split: Distribution.Stack(2))],
        Timing = new() { ImpactDelay = 0f },
        DeathExplanation = "a Symmetric Surge pair stack was not shared by two",
    };

    public static readonly EnemyAction SpatialTactics = new(LalaActionId.SpatialTactics) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction ArcaneArraySpatial = new(LalaActionId.ArcaneArraySpatial) { Cast = new() { FaceTarget = false } };

    public static EnemyAction InfernoDivide(Action<EnemyActionContext> hit) => new(LalaActionId.InfernoDivide)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(), Resolve(hit)],
        Timing = new() { ImpactDelay = 0f },
    };

    public static EnemyAction RadianceToAll(Action<EnemyActionContext> hit) => new(LalaActionId.RadianceToAll)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(), Resolve(hit)],
        Timing = new() { ImpactDelay = 0f },
    };

    public static readonly EnemyAction SymmetricSurge = new(LalaActionId.SymmetricSurge) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction ConstructiveFigure = new(LalaActionId.ConstructiveFigure) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction ArcanePlot = new(LalaActionId.ArcanePlot) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction ArcanePoint = new(LalaActionId.ArcanePoint) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction ExplosiveTheorem = new(LalaActionId.ExplosiveTheorem) { Cast = new() { FaceTarget = false } };

    // UNVERIFIED: that a golem's line kills; nobody stood in one in retail.
    public static readonly EnemyAction AeroII = new(LalaActionId.AeroII)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(Lethal)],
        DeathExplanation = "in a golem's Aero II line",
    };

    public static EnemyAction PowerfulLight(Func<IReadOnlyList<SimCharacter>> onTheSquare) => new(LalaActionId.PowerfulLight)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { AdjustTargets = Targets.Custom((_, _) => onTheSquare()) },
        Effects = [Damage(MagicallyVulnerable), ApplyStatus(StatusId.MagicVulnerabilityUp, 1f)],
        Timing = new() { ImpactDelay = 0f },
    };

    public static readonly EnemyAction ExplosiveTheoremHit = new(LalaActionId.ExplosiveTheoremHit)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(split: Distribution.Exactly(1)), ApplyStatus(StatusId.MagicVulnerabilityUp, 1f)],
        DeathExplanation = "an Explosive Theorem spread caught someone else",
    };

    // UNVERIFIED: that a puddle kills; everyone left them in retail.
    public static readonly EnemyAction TelluricTheorem = new(LalaActionId.TelluricTheorem)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(Lethal)],
        DeathExplanation = "in a Telluric Theorem puddle left by an Explosive Theorem spread",
    };

    // UNVERIFIED: that a lit square burns whoever stands on it as the spreads land; retail players always
    // left them, and the squares only clear after the pair stacks.
    public static EnemyAction LitSquare(Func<IReadOnlyList<SimCharacter>> onTheSquare) => new(LalaActionId.BrightPulse)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { AdjustTargets = Targets.Custom((_, _) => onTheSquare()) },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0f },
        DeathExplanation = "on a square lit by Arcane Plot or Powerful Light",
    };
}
