using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.TopNative.ProgramLoop.TopProgramLoopScenario;
using static AnoMech.Scenarios.TopNative.ProgramLoop.TopProgramLoopState;

namespace AnoMech.Scenarios.TopNative.ProgramLoop;

public sealed class TopProgramLoopAi : IScenarioAi<TopProgramLoopState>, ILearnTexts
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";

    public static readonly PartyRole[] Priority =
    [
        PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA,
        PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer,
    ];

    private const float StackRadius = 12.5f;
    private const float FrontRadius = 7f;
    private const float TetherRadius = 16.5f;
    private const float MinGrabRadius = 2f;
    private const float GrabShortOfHolder = 2f;
    private const float BetweenTowersRadius = 8f;
    private const float BetweenTowersOffset = 15f;
    private const float BehindTowerRadius = 17.5f;
    private const float BehindTowerOffset = 12f;
    private const float InterceptStep = 0.2f;
    private const float InterceptFor = 4f;
    private const float BlasterRadius = 15f;
    private const float ClearOfATether = 1f;
    private const float SlowestStart = 1.2f;
    private const float PauseAtTheDetour = 0.6f;
    private const float GrabberReacts = 0.4f;
    private static readonly float FirstCarryAt = TowerSpawnTimes[0] + 7.2f;

    private TopProgramLoopState state = null!;
    private AiManager ai = null!;
    private SimWorld world = null!;
    private readonly Dictionary<PartyRole, Vector2> plan = [];
    private readonly Dictionary<int, (PartyRole Role, int Source, int Side, int Destination)[]> grabPlans = [];

    public void Run(TopProgramLoopState stateParam, SimWorld world)
    {
        state = stateParam;
        this.world = world;
        ai = new AiManager(world, BotReaction.Read);
        plan.Clear();
        grabPlans.Clear();
        orders.Clear();
        GatherSouth();
        ThreesStepInFront();
        FirstSet();
        for (var set = 1; set < 4; set++) LaterSet(set);
        ScheduleOrdersDueByTheNextOne(world.Party.PlayerRole);
        for (var set = 0; set < 4; set++) TakeStolenTethersBack(set);
    }

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["GatherSouth"] = "Gather south: {where}",
        ["ThreesStepInFront"] = "Threes step in front for the first tethers: {where}",
        ["TakeYourTower"] = "Soak your tower: {where}",
        ["WaitForYourTurn"] = "Wait clear of the towers, without crossing a tether: {where}",
        ["WaitToGrabTheTether"] = "Wait to grab a tether, but don't cross one yet: {where}",
        ["StepAroundTheTethers"] = "Step around the tethers first: {where}",
        ["CarryTheTetherOut"] = "Carry your tether out to the empty side: {where}",
        ["GrabTheTetherAndCarryItOut"] = "Grab the tether and carry it out: {where}",
    };

    private readonly List<(float At, PartyRole Role, Func<Vector2?> To, string Label, float? Due, bool ArriveJustInTime)> orders = [];

    private void ScheduleOrdersDueByTheNextOne(PartyRole player)
    {
        foreach (var order in orders)
        {
            var next = orders.Where(o => o.Role == order.Role && o.At > order.At && o.Label != order.Label).Select(o => o.At)
                .DefaultIfEmpty(TowerTimes[^1] + 1f).Min();
            var deadline = order.Due ?? (order.Role == player && next - order.At > 1f ? next - 0.1f : next + 0.05f);
            var (role, to) = (order.Role, order.To);
            ai.Move(order.At, () => AiMove.Single(role, to()), jitter: 0f, arrivalTime: order.ArriveJustInTime ? deadline - 0.4f : null, deadline: deadline, order: order.Label, previewAt: order.Label == nameof(CarryTheTetherOut) ? TowerSpawnTimes[0] + 0.4f : null,
                reaction: order.Label switch
                {
                    nameof(GrabTheTetherAndCarryItOut) => BotReaction.Quick,
                    nameof(WaitForYourTurn) => BotReaction.Quick,
                    _ => null,
                });
        }
    }

    private static Vector2 Polar(float bearing, float radius)
    {
        var p = TopNativeConstants.Polar(bearing, radius);
        return new Vector2(p.X, p.Z);
    }

    private static float Bearing(Vector2 p) => TopNativeConstants.BearingDegrees(new Vector3(p.X, 0, p.Y));

    private void GatherSouth()
    {
        for (var i = 0; i < Priority.Length; i++)
            Go(1f, Priority[i], Polar(176f + i, StackRadius + (i % 2) * 0.6f), nameof(GatherSouth));
    }

    private void ThreesStepInFront()
    {
        var threes = state.Numbers.WithNumber(3, Priority);
        for (var i = 0; i < threes.Count; i++) Go(NumbersAt + 0.3f, threes[i], InFrontForTheFirstTethers(threes[i]), nameof(ThreesStepInFront));
    }

    private Vector2 InFrontForTheFirstTethers(PartyRole three) => Polar(state.Numbers.WithNumber(3, Priority)[0] == three ? 174f : 186f, FrontRadius);

    private IReadOnlyList<PartyRole> TowerTakers(int set) => state.Numbers.WithNumber(set + 1, Priority);
    private IReadOnlyList<PartyRole> TetherTakers(int set) => state.Numbers.WithNumber((set + 2) % 4 + 1, Priority);
    private IReadOnlyList<int> TowerCardinals(int set) => state.TowerSets[set].Select(Cardinal).ToArray();
    private IReadOnlyList<int> EmptyCardinals(int set) => Enumerable.Range(0, 4).Where(c => !TowerCardinals(set).Contains(c)).ToArray();

    private static Vector2 TowerSpot(int spot) => Polar(SpotBearings[spot], SpotRadius);
    private static Vector2 TetherSpot(int cardinal) => Polar(CardinalBearing(cardinal), TetherRadius);
    private Vector2[] WaitingSpots(int set, int spot)
    {
        var cardinal = Cardinal(spot);
        var side = MathF.Sign(SpotBearings[spot] - CardinalBearing(cardinal) is var d && d > 180 ? d - 360 : d);
        var bearing = CardinalBearing(cardinal) - 9f * side;
        return [Polar(bearing, 9.5f), Polar(bearing, 15.5f)];
    }

    private void FirstSet()
    {
        var spots = state.TowerSets[0];
        var start = TowerSpawnTimes[0] + 0.4f;
        var takers = TowerTakers(0);
        for (var i = 0; i < 2; i++) TakeYourTower(0, AroundTheTethers(0, start, takers[i], TowerSpot(spots[i])), takers[i], TowerSpot(spots[i]));
        AssignWaiting(0, TowerTakers(1).ToList(), (role, spot) => WaitForYourTurn(AroundTheTethers(0, start, role, spot), role, spot));
        WaitBetweenTowersForTether(1, start);

        var holders = TetherTakers(0);
        var empties = EmptyCardinals(0);
        for (var i = 0; i < 2; i++)
        {
            var role = holders[i];
            var to = TetherSpot(empties[i]);
            CarryTheTetherOut(FirstCarryAt, role, to);
        }
    }

    private void LaterSet(int set)
    {
        var previous = TowerTimes[set - 1];
        var grabbers = grabPlans[set].Select(g => g.Role).ToArray();
        foreach (var (role, source, _, destination) in grabPlans[set])
        {
            var to = TetherSpot(destination);
            for (var t = 0.1f; t <= InterceptFor; t += InterceptStep)
                GrabTheTetherAndCarryItOut(previous + BlasterAfterTower + t, role, () => InterceptOrCarry(role, source, to, grabbers), TowerTimes[set] - 0.3f);
            plan[role] = to;
        }

        var start = previous + BlasterAfterTower + 0.25f;
        var takers = TowerTakers(set);
        var spots = state.TowerSets[set];
        for (var i = 0; i < 2; i++) TakeYourTower(set, AroundTheTethers(set, start, takers[i], TowerSpot(spots[i])), takers[i], TowerSpot(spots[i]));
        var oldHolders = TetherTakers(set - 1);
        var waiting = oldHolders.ToList();
        if (set < 3) WaitBetweenTowersForTether(set + 1, start);
        else waiting.AddRange(TowerTakers(set - 1));
        AssignWaiting(set, waiting, (role, spot) => WaitForYourTurn(AroundTheTethers(set, oldHolders.Contains(role) ? RelievedOfTheTether(set, role) : start, role, spot), role, spot));
    }

    private float AroundTheTethers(int set, float at, PartyRole role, Vector2 to)
    {
        if (!plan.TryGetValue(role, out var here)) return at;
        var tethers = TethersOnTheMove(set, role);
        bool Clear(PlannedWalk walk, float room) => new[] { 0f, SlowestStart / 2f, SlowestStart }
            .All(late => walk.IsClear(at, walk.Arrives + late, late, (time, me) => tethers.Any(tether => tether(time) is { } holder && IsOnTheWayTo(holder, me, room))));
        var detours = Enumerable.Range(0, 16).SelectMany(i => new[] { 4f, 9f, 13f, 18.5f }.Select(r => Polar(i * 22.5f, r))).Prepend(here);
        var ways = detours.SelectMany(via => new[] { 0f, 0.5f, 1f, 1.5f, 2f, 2.5f }.Select(pause => new PlannedWalk(at + pause, [here, via, to])))
            .Where(walk => walk.Arrives + SlowestStart < TowerTimes[set] - 0.8f)
            .OrderBy(walk => walk.Arrives).ToList();
        var way = ways.FirstOrDefault(w => Clear(w, 2f * ClearOfATether)) ?? ways.FirstOrDefault(w => Clear(w, ClearOfATether));
        if (way is null) return at;
        if (way.Points[1] == here) return way.Leaves;
        StepAroundTheTethers(way.Leaves, role, way.Points[1]);
        return new PlannedWalk(way.Leaves, [here, way.Points[1]]).Arrives + PauseAtTheDetour;
    }

    private static bool IsOnTheWayTo(Vector2 holder, Vector2 me, float room)
        => Vector2.Distance(me, Vector2.Normalize(holder) * Math.Clamp(Vector2.Dot(me, Vector2.Normalize(holder)), 0f, holder.Length())) < room;

    private (float At, Vector2 Where) TakenOver(int set, (PartyRole Role, int Source, int Side, int Destination) grab)
    {
        var held = TetherSpot(grab.Source);
        var along = Vector2.Normalize(held);
        var waits = IdleSpotForGrabber(set - 1, grab.Source, grab.Side);
        var where = along * Math.Clamp(Vector2.Dot(waits, along), MinGrabRadius, held.Length() - GrabShortOfHolder);
        return (TowerTimes[set - 1] + BlasterAfterTower + GrabberReacts + Vector2.Distance(waits, where) / AiManager.RunSpeed, where);
    }

    private float RelievedOfTheTether(int set, PartyRole oldHolder)
    {
        var source = EmptyCardinals(set - 1)[TetherTakers(set - 1)[0] == oldHolder ? 0 : 1];
        return TakenOver(set, grabPlans[set].First(g => g.Source == source)).At;
    }

    private IReadOnlyList<Func<float, Vector2?>> TethersOnTheMove(int set, PartyRole walker)
    {
        if (set == 0)
            return TetherTakers(0).Where(r => r != walker).Select(r => (Func<float, Vector2?>)(t => t < TethersAt - 0.3f ? null : InFrontForTheFirstTethers(r))).ToList();
        var oldHolders = TetherTakers(set - 1);
        var oldCardinals = EmptyCardinals(set - 1);
        return grabPlans[set].Select(grab =>
        {
            var held = TetherSpot(grab.Source);
            var (taken, takenAt) = TakenOver(set, grab);
            var carriedTo = TetherSpot(grab.Destination);
            var mine = oldHolders[0] == walker && oldCardinals[0] == grab.Source || oldHolders[1] == walker && oldCardinals[1] == grab.Source;
            return (Func<float, Vector2?>)(t => t < taken ? mine ? null : held
                : Vector2.Lerp(takenAt, carriedTo, Math.Clamp((t - taken) * AiManager.RunSpeed / Vector2.Distance(takenAt, carriedTo), 0f, 1f)));
        }).ToList();
    }

    private void WaitBetweenTowersForTether(int set, float at)
    {
        var oldCardinals = EmptyCardinals(set - 1);
        var newCardinals = EmptyCardinals(set);
        var grabbers = TetherTakers(set);
        var swapped = Sweep(oldCardinals[0], newCardinals[1]) + Sweep(oldCardinals[1], newCardinals[0])
                      < Sweep(oldCardinals[0], newCardinals[0]) + Sweep(oldCardinals[1], newCardinals[1]);
        var grabs = new (PartyRole, int, int, int)[2];
        for (var i = 0; i < 2; i++)
        {
            var role = grabbers[i];
            var source = oldCardinals[swapped ? 1 - i : i];
            var side = SideCardinal(source, oldCardinals[swapped ? i : 1 - i], plan[role]);
            grabs[i] = (role, source, side, newCardinals[i]);
            var spot = IdleSpotForGrabber(set - 1, source, side);
            WaitToGrabTheTether(AroundTheTethers(set - 1, at, role, spot), role, spot);
        }
        grabPlans[set] = grabs;
    }

    private Vector2 IdleSpotForGrabber(int towerSet, int source, int side)
    {
        var towers = TowerCardinals(towerSet);
        if ((towers[0] - towers[1] + 4) % 4 == 2)
            return Polar(CardinalBearing(side) + BehindTowerOffset * MathF.Sign(AngleDelta(CardinalBearing(side), CardinalBearing(source))), BehindTowerRadius);
        var between = CardinalBearing(towers[0]) + AngleDelta(CardinalBearing(towers[0]), CardinalBearing(towers[1])) / 2f;
        return Polar(between + BetweenTowersOffset * MathF.Sign(AngleDelta(between, CardinalBearing(side))), BetweenTowersRadius);
    }

    private Vector2? InterceptOrCarry(PartyRole role, int source, Vector2 destination, PartyRole[] grabbers)
    {
        if (world.Party.Get(role) is not { } me) return null;
        if (me.HasTetherInSlot0(TopNativeConstants.TetherId.Blaster)) return destination;
        var holder = world.Party.ActiveMembers()
            .Where(m => m.HasTetherInSlot0(TopNativeConstants.TetherId.Blaster) && m is ISimPartyMember pm && !grabbers.Contains(pm.Role))
            .Select(m => new Vector2(m.Position.X, m.Position.Z))
            .OrderBy(p => MathF.Abs(AngleDelta(Bearing(p), CardinalBearing(source))))
            .Cast<Vector2?>().FirstOrDefault();
        if (holder is not { } h || h.Length() < MinGrabRadius + 0.5f) return destination;
        var along = Vector2.Normalize(h);
        var mine = new Vector2(me.Position.X, me.Position.Z);
        var reach = Math.Clamp(Vector2.Dot(mine, along), MinGrabRadius, MathF.Max(MinGrabRadius, h.Length() - GrabShortOfHolder));
        return along * reach;
    }

    private static int Sweep(int from, int to) => Math.Min((from - to + 4) % 4, (to - from + 4) % 4);
    private static int SideCardinal(int source, int otherTether, Vector2 from)
    {
        var candidates = new[] { (source + 1) % 4, (source + 3) % 4 }.Where(c => c != otherTether).ToArray();
        return candidates.OrderBy(c => MathF.Abs(AngleDelta(Bearing(from), CardinalBearing(c)))).First();
    }

    private void AssignWaiting(int set, List<PartyRole> waiting, Action<PartyRole, Vector2> route)
    {
        var spots = state.TowerSets[set];
        var free = new List<Vector2>[] { WaitingSpots(set, spots[0]).ToList(), WaitingSpots(set, spots[1]).ToList() };
        foreach (var role in Priority.Where(waiting.Contains))
        {
            var from = plan.TryGetValue(role, out var p) ? p : Polar(180f, StackRadius);
            var pick = Enumerable.Range(0, 2).Where(i => free[i].Count > 0)
                .OrderBy(i => MathF.Abs(AngleDelta(Bearing(from), CardinalBearing(Cardinal(spots[i]))))).First();
            var spot = free[pick][0];
            free[pick].RemoveAt(0);
            route(role, spot);
        }
    }

    private void TakeYourTower(int set, float at, PartyRole role, Vector2 to) => Go(at, role, to, nameof(TakeYourTower), TowerTimes[set] - 0.1f);
    private void StepAroundTheTethers(float at, PartyRole role, Vector2 to) => Go(at, role, to, nameof(StepAroundTheTethers));
    private void WaitForYourTurn(float at, PartyRole role, Vector2 to) => Go(at, role, to, nameof(WaitForYourTurn));
    private void WaitToGrabTheTether(float at, PartyRole role, Vector2 to) => Go(at, role, to, nameof(WaitToGrabTheTether));
    private void CarryTheTetherOut(float at, PartyRole role, Vector2 to) => Go(at, role, to, nameof(CarryTheTetherOut), TowerTimes[0] - 0.1f, arriveJustInTime: true);

    private void GrabTheTetherAndCarryItOut(float at, PartyRole role, Func<Vector2?> to, float due)
        => orders.Add((at, role, to, nameof(GrabTheTetherAndCarryItOut), due, false));

    private void Go(float at, PartyRole role, Vector2 to, string label, float? due = null, bool arriveJustInTime = false)
    {
        orders.Add((at, role, () => to, label, due, arriveJustInTime));
        plan[role] = to;
    }

    private void TakeStolenTethersBack(int set)
    {
        var takers = TetherTakers(set);
        var empties = EmptyCardinals(set);
        ai.KeepTethers(new TetherDuty(TopNativeConstants.TetherId.Blaster, set == 0 ? TethersAt : TowerTimes[set - 1] + BlasterAfterTower, TowerTimes[set])
        {
            Holders = () => takers,
            GrabbedBy = set == 0 ? TethersAt + 0.5f : TowerTimes[set - 1] + BlasterAfterTower + InterceptFor,
            Spot = (role, _) => TetherSpot(empties[takers[0] == role ? 0 : 1]),
            StillWorksAt = (_, spot) => state.TowerSets[set].SelectMany(t => WaitingSpots(set, t).Append(TowerSpot(t))).All(p => Vector2.Distance(p, spot) > BlasterRadius + 0.5f),
        });
    }

    private static float AngleDelta(float from, float to) => ((to - from) % 360f + 540f) % 360f - 180f;
}
