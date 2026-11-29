using System;
using System.Numerics;

namespace AnoMech.Core.Game.Ai;

// Where a tank stands to move a boss that follows it (SimEnemy.Follow) and stops `distance` away:
// the two hitboxes plus the follow reach.
public static class TankDrag
{
    // The boss walks from `from` straight at the tank and comes to rest on `to`.
    public static Vector2 Pull(Vector2 from, Vector2 to, float distance)
    {
        var way = to - from;
        return way.LengthSquared() < 1e-6f ? to : to + distance * Vector2.Normalize(way);
    }

    // The tank at the boss's `facing` (0 = +Z): the boss stays on `at` and turns to face it.
    public static Vector2 Hold(Vector2 at, float facing, float distance)
        => at + distance * new Vector2(MathF.Sin(facing), MathF.Cos(facing));
}
