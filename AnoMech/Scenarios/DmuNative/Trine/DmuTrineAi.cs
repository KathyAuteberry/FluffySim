using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.DmuNative.Trine;

public sealed class DmuTrineAi : IScenarioAi<DmuTrineState>, ILearnTexts
{
    public string Name => "Mana – Yan Flash";
    public string Group => "Mana";

    private const float TankCounterClockwiseFrom = 315f;
    private const float BurstClearance = 6.6f;
    private const float BusterClearance = 8.5f;
    private const float OffTankRadius = 18.5f;
    private const float MaxMainTankTurn = 45f;
    private const float MainTankWaitRadius = 1.5f;

    private DmuTrineState state = null!;

    public void Run(DmuTrineState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.2f, NorthTankSouthParty, deadline: 9.3f);
        ai.Move(9.4f, WingsSafeHalfBesideKefka, arrivalTime: 11.5f, deadline: 12.7f);
        ai.Move(18.95f, FirstTrineSpots, arrivalTime: 22f, deadline: 22.7f, previewAt: 13f);
        ai.Move(18.95f, MainTankWaitsBesideKefka, deadline: 20.85f, previewAt: 13f);
        ai.Move(20.95f, MainTankToBusterSpot, arrivalTime: 22.7f, deadline: 23.2f);
        ai.Move(24.0f, OffTankJoinsMainTankForEmbrace, arrivalTime: 26.8f, deadline: 28f, previewAt: 21f);
    }

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["NorthTankSouthParty"] = "Start: main tank north of Kefka, everyone else just south ({where})",
        ["WingsSafeHalfBesideKefka"] = "Hug Kefka on the half his wings leave safe ({dir})",
        ["FirstTrineSpots"] = "Go to your Trine spot: {where}",
        ["MainTankWaitsBesideKefka"] = "Wait beside Kefka, facing your buster spot ({dir})",
        ["MainTankToBusterSpot"] = "Take the near wing buster: {where}",
        ["OffTankJoinsMainTankForEmbrace"] = "Join the main tank to share Ultimate Embrace ({where})",
    };

    public float ReachFor(string label) => label switch
    {
        "WingsSafeHalfBesideKefka" => 0.5f,
        "MainTankToBusterSpot" => 0.4f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    private static IAiMove NorthTankSouthParty() => AiMove.ByRole(
        (MainTank, new(0f, -6.5f)), (OffTank, new(-1.5f, 2.5f)),
        (RegenHealer, new(-1f, 3.5f)), (ShieldHealer, new(1f, 3.5f)),
        (MeleeDpsA, new(-1.5f, 2f)), (MeleeDpsB, new(1.5f, 2f)),
        (PhysRangedDps, new(-0.5f, 4f)), (CasterDps, new(0.5f, 4f)));

    private IAiMove WingsSafeHalfBesideKefka()
    {
        var east = state.WingsCleaveLeft ? 1f : -1f;
        return AiMove.ByRole(
            (MainTank, new(east * 2f, -2.4f)), (OffTank, new(east * 2.6f, -1f)),
            (RegenHealer, new(east * 1.6f, 0.6f)), (ShieldHealer, new(east * 2.6f, 0.6f)),
            (MeleeDpsA, new(east * 1.6f, -0.6f)), (MeleeDpsB, new(east * 2.6f, -0.2f)),
            (PhysRangedDps, new(east * 1.6f, 1.8f)), (CasterDps, new(east * 2.6f, 1.8f)));
    }

    private TrineTriangle PartyTriangle() => PartyTriangle(state.FirstWaveTriangles);

    internal static TrineTriangle PartyTriangle(IReadOnlyList<TrineTriangle> firstWave) => firstWave.MinBy(t => DmuTrineLayout.Bearing(t.Centre))!;

    private static TrineTriangle TankTriangle(IReadOnlyList<TrineTriangle> firstWave)
    {
        var party = PartyTriangle(firstWave);
        return firstWave.Where(t => t != party)
            .MinBy(t => (TankCounterClockwiseFrom - DmuTrineLayout.Bearing(t.Centre) + 360f) % 360f)!;
    }

    internal static Vector2 OffTankSpot(IReadOnlyList<TrineTriangle> firstWave) => Vector2.Normalize(TankTriangle(firstWave).Centre) * OffTankRadius;

    private IAiMove FirstTrineSpots()
    {
        var party = PartyTriangle().Centre;
        var offTank = OffTankSpot(state.FirstWaveTriangles);
        return AiMove.ByRole(PerRole.All.Where(role => role != MainTank).Select(role => (role, role switch
        {
            OffTank => offTank,
            _ => party,
        })).ToArray());
    }

    private IAiMove MainTankWaitsBesideKefka() => AiMove.ByRole((MainTank, MainTankDirection() * MainTankWaitRadius));

    private IAiMove MainTankToBusterSpot() => AiMove.ByRole((MainTank, MainTankBusterSpot()));

    private Vector2 MainTankBusterSpot() => MainTankBusterSpot(state.FirstWaveTriangles, state.ThirdWaveTriangles);

    internal static Vector2 MainTankBusterSpot(IReadOnlyList<TrineTriangle> firstWave, IReadOnlyList<TrineTriangle> thirdWave)
    {
        var party = PartyTriangle(firstWave).Centre;
        var offTank = OffTankSpot(firstWave);
        var directions = MainTankDirections(thirdWave.Single(t => t.Centre == Vector2.Zero));
        foreach (var direction in directions)
            if (ClosestSafeToKefka(direction, party, offTank, [.. thirdWave.SelectMany(t => t.Corners)]) is { } spot)
                return spot;
        return directions[0] * 10f;
    }

    private Vector2 MainTankDirection() => MainTankDirections(DmuTrineLayout.Centre(state.CentrePointsEast))[0];

    private static List<Vector2> MainTankDirections(TrineTriangle centre)
    {
        var corners = centre.Corners;
        return Enumerable.Range(0, corners.Count)
            .Select(i => Vector2.Normalize((corners[i] + corners[(i + 1) % corners.Count]) / 2f))
            .OrderBy(d => (TankCounterClockwiseFrom - DmuTrineLayout.Bearing(d) + 360f) % 360f)
            .ToList();
    }

    private static Vector2? ClosestSafeToKefka(Vector2 direction, Vector2 party, Vector2 offTank, IReadOnlyList<Vector2> bursts)
    {
        var heading = MathF.Atan2(direction.X, direction.Y);
        for (var radius = 4f; radius < party.Length() - 0.5f; radius += 0.25f)
        {
            var best = (Spot: (Vector2?)null, Turn: float.MaxValue);
            for (var turn = -MaxMainTankTurn; turn <= MaxMainTankTurn; turn += 2.5f)
            {
                var angle = heading + turn * MathF.PI / 180f;
                var spot = new Vector2(MathF.Sin(angle), MathF.Cos(angle)) * radius;
                if ((TankCounterClockwiseFrom - DmuTrineLayout.Bearing(spot) + 360f) % 360f > 180f) continue;
                if (bursts.Any(b => Vector2.Distance(b, spot) < BurstClearance)) continue;
                if (Vector2.Distance(spot, party) < BusterClearance || Vector2.Distance(spot, offTank) < BusterClearance) continue;
                if (MathF.Abs(turn) < best.Turn) best = (spot, MathF.Abs(turn));
            }
            if (best.Spot is { } found) return found;
        }
        return null;
    }

    private IAiMove OffTankJoinsMainTankForEmbrace()
    {
        var mainTank = MainTankBusterSpot();
        return AiMove.ByRole((OffTank, mainTank + Vector2.Normalize(mainTank) * 1f));
    }
}
