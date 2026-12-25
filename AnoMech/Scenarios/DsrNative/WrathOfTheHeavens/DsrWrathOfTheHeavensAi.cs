using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.DsrNative.DsrP5Constants;

namespace AnoMech.Scenarios.DsrNative.WrathOfTheHeavens;

public sealed class DsrWrathOfTheHeavensAi : IScenarioAi<DsrWrathOfTheHeavensState>
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";

    private const float W = DsrWrathOfTheHeavensScenario.Wrath;
    private static readonly float[] PlainWallBearings = [66f, 78f, 90f, 102f, 114f];
    private const float PlainWallRadius = 18.5f;
    private const float TetherWallRadius = 19f;
    private const float DefamationBearing = -60f;
    private const float DefamationRadius = 20f;
    private static readonly float[] PlainWallOffsets = [-34.5f, -11.5f, 11.5f, 34.5f];
    private static readonly float[] MarkedWallOffsets = [-30f, 0f, 30f];
    private const float ProteanRadius = 15f;
    private const float DivebombAngle = 180f;
    private const float LiquidHeavenArc = 45f;
    private static readonly float[] EruptionWalkRadii = [16f, 13.5f, 11f];
    private const float LiquidHeavenWalkStep = 20f;
    private const float LiquidHeavenWalkRadius = 17f;
    private const float EruptionWalkStep = 20f;
    private const float EmptyDimensionResolves = W + 28.9f;
    private const float WallRadius = 19f;
    private const float CentreHuddleRadius = 1.2f;
    private static readonly Vector2[] Huddle = [new(5f, -2.5f), new(5f, 0f), new(5f, 2.5f), new(6f, -1.25f), new(6f, 1.25f), new(4f, 0f)];
    private static readonly Vector2 LightningSpot = new(13.5f, 3.5f);
    private static readonly Vector2 AfterLightning = new(6f, 1.8f);

    private DsrWrathOfTheHeavensState state = null!;
    private SimWorld world = null!;
    private readonly Dictionary<PartyRole, float> proteanAngle = [];

    public void Run(DsrWrathOfTheHeavensState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        proteanAngle.Clear();
        routeVersions.Clear();
        AssignProteanAngles();
        var ai = new AiManager(world, BotReaction.Read);

        ai.Move(0.3f, () => AiMove.Create(MainTankSouthPartyNorth()).NaturalOrder());
        ai.Move(W + 0.3f, () => AiMove.Create(Stacked(new Vector2(0f, -2f))).NaturalOrder());
        ai.Move(W + 10.0f, () => AiMove.Create(SpreadForTethersDefamationAndTwisters()).NaturalOrder(), jitter: 0f, sprint: true);
        world.Events.Add(W + 16.05f, () => NavigateTwisters(ProteanSpots()));
        world.Events.Add(W + 16.05f, () => NavigateTwisters(ClockwiseMarkedSpots(1)));
        world.Events.Add(W + 16.95f, () => NavigateTwisters(ClockwiseMarkedSpots(2)));
        world.Events.Add(W + 17.85f, () => NavigateTwisters(ClockwiseMarkedSpots(3)));
        ai.Move(W + 22.3f, () => AiMove.Create(UnbaitedToCentre()).NaturalOrder(), jitter: 0f);
        ai.Move(DsrWrathOfTheHeavensScenario.CauterizeCast + 0.15f, () => AiMove.Create(DivebombToCentre()).NaturalOrder(), jitter: 0f, reaction: BotReaction.Tight);
        var eruption = EruptionDrops();
        for (var i = 0; i < DsrWrathOfTheHeavensScenario.EruptionCasts.Length; i++)
        {
            var next = i + 1 < eruption.Count ? eruption[i + 1] : FinalSpot(state.Eruptions);
            ai.Move(MathF.Max(DsrWrathOfTheHeavensScenario.EruptionCasts[i] + 0.05f, state.Eruptions == state.Divebomb ? DsrWrathOfTheHeavensScenario.CauterizeCast + .15f : 0), () => AiMove.Create(Only(state.Eruptions, next)).NaturalOrder(), jitter: 0f, sprint: true, deadline: EmptyDimensionResolves, reaction: i == 0 && state.Eruptions != state.Divebomb ? BotReaction.Tight : BotReaction.None);
        }
        var liquid = LiquidHeavenDrops();
        for (var i = 0; i < DsrWrathOfTheHeavensScenario.LiquidHeavenDrops.Length; i++)
        {
            var next = i + 1 < liquid.Count ? liquid[i + 1] : FinalSpot(state.LiquidHeaven);
            ai.Move(DsrWrathOfTheHeavensScenario.LiquidHeavenDrops[i] + 0.05f, () => AiMove.Create(Only(state.LiquidHeaven, next)).NaturalOrder(), jitter: 0f, sprint: true, deadline: EmptyDimensionResolves, reaction: BotReaction.Tight);
        }
        ai.Move(W + 27.0f, () => AiMove.Create(UnbaitedUnderWarrior()).NaturalOrder(), jitter: 0f, sprint: true, deadline: EmptyDimensionResolves, reaction: BotReaction.Prepared);
        ai.Move(DsrWrathOfTheHeavensScenario.ThunderstruckEnds + 0.3f, () => AiMove.Create(LightningBackUnderWarrior()).NaturalOrder(), jitter: 0f);
        ai.Move(W + 37.0f, () => AiMove.Create(TankbusterPositions(false)).NaturalOrder(), jitter: 0, sprint: true);
        ai.Move(77.6f, () => AiMove.Create(TankbusterPositions(true)).NaturalOrder(), jitter: 0, sprint: true);
    }

    private readonly Dictionary<PartyRole, int> routeVersions = [];

    private void NavigateTwisters(Vector2?[] spots)
    {
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (spots[(int)role] is not { } goal || world.Party.Get(role) is not { } member || !member.IsAlive() || !world.Party.IsBotDriven(member)) continue;
            var version = routeVersions.GetValueOrDefault(role) + 1;
            routeVersions[role] = version;
            var start = Planar.Flat(member.Position);
            var hazards = state.Twisters.Select(t => t.Hazard).ToArray();
            var clockwise = state.Marked.Contains(role);
            IReadOnlyList<Vector2>? RouteTo(Vector2 target)
            {
                var planned = TimedCircleRoute.Plan(start, target, world.Events.Elapsed, AiManager.SprintSpeed, hazards, clockwise, minRadius: clockwise ? 12f : 0f);
                if (planned == null) return null;
                var previous = start;
                var arrival = world.Events.Elapsed;
                foreach (var point in planned)
                {
                    arrival += Vector2.Distance(previous, point) / AiManager.SprintSpeed + .04f;
                    previous = point;
                }
                return arrival <= WrathTwister.Expiration - .05f ? planned : null;
            }
            var route = RouteTo(goal);
            if (route == null)
            {
                foreach (var radius in new[] { 16f, 14f, 17f, 13f })
                {
                    var adjusted = Vector2.Normalize(goal) * radius;
                    if (Vector2.Distance(adjusted, goal) > 2.5f) continue;
                    route = RouteTo(adjusted);
                    if (route != null) break;
                }
            }
            if (route == null)
            {
                member.MoveTo(member.Position);
                DiagnosticLog.Warn($"[Wrath] No safe route before spreads for {role}: {start} -> {goal}");
                continue;
            }
            DiagnosticLog.Info($"[Wrath] Route {role}: {start} -> {string.Join(" -> ", route)}; {(route.Count > 1 || route[^1] != goal ? "hazard detour selected" : "direct")}");
            ((ISimPartyMember)member).UseSprint(6);
            void Walk(int index)
            {
                if (routeVersions.GetValueOrDefault(role) != version || !member.IsAlive() || !world.Party.IsBotDriven(member) || index >= route.Count) return;
                var next = route[index];
                if (!TimedCircleRoute.SegmentClear(Planar.Flat(member.Position), next, world.Events.Elapsed, AiManager.SprintSpeed, state.Twisters.Select(t => t.Hazard).ToArray()))
                {
                    DiagnosticLog.Info($"[Wrath] Hazard changed on route for {role}; replanning");
                    NavigateTwisters(Only(role, goal));
                    return;
                }
                var duration = Vector2.Distance(Planar.Flat(member.Position), next) / AiManager.SprintSpeed;
                member.MoveTo(new(next.X, 0, next.Y), speed: AiManager.SprintSpeed);
                world.Events.Add(duration + .02f, () => Walk(index + 1));
            }
            Walk(0);
            if (route[^1] != goal)
                world.Events.Add(MathF.Max(0, WrathTwister.Expiration - world.Events.Elapsed), () =>
                {
                    if (routeVersions.GetValueOrDefault(role) != version || !world.Party.IsBotDriven(member)) return;
                    routeVersions[role]++;
                    member.MoveTo(new(goal.X, 0, goal.Y), speed: AiManager.SprintSpeed);
                });
        }
    }

    private float DragonFromWarrior => state.MageOnDragonSide ? 180f : 0f;

    private float PlainWall => DragonFromWarrior + 90f;

    private float MarkedWall => DragonFromWarrior + 270f;

    private void AssignProteanAngles()
    {
        proteanAngle[state.Defamation] = Signed(state.DragonBearing + 330f - state.WarriorBearing);
        proteanAngle[state.Tethered[0]] = Signed(state.DragonBearing + 270f - state.WarriorBearing);
        proteanAngle[state.Tethered[1]] = Signed(state.DragonBearing + 220f - state.WarriorBearing);
        foreach (var (role, i) in state.Plain.OrderBy(r => r).Select((r, i) => (r, i)))
            proteanAngle[role] = PlainWall + PlainWallOffsets[i];
        proteanAngle[state.Divebomb] = DivebombAngle;
    }

    private static Vector2?[] TankbusterPositions(bool afterHeel)
    {
        var spots = Stacked(new Vector2(0, -4));
        spots[(int)PartyRole.MainTank] = afterHeel ? new(-6, 0) : new(-2, 4);
        spots[(int)PartyRole.OffTank] = new(2, 4);
        return spots;
    }

    private static Vector2?[] MainTankSouthPartyNorth()
    {
        var spots = Stacked(new Vector2(0f, -4f));
        spots[(int)PartyRole.MainTank] = new Vector2(0f, 4f);
        return spots;
    }

    private Vector2?[] SpreadForTethersDefamationAndTwisters()
    {
        var spots = new Vector2?[8];
        spots[(int)state.Tethered[0]] = DragonFrame(DsrWrathOfTheHeavensState.DragoonOffset + 180f, TetherWallRadius);
        spots[(int)state.Tethered[1]] = DragonFrame(180f - DsrWrathOfTheHeavensState.DragoonOffset, TetherWallRadius);
        spots[(int)state.Defamation] = DragonFrame(DefamationBearing, DefamationRadius);
        var plain = state.Plain.Append(state.Divebomb).OrderBy(r => r).ToList();
        for (var i = 0; i < plain.Count; i++)
            spots[(int)plain[i]] = DragonFrame(PlainWallBearings[i], PlainWallRadius);
        return spots;
    }

    private Vector2?[] ProteanSpots()
    {
        var spots = new Vector2?[8];
        foreach (var (role, angle) in proteanAngle)
            if (!state.Marked.Contains(role)) spots[(int)role] = ProteanSpot(role, angle);
        return spots;
    }

    private Vector2?[] ClockwiseMarkedSpots(int step)
    {
        var spots = new Vector2?[8];
        spots[(int)state.Defamation] = DragonFrame(300f + 30f * step / 3f, step == 3 ? ProteanRadius : PlainWallRadius);
        spots[(int)state.Tethered[0]] = DragonFrame(210f + 60f * step / 3f, step == 3 ? ProteanRadius : PlainWallRadius);
        spots[(int)state.Tethered[1]] = DragonFrame(150f + 70f * step / 3f, step == 3 ? ProteanRadius : PlainWallRadius);
        return spots;
    }

    private Vector2 ProteanSpot(PartyRole role, float angle)
    {
        if (role == state.Divebomb) return WarriorFrame(WallRadius, angle);
        return WarriorFrame(ProteanRadius, angle);
    }

    private Vector2?[] UnbaitedToCentre()
    {
        var spots = new Vector2?[8];
        foreach (var (role, angle) in proteanAngle)
            if (!IsBaiter(role) && role != state.Divebomb)
                spots[(int)role] = WarriorFrame(CentreHuddleRadius, angle);
        return spots;
    }

    private Vector2?[] DivebombToCentre() => state.Divebomb == state.Eruptions ? new Vector2?[8] : Only(state.Divebomb, WarriorFrame(CentreHuddleRadius, DivebombAngle));

    private Vector2?[] UnbaitedUnderWarrior()
    {
        var spots = new Vector2?[8];
        foreach (var role in Enum.GetValues<PartyRole>().Where(r => !IsBaiter(r)))
            spots[(int)role] = FinalSpot(role);
        return spots;
    }

    private Vector2?[] LightningBackUnderWarrior()
    {
        var spots = new Vector2?[8];
        foreach (var role in state.Lightning)
            spots[(int)role] = Local(new Vector2(AfterLightning.X, LightningSide(role) * AfterLightning.Y));
        return spots;
    }

    private Vector2?[] MainTankAcrossFromParty() => Only(PartyRole.MainTank, WarriorFrame(4f, 180f));

    private bool IsBaiter(PartyRole role) => role == state.Eruptions || role == state.LiquidHeaven;

    private List<Vector2> EruptionDrops()
    {
        var start = proteanAngle[state.Eruptions];
        var awayFromWarrior = Signed(MarkedWall) > 0f ? 1f : -1f;
        var spots = new List<Vector2> { ProteanSpot(state.Eruptions, start) };
        for (var k = 1; k <= EruptionWalkRadii.Length; k++)
            spots.Add(WarriorFrame(EruptionWalkRadii[k - 1], start + awayFromWarrior * EruptionWalkStep * k));
        return spots;
    }

    private List<Vector2> LiquidHeavenDrops() => WalkTowardTheWarriorEnd(state.LiquidHeaven, PlainWall, LiquidHeavenWalkStep, LiquidHeavenWalkRadius, LiquidHeavenArc, 5);

    private List<Vector2> WalkTowardTheWarriorEnd(PartyRole baiter, float wall, float step, float radius, float arc, int drops)
    {
        var start = proteanAngle[baiter];
        var offset = Signed(start - wall);
        var direction = Signed(wall) > 0f ? -1f : 1f;
        var spots = new List<Vector2> { ProteanSpot(baiter, start) };
        for (var k = 1; k < drops; k++)
            spots.Add(WarriorFrame(radius, wall + Math.Clamp(offset + direction * step * k, -arc, arc)));
        return spots;
    }

    private Vector2 FinalSpot(PartyRole role)
    {
        if (state.Lightning.Contains(role))
            return Local(new Vector2(LightningSpot.X, LightningSide(role) * LightningSpot.Y));
        if (IsBaiter(role))
        {
            var last = WarriorLocal(role == state.Eruptions ? EruptionDrops()[^1] : LiquidHeavenDrops()[^1]);
            return Local(new Vector2(Math.Clamp(last.X, 4.5f, 7.5f), Math.Clamp(last.Y, -3f, 3f)));
        }
        var huddled = Enum.GetValues<PartyRole>().Where(r => !IsBaiter(r) && !state.Lightning.Contains(r)).ToList();
        return Local(Huddle[huddled.IndexOf(role)]);
    }

    private float LightningSide(PartyRole role)
    {
        var first = state.Lightning.OrderBy(r => IsBaiter(r) ? 0 : 1).ThenBy(r => r).First();
        var firstSide = IsBaiter(first) ? BaitSide(first) : 1f;
        return role == first ? firstSide : -firstSide;
    }

    private float BaitSide(PartyRole role)
    {
        var last = WarriorLocal(role == state.Eruptions ? EruptionDrops()[^1] : LiquidHeavenDrops()[^1]);
        return last.Y < 0f ? -1f : 1f;
    }

    private Vector2 DragonFrame(float relativeBearing, float radius) => Planar.Flat(AtBearing(state.DragonBearing + relativeBearing, radius));

    private Vector2 WarriorFrame(float radius, float angle) => Planar.Flat(AtBearing(state.WarriorBearing + angle, radius));

    private Vector2 Local(Vector2 frame)
    {
        var u = Planar.Flat(AtBearing(state.WarriorBearing, 1f));
        var v = Planar.Flat(AtBearing(state.WarriorBearing + 90f, 1f));
        return u * frame.X + v * frame.Y;
    }

    private Vector2 WarriorLocal(Vector2 world2)
    {
        var u = Planar.Flat(AtBearing(state.WarriorBearing, 1f));
        var v = Planar.Flat(AtBearing(state.WarriorBearing + 90f, 1f));
        return new Vector2(Vector2.Dot(world2, u), Vector2.Dot(world2, v));
    }

    private static float Signed(float angle) => ((angle + 180f) % 360f + 360f) % 360f - 180f;

    private static Vector2?[] Only(PartyRole role, Vector2 spot)
    {
        var spots = new Vector2?[8];
        spots[(int)role] = spot;
        return spots;
    }

    private static Vector2?[] Stacked(Vector2 centre) =>
        Enumerable.Range(0, 8).Select(i => (Vector2?)(centre + new Vector2(0.5f * (i % 3 - 1), 0.5f * (i / 3 - 1)))).ToArray();

}
