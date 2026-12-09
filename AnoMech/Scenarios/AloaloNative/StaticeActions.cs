using System;
using System.Collections.Generic;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative;

public static class StaticeActions
{
    public static readonly EnemyAction AeroIV = new(StaticeActionId.AeroIV)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage()],
    };

    public static readonly EnemyAction TrickReload = new(StaticeActionId.TrickReload) { Cast = new() { FaceTarget = false } };
    public static EnemyAction Load(bool misload) => new(misload ? StaticeActionId.Misload : StaticeActionId.LockedAndLoaded) { Cast = new() { FaceTarget = false } };
    public static EnemyAction Trapshooting(bool first) => new(first ? StaticeActionId.TrapshootingFirst : StaticeActionId.TrapshootingSecond) { Cast = new() { FaceTarget = false } };

    // UNVERIFIED: how many the stack needs; all four took it in every retail pull.
    public static readonly EnemyAction TrapshootingStack = new(StaticeActionId.TrapshootingStack)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(split: Distribution.Stack(4))],
        Timing = new() { ImpactDelay = 0f },
        DeathExplanation = "the Trapshooting stack was not shared by all four",
    };

    public static readonly EnemyAction TrapshootingSpread = new(StaticeActionId.TrapshootingSpread)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(split: Distribution.Exactly(1))],
        Timing = new() { ImpactDelay = 0f },
        DeathExplanation = "a Trapshooting spread caught someone else",
    };

    public static readonly EnemyAction TriggerHappy = new(StaticeActionId.TriggerHappy) { Cast = new() { FaceTarget = false } };

    // UNVERIFIED: that a cone kills; nobody stood in one in retail.
    public static readonly EnemyAction TriggerHappyCone = new(StaticeActionId.TriggerHappyCone)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { Size = MathF.PI / 6f },
        Effects = [Damage(Lethal)],
        DeathExplanation = "outside the slice Trick Reload's second misload numbered",
    };

    public static readonly EnemyAction TriggerHappyFake = new(StaticeActionId.TriggerHappyFake)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { Size = MathF.PI / 6f, AdjustTargets = Targets.Custom((_, _) => []) },
    };

    public static readonly EnemyAction RingARingOExplosions = new(StaticeActionId.RingARingOExplosions) { Cast = new() { FaceTarget = false } };

    // UNVERIFIED: that a burst kills; nobody stood in one in retail.
    public static readonly EnemyAction Burst = new(StaticeActionId.Burst)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(Lethal)],
        DeathExplanation = "in a bomb burst; the lit bomb sets off every bomb tethered with it",
    };

    public static readonly EnemyAction DartboardOfDancingExplosives = new(StaticeActionId.DartboardOfDancingExplosives) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction SurpriseBalloon = new(StaticeActionId.SurpriseBalloon) { Cast = new() { FaceTarget = false } };

    public static readonly EnemyAction UncommonGround = new(StaticeActionId.UncommonGround)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { CastTypeOverride = CastType.Circle },
        Effects = [Damage()],
        Timing = new() { ImpactDelay = 0f },
    };

    // UNVERIFIED: that it kills; in the one retail failure it hit the three Bull's-eye players.
    public static EnemyAction UncommonGroundFail(Func<IReadOnlyList<SimCharacter>> bullsEyes) => new(StaticeActionId.UncommonGroundFail)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { CastTypeOverride = CastType.Circle, AdjustTargets = Targets.Custom((_, _) => bullsEyes()) },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0f },
        DeathExplanation = "two Bull's-eye players stood on the same colour, or one on the cancelled colour",
    };

    public static readonly EnemyAction Pop = new(StaticeActionId.Pop)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(), Knockback(185, (_, target) => !KnockbackImmunity.Has(target))],
    };

    public static readonly EnemyAction SurpriseNeedle = new(StaticeActionId.SurpriseNeedle)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage()],
    };

    public static readonly EnemyAction BeguilingGlitter = new(StaticeActionId.BeguilingGlitter)
    {
        Cast = new() { FaceTarget = false },
        Effects = [],
    };

    public static readonly EnemyAction PinwheelingDartboard = new(StaticeActionId.PinwheelingDartboard) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction FireSpread = new(StaticeActionId.FireSpread) { Cast = new() { FaceTarget = false } };

    // Not lethal in normal mode: retail players took a wall and lived through the next raidwide.
    public static EnemyAction FireSpreadWall(bool first, Action<EnemyActionContext> scorched) => new(first ? StaticeActionId.FireSpreadFirst : StaticeActionId.FireSpreadRest)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(), Resolve(scorched)],
        Timing = new() { ImpactDelay = 0f },
    };

    public static readonly EnemyAction PresentBox =new(StaticeActionId.PresentBox) { Cast = new() { FaceTarget = false } };
    public static readonly EnemyAction Fireworks = new(StaticeActionId.Fireworks) { Cast = new() { FaceTarget = false } };

    // UNVERIFIED: the 6 y safe inside, and that a ring kills; nobody stood in one in retail.
    public static readonly EnemyAction FaerieRing = new(StaticeActionId.FaerieRing)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { Size = 6f },
        Effects = [Damage(Lethal)],
        DeathExplanation = "in a Faerie Ring; stand within 6 y of a staff or more than 12 y from all of them",
    };

    public static readonly EnemyAction FireworksSpread = new(StaticeActionId.FireworksSpread)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(split: Distribution.Exactly(1))],
        Timing = new() { ImpactDelay = 0f },
        DeathExplanation = "a Fireworks spread caught someone else",
    };

    public static readonly EnemyAction FireworksPair = new(StaticeActionId.FireworksPair)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(split: Distribution.Stack(2))],
        Timing = new() { ImpactDelay = 0f },
        DeathExplanation = "the Fireworks pair stack was not shared by both claw players",
    };

    public static EnemyAction MissileBurst(SimCharacter target) => new(StaticeActionId.MissileBurst)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { CastTypeOverride = CastType.Circle, AdjustTargets = Targets.Custom((_, _) => [target]) },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0f },
        DeathExplanation = "the surprising missile caught its player",
    };

    public static EnemyAction DeathByClaw(SimCharacter target) => new(StaticeActionId.DeathByClaw)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { CastTypeOverride = CastType.Circle, AdjustTargets = Targets.Custom((_, _) => [target]) },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0f },
        DeathExplanation = "the surprising claw caught its player",
    };

    // UNVERIFIED: that it kills; retail failures took the hit and the pull went on.
    public static EnemyAction BurningChainsFail(IReadOnlyList<SimCharacter> chained) => new(StaticeActionId.BurningChainsFail)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { CastTypeOverride = CastType.Circle, AdjustTargets = Targets.Custom((_, _) => chained) },
        Effects = [Damage(Lethal)],
        Timing = new() { ImpactDelay = 0f },
        DeathExplanation = "the Burning Chains were not broken; the missile players run to opposite rims",
    };
}
