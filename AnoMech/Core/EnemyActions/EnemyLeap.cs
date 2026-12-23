using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.EnemyActions;

// How an enemy lands after an action that jumps at its target.
public readonly record struct EnemyLeap(float LandsAfter, float LandsShortOf)
{
    // One already within reach stays where it is.
    public Vector3 Landing(Vector3 from, Vector3 target)
    {
        var offset = new Vector3(target.X - from.X, 0f, target.Z - from.Z);
        var distance = offset.Length();
        return distance > LandsShortOf ? from + offset * ((distance - LandsShortOf) / distance) : from;
    }
}

public static class EnemyLeapExtensions
{
    // The client carries the model itself, from where the enemy stood and homing in on the target, so
    // any position sent before the landing makes the model jump twice. That includes a gradual turn,
    // whose packets hold the old position: the enemy has to face the target at once.
    public static void LeapAt(this SimEnemy enemy, SimWorld world, EnemyAction action, SimCharacter target, EnemyLeap leap)
    {
        enemy.SetRotation(enemy.Placement().Face(target.Position).Rotation);
        enemy.Cast(action, target);
        world.Events.Add(leap.LandsAfter, () =>
        {
            var landing = leap.Landing(enemy.Position, target.Position);
            if (enemy.IsActive && landing != enemy.Position) enemy.SetPosition(landing);
        });
    }
}
