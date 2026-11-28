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
}
