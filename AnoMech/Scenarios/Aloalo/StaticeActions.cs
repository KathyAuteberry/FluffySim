using System;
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
}
