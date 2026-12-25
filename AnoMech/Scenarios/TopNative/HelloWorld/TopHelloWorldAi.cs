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

    private readonly List<(float At, PartyRole Role, List<(float Time, Vector2 Point)> Path, float Arrival, string Label)> orders = [];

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
    {
        var path = new List<(float, Vector2)>();
        var (fromBearing, fromRadius) = plan[role];
        var sweep = AngleDelta(fromBearing, bearing);
        var steps = Math.Max(1, (int)MathF.Ceiling(MathF.Abs(sweep) / ArcStep));
        var previous = Polar(fromBearing, fromRadius);
        var time = at;
        for (var k = 1; k <= steps; k++)
        {
            var t = (float)k / steps;
            var r = fromRadius + (radius - fromRadius) * t;
            var point = k == steps ? Polar(bearing, radius) : Polar(fromBearing + sweep * t, MathF.Max(r, ring));
            path.Add((time, point));
            time += Vector2.Distance(previous, point) / AiManager.RunSpeed;
            previous = point;
        }
        plan[role] = (bearing, radius);
        orders.Add((at, role, path, time, label));
    }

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
            var away = i == 0 ? -1f : 1f;
            var toward = -away;
            var own = towers.Bearing(i);
            var stack = towers.Bearing(2 + i);
            Debuff(setUp, overflow[i], own, OverflowOutside, "OverflowGoesOut");
            Debuff(setUp, sync[i], stack + 18f * toward, SyncInside, "SynchronizationStacksInside");
            Tether(setUp, remote[i], stack + 30f * toward, RemoteBetween, "RemoteStretchesBetween");
            if (last) Tether(setUp, local[i], stack + 30f * toward, LocalLastLoop, "LocalWaitsInsideForTheLastLoop");
            else Tether(setUp, local[i], own + 34f * away, LocalBeside, "LocalWaitsBesideTheTower");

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
