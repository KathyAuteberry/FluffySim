using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.DsrNative.Nidhogg.DsrNidhoggState;
using static AnoMech.Core.Game.Planar;

namespace AnoMech.Scenarios.DsrNative.Nidhogg;

public sealed class DsrNidhoggAi : IScenarioAi<DsrNidhoggState>, ILearnTexts
{
    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["MainTankNorthPartySouth"] = "Main tank north, everyone else south: {where}",
        ["ClaimDiveSpotsByNumber"] = "Claim your dive spot by number: {where}",
        ["DiveSpotsAndNorthStack"] = "First dives on their spots, everyone else stacks north: {where}. Arrows face east",
        ["WaitOnTowerBearingsForFirstWheel"] = "Wait on your tower's line for the first wheel: {where}",
        ["SoakDiveTowers"] = "Soak your dive tower: {where}",
        ["BaitGeirskoguls"] = "Bait Geirskogul outside your tower: {where}",
        ["EvenDiveSpots"] = "Second dives on their spots: {where}. Arrows face east",
        ["BaitersToNorthStack"] = "Back to the north stack: {where}",
        ["EvenDiversToNorthStack"] = "Leave your tower and join the north stack: {where}",
        ["OddDiveSpots"] = "Third dives on their spots: {where}. Arrows face east",
        ["MainTankNorthWest"] = "Main tank north-west: {where}",
        ["PartyNorthBehindMainTank"] = "Once the tank has been hit, party north: {where}",
        ["PrepareDrachenlance"] = "Line up for Drachenlance: {where}",
        ["SidestepDrachenlance"] = "Side-step Drachenlance, stay in melee range: {where}",
        ["DodgeDrachenlance"] = "Dodge Drachenlance: {where}",
        ["SoakFourTowers"] = "Soak your tower: {where}",
        ["BaitFourTowerGeirskoguls"] = "Bait Geirskogul from your tower: {where}",
        ["CollapseEastOrWestAndTanksIntercept"] = "Collapse east or west, tanks take the soul tethers: {where}",
        ["InvulnTheSoulTethers"] = "Soul Tether: use {action} before it hits you",
        ["NorthStackForDrachenlance"] = "Stack north for the last Drachenlance: {where}",
    };

    public float ReachFor(string label) => label switch
    {
        "BaitGeirskoguls" or "BaitersToNorthStack" or "EvenDiveSpots" or "EvenDiversToNorthStack" => 1.25f,
        "WaitOnTowerBearingsForFirstWheel" or "PartyNorthBehindMainTank" => 1f,
        "MainTankNorthWest" => 0.8f,
        "BaitFourTowerGeirskoguls" => 0.6f,
        "SoakDiveTowers" or "DiveSpotsAndNorthStack" or "OddDiveSpots" or "SidestepDrachenlance" => 0.5f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    public string Name => "Elemental – Easthogg";
    public string Group => "Elemental";

    private const float FacingEast = MathF.PI / 2f;
    private const float OddDiveRadius = 6.7f;
    private const float EvenDiveRadius = 10f;
    private const float ThirdsClaimRadius = 10f;
    private const float InsideWheelRadius = 3.5f;
    private const float OutsideWheelRadius = 10f;
    private const float TowerEdge = 3.5f;
    private const float BaitBeyondTower = 4f;
    private const float FourTowerBaitRadius = 16f;
    private const float FourTowerDodgeRadius = 15f;
    private const float SoulTetherSourceMargin = 3.5f;
    private static readonly Vector2 MainTankSpot = new(0f, -6f);
    private static readonly Vector2 NorthStack = new(0f, -8f);
    private static readonly Vector2 SouthStack = new(0f, 6f);
    private static readonly Vector2 NorthWestHold = new(-6f, -6f);
    private const float DrachenlanceEdgeMargin = 0.8f;
    private static readonly float[] OddDiveBearings = [270f, 180f, 90f];
    private static readonly float[] EvenDiveBearings = [315f, 45f];
    private static readonly (PartyRole Anchor, PartyRole Partner)[] FourTowerPairs =
    [
        (PartyRole.CasterDps, PartyRole.OffTank),
        (PartyRole.ShieldHealer, PartyRole.MeleeDpsB),
        (PartyRole.RegenHealer, PartyRole.MeleeDpsA),
        (PartyRole.PhysRangedDps, PartyRole.MainTank),
    ];

    private DsrNidhoggState state = null!;
    private SimWorld world = null!;

    public void Run(DsrNidhoggState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world, BotReaction.Read);

        ai.Move(0.3f, () => AiMove.Create(MainTankNorthPartySouth()).NaturalOrder(), deadline: 14f);

        ai.Move(23.5f, () => AiMove.Create(ClaimDiveSpotsByNumber()).NaturalOrder(), jitter: 0f, deadline: 28f);
        ai.Move(30.5f, () => AiMove.Create(DiveSpotsAndNorthStack(1)).NaturalOrder(), jitter: 0f, deadline: 37.2f);
        world.Events.Add(36.7f, () => FaceArrowsEast(1));
        ai.Move(37.5f, () => AiMove.Create(WaitOnTowerBearingsForFirstWheel(0, 1)).NaturalOrder(), jitter: 0f, sprint: true, deadline: 40.85f);
        ai.Move(41.4f, () => AiMove.Create(SoakDiveTowers(1, 0)).NaturalOrder(), jitter: 0f, sprint: true, deadline: 43.85f);
        ai.Move(44.2f, () => AiMove.Create(BaitGeirskoguls(1)).NaturalOrder(), jitter: 0f, sprint: true, deadline: 46.45f, reaction: BotReaction.Prepared);
        ai.Move(44.2f, () => AiMove.Create(EvenDiveSpots()).NaturalOrder(), jitter: 0f, sprint: true, deadline: 47.2f, previewAt: 38f, reaction: BotReaction.Prepared);
        world.Events.Add(46.7f, () => FaceArrowsEast(2));
        ai.Move(47.45f, () => AiMove.Create(BaitersToNorthStack(1)).NaturalOrder(), jitter: 0f, sprint: true, deadline: 50.9f, previewAt: 45.5f, reaction: BotReaction.Tight);

        ai.Move(47.5f, () => AiMove.Create(EvenDiversToNorthStack()).NaturalOrder(), jitter: 0f, sprint: true, deadline: 50.9f, reaction: BotReaction.Tight);
        ai.Move(47.5f, () => AiMove.Create(SoakDiveTowers(2, null)).NaturalOrder(), jitter: 0f, sprint: true, deadline: 53.85f, reaction: BotReaction.Tight);
        ai.Move(53.95f, () => AiMove.Create(BaitGeirskoguls(2)).NaturalOrder(), jitter: 0f, sprint: true, deadline: 56.45f, reaction: BotReaction.Prepared);
        ai.Move(53.95f, () => AiMove.Create(OddDiveSpots(3)).NaturalOrder(), jitter: 0f, sprint: true, deadline: 58.2f, previewAt: 48f, reaction: BotReaction.Prepared);
        world.Events.Add(57.7f, () => FaceArrowsEast(3));
        ai.Move(56.6f, () => AiMove.Create(BaitersToNorthStack(2)).NaturalOrder(), jitter: 0f, sprint: true, deadline: 58.95f, previewAt: 55f, reaction: BotReaction.Tight);

        ai.Move(59.1f, () => AiMove.Create(WaitOnTowerBearingsForFirstWheel(1, 3)).NaturalOrder(), jitter: 0f, sprint: true, deadline: 62.35f);
        ai.Move(62.5f, () => AiMove.Create(SoakDiveTowers(3, 1)).NaturalOrder(), jitter: 0f, sprint: true, deadline: 64.85f);
        ai.Move(65.6f, () => AiMove.Create(BaitGeirskoguls(3)).NaturalOrder(), jitter: 0f, sprint: true, deadline: 67.45f);
        ai.Move(67.6f, () => AiMove.Create(MainTankNorthWest()).NaturalOrder(), jitter: 0f, sprint: true, deadline: 72f, reaction: BotReaction.None);
        ai.Move(69.75f, () => AiMove.Create(PartyNorthBehindMainTank()).NaturalOrder(), jitter: 0f, sprint: true, deadline: 72f, previewAt: 67.6f, reaction: BotReaction.Prepared);
        ai.Move(72.9f, () => AiMove.Create(PrepareDrachenlance()).NaturalOrder(), jitter: 0f, sprint: true, deadline: 74f, previewAt: 70f);

        ai.Move(74.1f, () => AiMove.Create(SidestepDrachenlance()).NaturalOrder(), jitter: 0f, deadline: 76.9f);
        ai.Move(74.3f, () => AiMove.Create(DodgeDrachenlance()).NaturalOrder(), jitter: 0f, sprint: true, deadline: 76.9f);
        ai.Move(77.8f, () => AiMove.Create(SoakFourTowers()).NaturalOrder(), jitter: 0f, sprint: true, deadline: 84f, previewAt: 74.3f);
        ai.Move(84.2f, () => AiMove.Create(BaitFourTowerGeirskoguls()).NaturalOrder(), jitter: 0f, sprint: true, deadline: 86.65f, previewAt: 78f);
        foreach (var at in new[] { 86.8f, 87.6f, 88.6f, 89.3f, 89.6f, 90.2f })
            ai.Move(at, () => AiMove.Create(CollapseEastOrWestAndTanksIntercept()).NaturalOrder(), jitter: 0f, sprint: true, deadline: 91f, reaction: at < 87f ? BotReaction.Prepared : BotReaction.None);
        ai.Order(86.2f, 90.9f, () => InvulnTheSoulTethers());
        ai.Move(91.3f, () => AiMove.Create(MainTankNorthPartySouth()).NaturalOrder(), sprint: true, deadline: 96f);
        ai.Move(110.5f, () => AiMove.Create(NorthStackForDrachenlance()).NaturalOrder(), sprint: true, deadline: 115.3f);
    }

    private static Vector2?[] NorthStackForDrachenlance() => Stacked(NorthStack);

    private Vector2?[] DodgeDrachenlance()
    {
        var spots = Stacked(SidewaysFrom(DrachenlanceFacing()) * 7f);
        spots[(int)PartyRole.MainTank] = null;
        return spots;
    }

    private Vector2?[] SidestepDrachenlance()
    {
        var spots = new Vector2?[8];
        if (world.Party.Get(PartyRole.MainTank) is { } tank)
            spots[(int)PartyRole.MainTank] = ShortestStepClearOfDrachenlance(Flat(tank.Position), DrachenlanceFacing());
        return spots;
    }

    public static Vector2? ShortestStepClearOfDrachenlance(Vector2 from, Vector2 facing)
    {
        var sideways = SidewaysFrom(facing);
        var side = Vector2.Dot(from, sideways) < -1f ? -sideways : sideways;
        var outOfTheCone = Vector2.Normalize(side - facing);
        var clearance = Vector2.Dot(from, outOfTheCone);
        return clearance >= DrachenlanceEdgeMargin ? null : from + outOfTheCone * (DrachenlanceEdgeMargin - clearance);
    }

    private Vector2 DrachenlanceFacing()
    {
        var boss = world.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == 12605);
        return new Vector2(MathF.Sin(boss.Rotation), MathF.Cos(boss.Rotation));
    }

    private static Vector2 SidewaysFrom(Vector2 facing) => new(facing.Y, -facing.X);

    private Vector2?[] PrepareDrachenlance()
    {
        var spots = new Vector2?[8];
        for (var i = 0; i < spots.Length; i++)
        {
            var angle = (i + state.PreparationPattern) % 7;
            spots[i] = new Vector2((angle - 3) * 1.2f, angle == 6 ? -5f : 4f);
        }
        spots[(int)PartyRole.MainTank] = null;
        return spots;
    }

    private static Vector2?[] MainTankNorthPartySouth()
    {
        var spots = Enumerable.Range(0, 8).Select(i => (Vector2?)(SouthStack + new Vector2(0.6f * (i % 3 - 1), 0.6f * (i / 3 - 1)))).ToArray();
        spots[(int)PartyRole.MainTank] = MainTankSpot;
        return spots;
    }

    private Vector2?[] ClaimDiveSpotsByNumber()
    {
        var spots = new Vector2?[8];
        foreach (var (role, i) in state.Line(1).Select((r, i) => (r, i)))
            spots[(int)role] = Flat(AtBearing(OddDiveBearings[i], OddDiveRadius));
        foreach (var (role, i) in state.Line(3).Select((r, i) => (r, i)))
            spots[(int)role] = Flat(AtBearing(OddDiveBearings[i], ThirdsClaimRadius));
        foreach (var (role, i) in state.Line(2).Select((r, i) => (r, i)))
            spots[(int)role] = Flat(AtBearing(EvenDiveBearings[i], EvenDiveRadius));
        return spots;
    }

    private Vector2?[] DiveSpotsAndNorthStack(int line)
    {
        var spots = Stacked(NorthStack);
        foreach (var (role, spot) in OddDiveAssignments(line))
            spots[(int)role] = spot;
        return spots;
    }

    private Vector2?[] OddDiveSpots(int line)
    {
        var spots = new Vector2?[8];
        foreach (var (role, spot) in OddDiveAssignments(line))
            spots[(int)role] = spot;
        return spots;
    }

    private Vector2?[] EvenDiveSpots()
    {
        var spots = new Vector2?[8];
        foreach (var (role, spot) in EvenDiveAssignments())
            spots[(int)role] = spot;
        return spots;
    }

    private IEnumerable<(PartyRole Role, Vector2 Spot)> OddDiveAssignments(int line) =>
        OrderedDivers(line).Select((role, i) => (role, Flat(AtBearing(OddDiveBearings[i], OddDiveRadius))));

    private IEnumerable<(PartyRole Role, Vector2 Spot)> EvenDiveAssignments() =>
        OrderedDivers(2).Select((role, i) => (role, Flat(AtBearing(EvenDiveBearings[i], EvenDiveRadius))));

    private List<PartyRole> OrderedDivers(int line)
    {
        var divers = state.Line(line).ToList();
        if (!state.LineHasArrows(line)) return divers;
        var up = divers.First(r => state.Arrows[r] == DiveArrow.Up);
        var down = divers.First(r => state.Arrows[r] == DiveArrow.Down);
        var circles = divers.Where(r => state.Arrows[r] == DiveArrow.Circle).ToList();
        return line == 2 ? [up, down] : [up, circles[0], down];
    }

    private void FaceArrowsEast(int line)
    {
        foreach (var role in state.Line(line).Where(r => state.Arrows[r] != DiveArrow.Circle))
            if (world.Party.Get(role) is { } member && world.Party.IsBotDriven(member))
                member.SetRotation(FacingEast);
    }

    private IEnumerable<(PartyRole Role, Vector3 Spot)> TowerSoakers(int line)
    {
        var towers = state.DiveTowers[line - 1];
        if (towers.Count == 0) yield break;
        var byX = towers.OrderBy(t => t.Spot.X).ToList();
        var eastTower = byX[^1].Spot;
        var westTower = byX[0].Spot;
        switch (line)
        {
            case 1:
            {
                var soakers = OrderedDivers(3);
                var south = towers.OrderByDescending(t => t.Spot.Z).First().Spot;
                yield return (soakers[0], westTower);
                yield return (soakers[1], south);
                yield return (soakers[2], eastTower);
                break;
            }
            case 2:
            {
                var soakers = OrderedDivers(1);
                yield return (soakers[0], westTower);
                yield return (soakers[2], eastTower);
                break;
            }
            default:
            {
                var even = OrderedDivers(2);
                var south = towers.OrderByDescending(t => t.Spot.Z).First().Spot;
                yield return (even[0], westTower);
                yield return (OrderedDivers(1)[1], south);
                yield return (even[1], eastTower);
                break;
            }
        }
    }

    private Vector2?[] WaitOnTowerBearingsForFirstWheel(int wheel, int line)
    {
        var radius = state.LashFirst[wheel] ? InsideWheelRadius : OutsideWheelRadius;
        var spots = Stacked(new Vector2(0f, -radius));
        foreach (var (role, tower) in TowerSoakers(line))
            spots[(int)role] = Vector2.Normalize(Flat(tower)) * radius;
        return spots;
    }

    private static readonly Vector2 InsideWheelClearOfTheNorthWestCleave = Vector2.Normalize(new Vector2(1f, -2f)) * InsideWheelRadius;

    private Vector2?[] SoakDiveTowers(int line, int? wheel)
    {
        var secondWheelInside = wheel is { } w && !state.LashFirst[w];
        var others = wheel is null ? NorthStack : secondWheelInside ? InsideWheelClearOfTheNorthWestCleave : new Vector2(0f, -OutsideWheelRadius);
        var spots = wheel is null ? new Vector2?[8] : Stacked(others);
        foreach (var (role, tower) in TowerSoakers(line))
        {
            var at = Flat(tower);
            var outward = Vector2.Normalize(at);
            spots[(int)role] = wheel is null
                ? at + outward * 2f
                : secondWheelInside ? outward * MathF.Max(at.Length() - TowerEdge, 1.5f) : at + outward * TowerEdge;
        }
        return spots;
    }

    private Vector2?[] BaitGeirskoguls(int line)
    {
        var spots = new Vector2?[8];
        foreach (var (role, tower) in TowerSoakers(line))
            spots[(int)role] = Flat(tower) + Vector2.Normalize(Flat(tower)) * BaitBeyondTower;
        return spots;
    }

    private Vector2?[] BaitersToNorthStack(int line)
    {
        var spots = new Vector2?[8];
        var tight = Stacked(NorthStack);
        foreach (var (role, _) in TowerSoakers(line))
            spots[(int)role] = tight[(int)role];
        return spots;
    }

    private Vector2?[] EvenDiversToNorthStack()
    {
        var spots = new Vector2?[8];
        var tight = Stacked(NorthStack);
        foreach (var role in state.Line(2))
            spots[(int)role] = tight[(int)role];
        return spots;
    }

    private static Vector2?[] MainTankNorthWest()
    {
        var spots = new Vector2?[8];
        spots[(int)PartyRole.MainTank] = NorthWestHold;
        return spots;
    }

    private static Vector2?[] PartyNorthBehindMainTank()
    {
        var spots = Stacked(new Vector2(0, -5f));
        spots[(int)PartyRole.MainTank] = null;
        return spots;
    }

    private Dictionary<PartyRole, int> FourTowerAssignments()
    {
        var needed = state.TowerSoakers.ToArray();
        var assigned = new Dictionary<PartyRole, int>();
        for (var i = 0; i < FourTowerPairs.Length; i++)
        {
            assigned[FourTowerPairs[i].Anchor] = i;
            needed[i]--;
        }
        for (var i = 0; i < FourTowerPairs.Length; i++)
        {
            if (needed[i] <= 0) continue;
            assigned[FourTowerPairs[i].Partner] = i;
            needed[i]--;
        }
        for (var i = 0; i < FourTowerPairs.Length; i++)
        {
            if (assigned.ContainsKey(FourTowerPairs[i].Partner)) continue;
            var tower = ClockwiseThenCounterThenDiagonal(i).Where(t => needed[t] > 0).Select(t => (int?)t).FirstOrDefault() ?? i;
            assigned[FourTowerPairs[i].Partner] = tower;
            needed[tower]--;
        }
        return assigned;
    }

    private static int[] ClockwiseThenCounterThenDiagonal(int tower) => [(tower + 1) % 4, (tower + 3) % 4, (tower + 2) % 4];

    private Vector2?[] SoakFourTowers()
    {
        var spots = new Vector2?[8];
        foreach (var (role, tower) in FourTowerAssignments())
            spots[(int)role] = Flat(DsrNidhoggState.FourTowerSpot(tower)) + Spread(role);
        return spots;
    }

    private Vector2?[] BaitFourTowerGeirskoguls()
    {
        var spots = new Vector2?[8];
        foreach (var (role, tower) in FourTowerAssignments())
            spots[(int)role] = FourTowerPairs.Any(p => p.Anchor == role)
                ? Flat(AtBearing(DsrNidhoggState.TowerBearings[tower], FourTowerBaitRadius)) + Spread(role)
                : Flat(AtBearing(DsrNidhoggState.TowerBearings[tower], 5f)) + Spread(role);
        return spots;
    }

    private Vector2?[] CollapseEastOrWestAndTanksIntercept()
    {
        var spots = CollapsedEastOrWest();
        foreach (var tether in SoulTethers())
        {
            var role = tether.A!.Position.LengthSquared() < 1f ? PartyRole.MainTank : PartyRole.OffTank;
            if (tether.B == world.Party.Get(role))
                spots[(int)role] = Vector2.Normalize(Flat(DsrNidhoggState.FourTowerSpot(state.QuietTower))) * (role == PartyRole.MainTank ? -2f : 2f);
            else
                spots[(int)role] = SourceEndOfBeam(Flat(tether.A.Position), Flat(tether.B!.Position));
        }
        return spots;
    }

    private void InvulnTheSoulTethers()
    {
        BotActions.ExpectInvulnerability(world, PartyRole.MainTank);
        BotActions.ExpectInvulnerability(world, PartyRole.OffTank);
    }

    private List<SimTether> SoulTethers() => world.Children.OfType<SimTether>()
        .Where(t => t.IsActive && t.TetherId == 84 && t.A != null && t.B != null).ToList();

    private static Vector2 SourceEndOfBeam(Vector2 source, Vector2 holder)
    {
        var beam = holder - source;
        return beam.Length() < 0.01f ? source : source + Vector2.Normalize(beam) * SoulTetherSourceMargin;
    }

    private Vector2?[] CollapsedEastOrWest()
    {
        var spots = new Vector2?[8];
        foreach (var (role, tower) in FourTowerAssignments())
            spots[(int)role] = Flat(AtBearing(IsEastTower(tower) ? 90f : 270f, FourTowerDodgeRadius)) + Spread(role);
        return spots;
    }

    private static bool IsEastTower(int tower) => tower <= 1;

    private static Vector2 Spread(PartyRole role) => new(0.5f * ((int)role % 3 - 1), 0.5f * ((int)role / 3 - 1));

    private static Vector2?[] Stacked(Vector2 centre) =>
        Enumerable.Range(0, 8).Select(i => (Vector2?)(centre + new Vector2(0.5f * (i % 3 - 1), 0.5f * (i / 3 - 1)))).ToArray();

}
