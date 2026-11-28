using System;
using System.Collections.Generic;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Aloalo.AloaloConstants;

namespace AnoMech.Scenarios.Aloalo;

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
        Timing = new() { DamageDelay = 0f },
        DeathExplanation = "the Trapshooting stack was not shared by all four",
    };

    public static readonly EnemyAction TrapshootingSpread = new(StaticeActionId.TrapshootingSpread)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(split: Distribution.Exactly(1))],
        Timing = new() { DamageDelay = 0f },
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
        Area = new() { Size = MathF.PI / 6f, AdjustTargets = (_, _) => [] },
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
        Timing = new() { DamageDelay = 0f },
    };

    // UNVERIFIED: that it kills; in the one retail failure it hit the three Bull's-eye players.
    public static EnemyAction UncommonGroundFail(Func<IReadOnlyList<SimCharacter>> bullsEyes) => new(StaticeActionId.UncommonGroundFail)
    {
        Cast = new() { FaceTarget = false },
        Area = new() { CastTypeOverride = CastType.Circle, AdjustTargets = (_, _) => bullsEyes() },
        Effects = [Damage(Lethal)],
        Timing = new() { DamageDelay = 0f },
        DeathExplanation = "two Bull's-eye players stood on the same colour",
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
}
