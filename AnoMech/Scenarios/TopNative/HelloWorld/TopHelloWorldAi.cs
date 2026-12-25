using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.TopNative.HelloWorld.TopHelloWorldScenario;

namespace AnoMech.Scenarios.TopNative.HelloWorld;

public sealed class TopHelloWorldAi : IScenarioAi<TopHelloWorldState>, ILearnTexts
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";

    public static readonly PartyRole[] Priority =
    [
        PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA,
        PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer,
    ];

    private const float OverflowOutside = 18.8f;
    private const float Marker = 14f;
    private const float LocalBeside = 14.5f;
    private const float SyncInside = 12.3f;
    private const float RemoteBetween = 11.7f;
    private const float LocalLastLoop = 9.3f;
    private const float RemoteClear = 14.5f;
    private const float LocalMeet = 10.4f;
    private const float TetherRing = 12f;
    private const float DebuffRing = 6f;
    private const float ArcStep = 20f;
    private const float SlowestStart = 1.7f;
    private static readonly float[] Starts = [0.6f, 1.1f, SlowestStart];
    private static readonly float[] DetourRings = [7.5f, 9f, 15f, 17f];
    private static readonly (float Bearing, float Radius) Spawn = (180f, 15f);

    private TopHelloWorldState state = null!;
    private AiManager ai = null!;
    private readonly Dictionary<PartyRole, (float Bearing, float Radius)> plan = [];

    public void Run(TopHelloWorldState stateParam, SimWorld world)
    {
        state = stateParam;
        ai = new AiManager(world, BotReaction.Read);
        plan.Clear();
        orders.Clear();
        foreach (var role in Priority) plan[role] = Spawn;
        for (var i = 0; i < Priority.Length; i++) Go(0.5f, Priority[i], 22.5f + 45f * i, 10f, DebuffRing, "SpreadAroundTheMiddle");
        for (var loop = 0; loop < TopHelloWorldState.Loops; loop++) Loop(loop);
        ScheduleOrdersDueByTheNextOne(world);
    }

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["SpreadAroundTheMiddle"] = "Spread around the middle: {where}",
        ["OverflowGoesOut"] = "Overflow: take your defamation out past your tower: {where}",
        ["SynchronizationStacksInside"] = "Synchronization: stack inside beside the tower: {where}",
        ["RemoteStretchesBetween"] = "Remote tether: stretch it between the towers, touching nobody who has a Nisi: {where}",
        ["LocalWaitsBesideTheTower"] = "Local tether: wait beside your tower: {where}",
        ["LocalWaitsInsideForTheLastLoop"] = "Local tether: wait inside for the last loop: {where}",
        ["OverflowStepsIntoTheTower"] = "Step into the tower: {where}",
        ["RemoteStepsInside"] = "Step inside: {where}",
        ["RemoteBacksOff"] = "Back off clear of the towers: {where}",
        ["LocalStepsIntoTheTower"] = "Step into the tower: {where}",
        ["LocalRegroups"] = "Regroup for the next loop: {where}",
        ["LocalBreaksTheTetherInTheMiddle"] = "Walk in to break the tether: {where}",
    };

    public float ReachFor(string label) => label switch
    {
        "SynchronizationStacksInside" => 1.25f,
        "OverflowGoesOut" => 0.8f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    private readonly List<(float At, PartyRole Role, Vector2 From, List<(float Time, Vector2 Point)> Path, float Arrival, string Label)> orders = [];

    private void ScheduleOrdersDueByTheNextOne(SimWorld world)
    {
        foreach (var order in orders)
        {
            var next = orders.Where(o => o.Role == order.Role && o.At > order.At).Select(o => o.At).DefaultIfEmpty(CriticalErrorCast).Min();
            var arrival = order.Arrival;
            var resolve = Enumerable.Range(0, TopHelloWorldState.Loops).Select(ResolveTime).Where(t => t > order.At).DefaultIfEmpty(CriticalErrorCast).Min();
            var due = MathF.Min(next - 0.1f, resolve - 0.2f);
            var deadline = arrival + 0.3f <= due ? due : next + 0.05f;
            var role = order.Role;
            if (order.Path.Count == 1)
            {
                var spot = order.Path[0].Point;
                ai.Move(order.At, () => AiMove.Single(role, spot), jitter: 0f, deadline: deadline, order: order.Label);
            }
            else ReactThenWalkTheArc(world, order.At, role, order.Path, deadline, MathF.Max(0f, deadline - arrival), order.Label);
        }
    }

    private void ReactThenWalkTheArc(SimWorld world, float at, PartyRole role, List<(float Time, Vector2 Point)> path, float deadline, float slack, string label)
        => world.Events.Add(at, () =>
        {
            if (world.Party.Get(role) is not { } member) return;
            var wait = MathF.Min(slack, world.BotMovement.React(member, BotReaction.Read));
            foreach (var (time, point) in path)
                ai.Move(wait + time - at, () => AiMove.Single(role, point), jitter: 0f, deadline: deadline, order: label, reaction: BotReaction.None);
        });

    private static Vector2 Polar(float bearing, float radius)
    {
        var p = TopNativeConstants.Polar(bearing, radius);
        return new Vector2(p.X, p.Z);
    }

    private void Tether(float at, PartyRole role, float bearing, float radius, string label) => Go(at, role, bearing, radius, TetherRing, label);
    private void Debuff(float at, PartyRole role, float bearing, float radius, string label) => Go(at, role, bearing, radius, DebuffRing, label);

    private void Go(float at, PartyRole role, float bearing, float radius, float ring, string label)
        => Go(new PlannedWalk(at, Arc(plan[role], bearing, radius, ring, AngleDelta(plan[role].Bearing, bearing))), role, bearing, radius, label);

    private void Go(PlannedWalk walk, PartyRole role, float bearing, float radius, string label)
    {
        var path = Enumerable.Range(1, walk.Points.Count - 1).Select(k => (new PlannedWalk(walk.Leaves, walk.Points.Take(k).ToList()).Arrives, walk.Points[k])).ToList();
        plan[role] = (bearing, radius);
        orders.Add((walk.Leaves, role, walk.Points[0], path, walk.Arrives, label));
    }

    private static List<Vector2> Arc((float Bearing, float Radius) from, float bearing, float radius, float ring, float sweep)
    {
        var steps = Math.Max(1, (int)MathF.Ceiling(MathF.Abs(sweep) / ArcStep));
        return Enumerable.Range(0, steps + 1).Select(k => k == 0 ? Polar(from.Bearing, from.Radius) : k == steps ? Polar(bearing, radius)
            : Polar(from.Bearing + sweep * k / steps, MathF.Max(from.Radius + (radius - from.Radius) * k / steps, ring))).ToList();
    }

    private void StackComingFromTheInside(float at, PartyRole role, float bearing, float radius, string label)
        => Go(new PlannedWalk(at, RoundARingAndStraightIn(plan[role], bearing, radius, DebuffRing, AngleDelta(plan[role].Bearing, bearing))), role, bearing, radius, label);

    private static List<Vector2> RoundARingAndStraightIn((float Bearing, float Radius) from, float bearing, float radius, float ring, float sweep)
    {
        var steps = Math.Max(1, (int)MathF.Ceiling(MathF.Abs(sweep) / ArcStep));
        return Enumerable.Range(0, steps + 1).Select(k => Polar(from.Bearing + sweep * k / steps, ring))
            .Prepend(Polar(from.Bearing, from.Radius)).Append(Polar(bearing, radius)).ToList();
    }

    private void TetherClearOfNisis(float at, PartyRole role, float bearing, float radius, IReadOnlyList<PlannedWalk> carriers, float due, string label)
    {
        var from = plan[role];
        var shortWay = AngleDelta(from.Bearing, bearing);
        var usual = Arc(from, bearing, radius, TetherRing, shortWay);
        var ways = new[] { shortWay, shortWay - 360f * (shortWay < 0f ? -1f : 1f) }
            .SelectMany(sweep => DetourRings.Select(ring => RoundARingAndStraightIn(from, bearing, radius, ring, sweep))).Prepend(usual);
        var walk = ways.SelectMany(points => new[] { 0f, 0.5f, 1f, 1.5f, 2f, 2.5f, 3f, 3.5f }.Select(pause => new PlannedWalk(at + pause, points)))
            .Where(w => w.Arrives + SlowestStart < due)
            .OrderBy(w => Brushes(w, carriers, at, due)).ThenBy(w => w.Arrives).FirstOrDefault() ?? new PlannedWalk(at, usual);
        Go(walk, role, bearing, radius, label);
    }

    private static int Brushes(PlannedWalk walk, IReadOnlyList<PlannedWalk> carriers, float from, float until)
        => Starts.Sum(mine => carriers.Sum(carrier => Starts.Count(theirs =>
            !walk.IsClear(from, until, mine, (time, me) => Vector2.Distance(me, carrier.At(time, theirs)) < TouchDistance + 0.3f))));

    private IReadOnlyList<PlannedWalk> LatestWalks(IEnumerable<PartyRole> roles)
        => roles.Select(role => orders.Last(o => o.Role == role)).Select(o => new PlannedWalk(o.At, o.Path.Select(p => p.Point).Prepend(o.From).ToList())).ToList();

    private static float AngleDelta(float from, float to) => ((to - from) % 360f + 540f) % 360f - 180f;

    private void Loop(int loop)
    {
        var towers = state.Towers[loop];
        var last = loop == TopHelloWorldState.Loops - 1;
        var overflow = state.WithRole(HelloRole.Overflow, loop, Priority);
        var local = state.WithRole(HelloRole.Local, loop, Priority);
        var sync = state.WithRole(HelloRole.Synchronization, loop, Priority);
        var remote = state.WithRole(HelloRole.Remote, loop, Priority);
        var setUp = TowerCasts[loop] + 0.5f;
        var resolve = ResolveTime(loop);
        for (var i = 0; i < 2; i++)
        {
            Debuff(setUp, overflow[i], towers.Bearing(i), OverflowOutside, "OverflowGoesOut");
            StackComingFromTheInside(setUp, sync[i], towers.Bearing(2 + i) + (i == 0 ? 18f : -18f), SyncInside, "SynchronizationStacksInside");
        }
        var carriers = LatestWalks(overflow.Concat(sync));
        for (var i = 0; i < 2; i++)
        {
            var away = i == 0 ? -1f : 1f;
            var toward = -away;
            var own = towers.Bearing(i);
            var stack = towers.Bearing(2 + i);
            TetherClearOfNisis(setUp, remote[i], stack + 30f * toward, RemoteBetween, carriers, resolve - 0.6f, "RemoteStretchesBetween");
            if (last) TetherClearOfNisis(setUp, local[i], stack + 30f * toward, LocalLastLoop, carriers, resolve - 0.6f, "LocalWaitsInsideForTheLastLoop");
            else TetherClearOfNisis(setUp, local[i], own + 34f * away, LocalBeside, carriers, resolve - 0.6f, "LocalWaitsBesideTheTower");

            if (last)
            {
                Tether(resolve + 0.15f, remote[i], stack - 25f * toward, RemoteClear, "RemoteBacksOff");
                Tether(resolve + 1.2f, local[i], stack + 30f * toward, 1.5f, "LocalBreaksTheTetherInTheMiddle");
                continue;
            }
            Debuff(resolve + 0.15f, overflow[i], own, Marker, "OverflowStepsIntoTheTower");
            Tether(resolve + 0.15f, remote[i], stack + 18f * toward, SyncInside, "RemoteStepsInside");
            Tether(resolve + 1.5f, remote[i], stack - 25f * toward, RemoteClear, "RemoteBacksOff");
            Tether(resolve + 1.8f, local[i], own, Marker, "LocalStepsIntoTheTower");
            Tether(resolve + 3.2f, local[i], towers.Bearing(0) + 45f, LocalMeet, "LocalRegroups");
        }
    }
}
