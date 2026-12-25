using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.TopNative.BlueScreen.TopBlueScreenScenario;

namespace AnoMech.Scenarios.TopNative.BlueScreen;

public sealed class TopBlueScreenAi : IScenarioAi<TopBlueScreenState>, ILearnTexts
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";

    public static readonly PartyRole[] EastNorthToSouth = [PartyRole.OffTank, PartyRole.CasterDps, PartyRole.ShieldHealer, PartyRole.MeleeDpsB];
    public static readonly PartyRole[] WestNorthToSouth = [PartyRole.MainTank, PartyRole.PhysRangedDps, PartyRole.RegenHealer, PartyRole.MeleeDpsA];
    private static readonly float[] EastSpreadBearings = [67f, 90f, 115f, 135f];
    private static readonly float[] WestSpreadBearings = [293f, 270f, 245f, 225f];
    private const float SpreadRadius = 13.7f;
    private const float EastStackBearing = 163f;
    private const float WestStackBearing = 200f;
    private const float StackRadius = 13.4f;
    private static readonly float[] StackDepth = [-0.9f, -0.3f, 0.3f, 0.9f];
    private const float InsideRingsRadius = 9.5f;
    private const float DetourRadius = 8.5f;
    private const float AvoidCentreWithin = 6.5f;

    private AiManager ai = null!;
    private readonly Dictionary<PartyRole, Vector2> plan = [];

    public void Run(TopBlueScreenState state, SimWorld world)
    {
        ai = new AiManager(world, BotReaction.Read);
        plan.Clear();
        orders.Clear();
        foreach (var role in EastNorthToSouth.Concat(WestNorthToSouth)) Go(0.5f, role, SpreadSpot(role), "TakeYourSpreadSpot");

        for (var wave = 0; wave < TopBlueScreenState.Waves; wave++)
        {
            var east = StacksEast(state.Markers[wave]);
            var afterProteans = LinesAt[wave] + ProteansAfterLines + 0.1f;
            if (wave == 1)
            {
                GatherInsideTheRings(afterProteans, east);
                GatherAtStacks(WaveRepeaterCasts[0] + RingOffsets[1] + 0.15f, east);
            }
            else
            {
                GatherAtStacks(afterProteans, east);
            }
            if (wave < 2) ReturnToSpreads(StacksAt[wave] + 0.2f);
            else GatherInsideTheRings(WaveRepeaterCasts[1] + RingOffsets[0] + 0.15f, east);
        }
        ScheduleOrdersDueByTheNextOne();
    }

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["TakeYourSpreadSpot"] = "Take your spread spot for the proteans: {where}",
        ["GatherAtStacks"] = "Gather at your side's stack: {where}",
        ["GatherInsideTheRings"] = "Gather inside the rings: {where}",
        ["ReturnToSpreads"] = "Back to your spread spot: {where}",
    };

    public float ReachFor(string label) => label switch
    {
        "TakeYourSpreadSpot" or "ReturnToSpreads" => 1.25f,
        "GatherInsideTheRings" => 1f,
        "GatherAtStacks" => 0.5f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    private static readonly float[] Resolves = LinesAt.Select(t => t + ProteansAfterLines).Concat(StacksAt)
        .Concat(WaveRepeaterCasts.SelectMany(cast => RingOffsets.Select(offset => cast + offset))).Order().ToArray();

    private readonly List<(float At, PartyRole Role, List<(float Time, Vector2 Point)> Path, float Arrival, string Label)> orders = [];

    private void ScheduleOrdersDueByTheNextOne()
    {
        foreach (var order in orders)
        {
            var next = orders.Where(o => o.Role == order.Role && o.At > order.At).Select(o => o.At).DefaultIfEmpty(BlueScreenCast).Min();
            var arrival = order.Arrival;
            var resolve = Resolves.Where(t => t > arrival - 0.3f).DefaultIfEmpty(BlueScreenCast).Min();
            var due = MathF.Min(next - 0.1f, resolve - 0.2f);
            var deadline = arrival + 0.3f <= due ? due : next + 0.05f;
            var role = order.Role;
            float? markersShown = order.Label is nameof(GatherAtStacks) or nameof(GatherInsideTheRings) ? MarkersAt.Last(t => t < order.At) + 0.3f : null;
            foreach (var (time, point) in order.Path)
                ai.Move(time, () => AiMove.Single(role, point), jitter: 0f, deadline: deadline, order: order.Label, previewAt: point == order.Path[^1].Point ? markersShown : null);
        }
    }

    private static Vector2 SpreadSpot(PartyRole role)
    {
        var east = Array.IndexOf(EastNorthToSouth, role);
        return Polar(east >= 0 ? EastSpreadBearings[east] : WestSpreadBearings[Array.IndexOf(WestNorthToSouth, role)], SpreadRadius);
    }

    private static HashSet<PartyRole> StacksEast(IReadOnlyList<PartyRole> markers)
    {
        var east = EastNorthToSouth.ToHashSet();
        var markedEast = EastNorthToSouth.Where(markers.Contains).ToArray();
        var markedWest = WestNorthToSouth.Where(markers.Contains).ToArray();
        if (markedEast.Length == 2)
        {
            east.Remove(markedEast[^1]);
            east.Add(WestNorthToSouth[^1]);
        }
        else if (markedWest.Length == 2)
        {
            east.Add(markedWest[^1]);
            east.Remove(EastNorthToSouth[^1]);
        }
        return east;
    }

    private static IEnumerable<(PartyRole Role, float Bearing, int Rank)> StackPlaces(HashSet<PartyRole> east)
    {
        var order = EastNorthToSouth.Concat(WestNorthToSouth).ToArray();
        var eastRank = 0;
        var westRank = 0;
        foreach (var role in order)
            yield return east.Contains(role) ? (role, EastStackBearing, eastRank++) : (role, WestStackBearing, westRank++);
    }

    private void GatherAtStacks(float at, HashSet<PartyRole> east)
    {
        foreach (var (role, bearing, rank) in StackPlaces(east)) Go(at, role, Polar(bearing, StackRadius + StackDepth[rank]), nameof(GatherAtStacks));
    }

    private void GatherInsideTheRings(float at, HashSet<PartyRole> east)
    {
        foreach (var (role, bearing, _) in StackPlaces(east)) Go(at, role, Polar(bearing, InsideRingsRadius), nameof(GatherInsideTheRings));
    }

    private void ReturnToSpreads(float at)
    {
        foreach (var role in EastNorthToSouth.Concat(WestNorthToSouth)) Go(at, role, SpreadSpot(role), nameof(ReturnToSpreads));
    }

    private void Go(float at, PartyRole role, Vector2 to, string label)
    {
        var start = at;
        var path = new List<(float, Vector2)>();
        if (plan.TryGetValue(role, out var from) && DistanceFromCentre(from, to) < AvoidCentreWithin)
        {
            var detour = Polar(Bisector(Bearing(from), Bearing(to)), DetourRadius);
            path.Add((at, detour));
            at += Vector2.Distance(from, detour) / AiManager.RunSpeed + 0.05f;
        }
        path.Add((at, to));
        var arrival = at + Vector2.Distance(path.Count > 1 ? path[0].Item2 : plan.GetValueOrDefault(role, to), to) / AiManager.RunSpeed;
        plan[role] = to;
        orders.Add((start, role, path, arrival, label));
    }

    private static float DistanceFromCentre(Vector2 a, Vector2 b)
    {
        var ab = b - a;
        var t = Math.Clamp(-Vector2.Dot(a, ab) / MathF.Max(ab.LengthSquared(), 1e-4f), 0f, 1f);
        return (a + ab * t).Length();
    }

    private static float Bisector(float a, float b)
    {
        var delta = ((b - a) % 360f + 540f) % 360f - 180f;
        return a + delta / 2f;
    }

    private static float Bearing(Vector2 p) => TopNativeConstants.BearingDegrees(new Vector3(p.X, 0f, p.Y));

    private static Vector2 Polar(float bearing, float radius)
    {
        var p = TopNativeConstants.Polar(bearing, radius);
        return new Vector2(p.X, p.Z);
    }
}
