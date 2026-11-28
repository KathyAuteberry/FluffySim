using System;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Core.EnemyActions.Severity;
using static AnoMech.Scenarios.Aloalo.AloaloConstants;

namespace AnoMech.Scenarios.Aloalo;

public static class LalaActions
{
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
        Timing = new() { DamageDelay = 0f },
        DeathExplanation = "in a Bright Pulse square",
    };

    // A light lands harmlessly on whoever has it in their unseen quarter; anyone else takes Damage
    // Down (Targeted Light also knocks them back), as in retail.
    public static EnemyAction UnseenLight(uint actionId, Action<EnemyActionContext> judge) => new(actionId)
    {
        Cast = new() { FaceTarget = false },
        Effects = [Damage(), Resolve(judge)],
        Timing = new() { DamageDelay = 0f },
    };
}
