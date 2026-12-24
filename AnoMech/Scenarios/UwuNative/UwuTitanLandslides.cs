using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UwuNative;

// Titan turns to his tank and fires five lines; woken, a second untelegraphed five bisect them.
public static class UwuTitanLandslides
{
    public const float FirstResolves = 2.19f;
    public const float SecondAt = 2.22f;
    public const float SecondResolves = 2.0f;
    public const float LineLength = 40f;
    public const float LineHalfWidth = 3f;
    // A player's hitbox plus a little: inside this a player gets hit. A spot to step to keeps more room.
    private const float HitClearance = 0.7f;
    private const float Clearance = 1.2f;

    // The nearest spot to `from` outside every line Titan at `titan`, facing `rotation`, fires at
    // `offsets` from his facing, and inside `arenaRadius`; `from` itself when it is already clear.
    // Keeps out of the `avoid` circles too, unless that leaves nowhere to go.
    public static Vector2 NearestClearSpot(Vector2 from, Vector2 titan, float rotation, IReadOnlyList<float> offsets, float arenaRadius,
        IReadOnlyList<(Vector2 At, float Radius)>? avoid = null)
    {
        bool OutsideCircles(Vector2 at) => avoid is null || avoid.All(c => Vector2.Distance(at, c.At) >= c.Radius);
        if (IsClear(from, titan, rotation, offsets, HitClearance) && OutsideCircles(from)) return from;
        var candidates = new List<Vector2>();
        foreach (var offset in offsets)
        {
            var dir = Direction(rotation + offset);
            var normal = new Vector2(dir.Y, -dir.X);
            var side = Vector2.Dot(from - titan, normal);
            foreach (var sign in new[] { 1f, -1f })
                candidates.Add(from + normal * (sign * (LineHalfWidth + Clearance + 0.1f) - side));
        }
        var angles = offsets.Select(o => Wrap(rotation + o)).OrderBy(a => a).ToArray();
        for (var i = 0; i < angles.Length; i++)
        {
            var next = i + 1 < angles.Length ? angles[i + 1] : angles[0] + 2 * MathF.PI;
            var gap = (angles[i] + next) / 2;
            foreach (var radius in new[] { Vector2.Distance(from, titan), 8f, 11f, 14f })
                candidates.Add(titan + Direction(gap) * radius);
        }
        if (avoid is { Count: > 0 })
            for (var x = -arenaRadius; x <= arenaRadius; x++)
                for (var y = -arenaRadius; y <= arenaRadius; y++)
                    candidates.Add(new(x, y));
        var clear = candidates.Where(c => c.Length() <= arenaRadius - 1f && IsClear(c, titan, rotation, offsets, Clearance)).ToArray();
        if (clear.Any(OutsideCircles)) clear = clear.Where(OutsideCircles).ToArray();
        return clear.Length == 0 ? from : clear.MinBy(c => Vector2.DistanceSquared(c, from));
    }

    public static bool IsClear(Vector2 at, Vector2 titan, float rotation, IReadOnlyList<float> offsets, float clearance)
    {
        foreach (var offset in offsets)
        {
            var dir = Direction(rotation + offset);
            var along = Vector2.Dot(at - titan, dir);
            if (along < -clearance || along > LineLength + clearance) continue;
            var across = MathF.Abs(Vector2.Dot(at - titan, new Vector2(dir.Y, -dir.X)));
            if (across < LineHalfWidth + clearance) return false;
        }
        return true;
    }

    private static Vector2 Direction(float rotation) => new(MathF.Sin(rotation), MathF.Cos(rotation));

    private static float Wrap(float angle) => (angle % (2 * MathF.PI) + 2 * MathF.PI) % (2 * MathF.PI);

    public static void Cast(SimWorld world, SimEnemy? titan, SimCharacter? tank, SimEnemy?[] helpers, bool woken)
    {
        if (titan == null) return;
        titan.Face(tank);
        titan.Cast(woken ? Actions.LandslideBossAwakenedLethal : Actions.LandslideBossLethal);
        Fire(titan, helpers, Geometry.TitanLandslideOffsets.ToArray(), Actions.LandslideHelperLethal);
        if (woken) world.Events.Add(SecondAt, () => Fire(titan, helpers, Geometry.TitanLandslideAwakenOffsets.ToArray(), Actions.LandslideAwakenedLethal));
    }

    private static void Fire(SimEnemy titan, SimEnemy?[] helpers, float[] offsets, Core.EnemyActions.EnemyAction action)
    {
        for (var i = 0; i < offsets.Length; i++)
        {
            helpers[i]?.SetPosition(new Placement(titan.Position, titan.Rotation + offsets[i]));
            helpers[i]?.Cast(action);
        }
    }
}
