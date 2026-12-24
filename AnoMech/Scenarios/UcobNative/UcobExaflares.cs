using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using Actions = AnoMech.Scenarios.UcobNative.UcobNativeActions;

namespace AnoMech.Scenarios.UcobNative;

public sealed record UcobExaflareHit(Vector3 Position, float Time, float KnownAt);

public sealed record UcobExaflareLine(Vector3 Start, float Rotation, float TelegraphAt, IReadOnlyList<UcobExaflareHit> Hits);

// One Exaflare: six parallel lanes 8y apart, all rolling the same way from 20y behind the centre, fired
// as three pairs 3 s apart. Each lane erupts six times in 8y steps. Which two lanes make up a pair is random.
public sealed class UcobExaflareSet
{
    public const float HitRadius = 6f;
    public const float Advance = 8f;
    public const float StartDistance = 20f;
    public const int HitsPerLine = 6;
    public const float FirstTelegraphAfterCast = 1.98f;
    public const float PairEvery = 3f;
    public const float FirstHitAfterTelegraph = 3.97f;
    public const float SecondHitAfterTelegraph = 5.58f;
    public const float StepEvery = 1.476f;

    public static readonly IReadOnlyList<float> LaneOffsets = [-20f, -12f, -4f, 4f, 12f, 20f];

    public float CastAt { get; }
    public Direction Direction { get; }
    // Lane offsets in firing order, two per pair.
    public IReadOnlyList<float> LaneOrder { get; }
    public IReadOnlyList<UcobExaflareLine> Lines { get; }
    public IReadOnlyList<UcobExaflareHit> Hits { get; }
    public float FirstTelegraphAt => CastAt + FirstTelegraphAfterCast;
    public float LastHitAt => Hits.Max(h => h.Time);

    public UcobExaflareSet(float castAt, Direction direction, IReadOnlyList<float> laneOrder)
    {
        CastAt = castAt;
        Direction = direction;
        LaneOrder = laneOrder;
        var theta = direction.RadiansFromNorth;
        var travel = new Vector3(MathF.Sin(theta), 0f, -MathF.Cos(theta));
        var lateral = new Vector3(MathF.Cos(theta), 0f, MathF.Sin(theta));
        var rotation = MathF.PI - theta;
        Lines = laneOrder.Select((offset, i) => Line(travel, lateral, rotation, offset, FirstTelegraphAt + i / 2 * PairEvery)).ToArray();
        Hits = Lines.SelectMany(l => l.Hits).ToArray();
    }

    public static UcobExaflareSet Roll(Rng rng, float castAt, Direction? direction)
        => new(castAt, direction ?? rng.NextDirection(), rng.Shuffle(LaneOffsets.ToArray()));

    private static UcobExaflareLine Line(Vector3 travel, Vector3 lateral, float rotation, float offset, float telegraphAt)
    {
        var start = travel * -StartDistance + lateral * offset;
        var hits = Enumerable.Range(0, HitsPerLine).Select(i => new UcobExaflareHit(start + travel * (Advance * i),
            telegraphAt + (i == 0 ? FirstHitAfterTelegraph : SecondHitAfterTelegraph + (i - 1) * StepEvery), telegraphAt)).ToArray();
        return new UcobExaflareLine(start, rotation, telegraphAt, hits);
    }

    // The boss's own cast, then each lane's arrow and eruptions from the helpers.
    public void Launch(SimWorld world, Func<SimEnemy?> boss, UcobHazards hazards)
    {
        world.Events.Add(CastAt, () => boss()?.Cast(Actions.Exaflare));
        foreach (var line in Lines)
        {
            world.Events.Add(line.TelegraphAt, () => hazards.HelperAt(line.Start, line.Rotation)?.Cast(Actions.ExaflareFirst));
            foreach (var hit in line.Hits.Skip(1))
                world.Events.Add(hit.Time, () => hazards.HelperAt(hit.Position, line.Rotation)?.Cast(Actions.ExaflareRest));
        }
    }
}

// Where a group standing together can wait out the Exaflares it has already seen: a spot it can reach
// without an eruption catching it on the way, and that stays clear for longest.
public sealed class UcobExaflareDodge(IReadOnlyList<UcobExaflareHit> hits, float groupRadius)
{
    private const float Speed = 6f;
    private const float Reach = 18f;
    private const float GridStep = 2f;
    private const float Horizon = 8f;
    private const float MinimumHorizon = 1f;
    private const float Margin = 0.8f;
    private const float SnapshotBefore = 0.2f;
    private const float SnapshotAfter = 0.6f;
    private const float TravelWeight = 0.4f;
    private const float CentreWeight = 0.3f;

    private static readonly Vector3[] Spots = [.. Grid()];

    private float Clearance => UcobExaflareSet.HitRadius + groupRadius + Margin;

    public Vector3? Destination { get; private set; }

    // A new destination when the group must move, else null.
    public Vector3? Decide(float now, Vector3 from)
    {
        var seen = hits.Where(h => h.KnownAt <= now && h.Time + SnapshotAfter > now).ToList();
        if (seen.Count == 0) return null;
        var lastSeen = seen.Max(h => h.Time) + SnapshotAfter;
        var calm = MathF.Min(now + Horizon, lastSeen);
        var current = Destination ?? from;
        if (SafeUntil(from, current, now, seen) >= calm && Destination is not null) return null;

        Vector3? best = null;
        var bestUntil = float.MinValue;
        var bestCost = float.MaxValue;
        foreach (var spot in Spots)
        {
            var until = MathF.Min(SafeUntil(from, spot, now, seen), calm);
            var cost = TravelWeight * Flat(from, spot) + CentreWeight * Flat(Vector3.Zero, spot);
            if (until < bestUntil || (until == bestUntil && cost >= bestCost)) continue;
            best = spot;
            bestUntil = until;
            bestCost = cost;
        }
        if (best is not { } chosen || bestUntil < now + MinimumHorizon) chosen = WidestBerth(from, now, seen);
        if (Destination is { } previous && Flat(previous, chosen) < 0.1f) return null;
        Destination = chosen;
        return chosen;
    }

    private float SafeUntil(Vector3 from, Vector3 to, float now, IReadOnlyList<UcobExaflareHit> seen)
    {
        var until = float.PositiveInfinity;
        foreach (var hit in seen)
        {
            var opens = hit.Time - SnapshotBefore;
            if (opens >= until) continue;
            if (Touches(from, to, now, hit)) until = MathF.Max(now, opens);
        }
        return until;
    }

    private bool Touches(Vector3 from, Vector3 to, float now, UcobExaflareHit hit)
    {
        foreach (var at in new[] { hit.Time - SnapshotBefore, hit.Time, hit.Time + SnapshotAfter })
            if (at > now && Flat(PositionAt(from, to, now, at), hit.Position) < Clearance) return true;
        return false;
    }

    private Vector3 WidestBerth(Vector3 from, float now, IReadOnlyList<UcobExaflareHit> seen)
    {
        var soon = seen.Where(h => h.Time < now + Horizon).ToList();
        return Spots.MaxBy(spot => soon.Count == 0 ? -Flat(from, spot)
            : soon.Min(h => Flat(PositionAt(from, spot, now, h.Time), h.Position)) - 0.05f * Flat(from, spot));
    }

    private static Vector3 PositionAt(Vector3 from, Vector3 to, float now, float when)
    {
        var travel = Flat(from, to);
        if (travel < 1e-3f) return from;
        return Vector3.Lerp(from, to, Math.Clamp(MathF.Max(0f, when - now) * Speed / travel, 0f, 1f));
    }

    private static IEnumerable<Vector3> Grid()
    {
        for (var x = -Reach; x <= Reach; x += GridStep)
        for (var z = -Reach; z <= Reach; z += GridStep)
            if (x * x + z * z <= Reach * Reach) yield return new Vector3(x, 0f, z);
    }

    private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));
}
