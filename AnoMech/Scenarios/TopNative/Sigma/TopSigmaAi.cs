using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios.Top;

namespace AnoMech.Scenarios.TopNative.Sigma;

public sealed class TopSigmaAi : ILearnTexts, IScenarioAi<TopSigmaState>
{
    public string Name => "Elemental – Tuufless";
    public string Group => "Elemental";

    private static readonly PartyRole[] OmegaFPriority =
    [
        PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA,
        PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer,
    ];

    private static readonly int[] PairsByStrokeCount = [2, 0, 3, 1];

    private static readonly Sign[] MarkerSigns =
        [Sign.Attack1, Sign.Ignore1, Sign.Attack2, Sign.Bind1, Sign.Bind2, Sign.Ignore2, Sign.Triangle, Sign.Cross];

    private TopSigmaState state = null!;
    private RoleList markingsOrder = null!;

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["InitialPositions"] = "Gather in the middle: {where}",
        ["LineupNextToOmegaM"] = "Line up beside Omega-M: {where}",
        ["WaveCannonSpread"] = "Spread for the Wave Cannons: {where}",
        ["KnockbackInFrontOfTower"] = "Take the knockback in front of your tower: {where}",
        ["StandInTower"] = "Stand in your tower: {where}",
        ["RearLasersPrePosition"] = "Pre-position for the rear lasers: {where}",
        ["AdjustForLegs"] = "Adjust for Omega-F's legs: {where}",
        ["HelloWorldPositions"] = "Take your Hello World spot: {where}",
    };

    public float ReachFor(string label) => label switch
    {
        "RearLasersPrePosition" => 1f,
        "KnockbackInFrontOfTower" or "AdjustForLegs" => 0.8f,
        "WaveCannonSpread" or "StandInTower" or "HelloWorldPositions" => 0.5f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    public void Run(TopSigmaState s, SimWorld world)
    {
        state = s;
        var ai = new AiManager(world, BotReaction.Read);

        markingsOrder = new(world.Party, HelloWorldSpots(state.HelloWorldTargets.List, state.DynamisTargets.List.Contains));

        ai.Move(0.5f, InitialPositions, deadline: 14f);
        ai.Move(14.1f, LineupNextToOmegaM, deadline: 22.4f);
        ai.Move(22.5f, WaveCannonSpread, arrivalTime: 29f);
        ai.Move(32f, KnockbackInFrontOfTower, jitter: 0.1f, arrivalTime: 37.5f);
        ai.Move(41.5f, StandInTower, jitter: 0.1f, deadline: 43.4f);
        ai.Automarker(43.5f, MarkerMapping);
        ai.Move(44f, InitialPositions, jitter: 3f, deadline: 49.9f);
        ai.Move(50f, RearLasersPrePosition, arrivalTime: 56.5f);
        ai.Move(58f, AdjustForLegs, arrivalTime: 60.5f);
        ai.Move(62f, HelloWorldPositions, arrivalTime: 67f, previewAt: 59f, reaction: BotReaction.None);
        ai.Move(73f, InitialPositions, deadline: 78f);
    }

    private IAiMove InitialPositions()
    {
        return AiMove.Create(
            new(-2.10f, -5.08f),
            new(2.10f, -5.08f),
            new(-0.7f, 5.7f),
            new(-0.7f, 6.5f),
            new(-0.7f, 7.3f),
            new(0.7f, 5.7f),
            new(0.7f, 6.5f),
            new(0.7f, 7.3f)
        ).NaturalOrder();
    }

    private IAiMove LineupNextToOmegaM()
    {
        return AiMove.Create(
            new(-2, 4), new(2, 4),
            new(-2, 7), new(2, 7),
            new(-2, 10), new(2, 10),
            new(-2, 13), new(2, 13)
        )
        .Assignments(PairsByStrokeCount.SelectMany(pair => new[] { state.Order[2 * pair], state.Order[2 * pair + 1] }).ToList())
        .ApplyPositions(state.NewNorthA.Apply);
    }

    private IAiMove WaveCannonSpread()
    {
        return AiMove.Create(
            new(0f, -12.5f),
            new(8.8f, -8.8f),
            new(12.5f, 0f),
            new(8.8f, 8.8f),
            new(0f, 12.5f),
            new(-8.8f, 8.8f),
            new(-12.5f, 0f),
            new(-8.8f, -8.8f)
        )
        .Assignments(WaveCannonAssignments())
        .ApplyPositions(FarGlitchWaveCannonAdjustment, state.NewNorthA.Apply);
    }

    private IReadOnlyList<PartyRole> WaveCannonAssignments()
    {
        var fullPairs = PairsByStrokeCount.Where(pair => !IsHalfPair(pair)).ToList();
        var halfPairs = PairsByStrokeCount.Where(IsHalfPair).ToList();
        return [
            state.Order[2 * fullPairs[0]],
            HalfPairUnmarked(halfPairs[1]),
            state.Order[2 * fullPairs[1] + 1],
            HalfPairMarked(halfPairs[0]),
            state.Order[2 * fullPairs[0] + 1],
            HalfPairMarked(halfPairs[1]),
            state.Order[2 * fullPairs[1]],
            HalfPairUnmarked(halfPairs[0]),
        ];
    }

    private bool IsHalfPair(int pair) => state.FirstMissing / 2 == pair || state.SecondMissing / 2 == pair;

    private PartyRole HalfPairUnmarked(int pair)
        => state.Order[state.FirstMissing / 2 == pair ? state.FirstMissing : state.SecondMissing];

    private PartyRole HalfPairMarked(int pair)
        => state.Order[(state.FirstMissing / 2 == pair ? state.FirstMissing : state.SecondMissing) ^ 1];

    private const string WaymarkRing = "A1B2C3D4";
    private const float KnockbackDistance = 13f;

    private IAiMove KnockbackInFrontOfTower()
    {
        return AiMove.ByRole(TowerSpots().Select(spot => (spot.Key, spot.Value * ((spot.Value.Length() - KnockbackDistance) / spot.Value.Length()))).ToArray());
    }

    private IAiMove StandInTower()
    {
        return AiMove.ByRole(TowerSpots().Select(spot => (spot.Key, spot.Value)).ToArray());
    }

    private Dictionary<PartyRole, Vector2> TowerSpots()
    {
        var waymarkBeside = WaveCannonAssignments()
            .Select((role, spot) => (Role: role, Waymark: WaymarkRing[(spot + state.NewNorthA.Index()) % 8]))
            .ToDictionary(x => x.Role, x => x.Waymark);
        var spots = new Dictionary<PartyRole, Vector2>();
        foreach (var tower in waymarkBeside.GroupBy(x => TowerFor(x.Value), x => x.Key))
        {
            var players = tower.ToList();
            if (players.Count == 1)
            {
                spots[players[0]] = SpotInTower(tower.Key, 0);
                continue;
            }

            var (left, right) = (SpotInTower(tower.Key, -1), SpotInTower(tower.Key, 1));
            var partnerTowers = players.Select(role => TowerFor(waymarkBeside[Partner(role)])).ToList();
            var straight = Vector2.Distance(left, partnerTowers[0]) + Vector2.Distance(right, partnerTowers[1]);
            var crossed = Vector2.Distance(right, partnerTowers[0]) + Vector2.Distance(left, partnerTowers[1]);
            (spots[players[0]], spots[players[1]]) = straight >= crossed ? (left, right) : (right, left);
        }

        return spots.ToDictionary(spot => spot.Key, spot => TowerFrame(spot.Value));
    }

    private PartyRole Partner(PartyRole role) => state.Order[Enumerable.Range(0, 8).First(i => state.Order[i] == role) ^ 1];

    private Vector2 TowerFor(char waymark) => state.GlitchType == GlitchType.Mid
        ? waymark switch
        {
            '1' => new(-6.506f, -15.706f),
            '2' => new(6.506f, -15.706f),
            'A' or '3' => new(-15.706f, 6.506f),
            'D' or '4' => new(15.706f, 6.506f),
            'B' => new(-6.506f, 15.706f),
            _ => new(6.506f, 15.706f),
        }
        : waymark switch
        {
            '1' or '2' => new(0f, -17f),
            'A' => new(-17f, 0f),
            'D' => new(17f, 0f),
            'B' or '3' => new(-12.021f, 12.021f),
            _ => new(12.021f, 12.021f),
        };

    private Vector2 SpotInTower(Vector2 tower, int side)
    {
        var outwards = Vector2.Normalize(tower);
        var along = new Vector2(-outwards.Y, outwards.X);
        return state.GlitchType == GlitchType.Mid
            ? tower + along * (side * 0.6f)
            : outwards * 18.8f + along * (side * 1.5f);
    }

    private Vector2 TowerFrame(Vector2 spot)
    {
        var rotated = state.AdjustedNorthA.Apply(new Vector3(spot.X, 0f, spot.Y));
        return new(rotated.X, rotated.Z);
    }

    public static IReadOnlyList<PartyRole> HelloWorldSpots(IReadOnlyList<PartyRole> holders, System.Func<PartyRole, bool> hasOneStack)
    {
        var free = OmegaFPriority.Where(role => !holders.Contains(role)).ToList();
        var byOmegaF = new List<PartyRole>();
        foreach (var role in free)
        {
            if (byOmegaF.Count == 3) break;
            if (!hasOneStack(role) && byOmegaF.Any(other => !hasOneStack(other))) continue;
            byOmegaF.Add(role);
        }

        var armBaits = byOmegaF.Where(hasOneStack).OrderBy(role => role.IsTank() ? 0 : 1).Take(2).ToList();
        var farEdge = byOmegaF.Except(armBaits).Single();
        var opposite = free.Except(byOmegaF).ToList();
        return [armBaits[0], farEdge, armBaits[1], opposite[0], opposite[1], opposite[2], holders[0], holders[1]];
    }

    private Dictionary<PartyRole, Sign> MarkerMapping()
        => Enumerable.Range(0, 8).ToDictionary(i => markingsOrder[i], i => MarkerSigns[i]);

    private IAiMove RearLasersPrePosition()
    {
        return AiMove.Create(
            new(8.5f, -16.3f),
            new(8.5f, -16.3f),
            new(8.5f, -16.3f),
            new(-8.5f, 16.3f),
            new(-8.5f, 16.3f),
            new(-8.5f, 16.3f),
            new(-8.5f, 16.3f),
            new(-8.5f, 16.3f)
        )
        .Assignments(markingsOrder.List)
        .ApplyPositions(SpinnerRotation, state.NewNorthB.Apply);
    }

    private IAiMove AdjustForLegs()
    {
        return state.OmegaFAttack == OmegaAttack.Staff
            ? AiMove.Create().NaturalOrder()
            : AiMove.Create(
                new(2f, -18f),
                new(2f, -18f),
                new(2f, -18f),
                new (-2f, 18f),
                new (-2f, 18f),
                new (-2f, 18f),
                new (-2f, 18f),
                new (-2f, 18f)
            )
            .Assignments(markingsOrder.List)
            .ApplyPositions(SpinnerRotation, state.NewNorthB.Apply);
    }

    private IAiMove HelloWorldPositions()
    {
        return AiMove.Create(
            new(-13.4f, -13.4f),
            new(0f, -18.8f),
            new(13.4f, -13.4f),
            new(18.8f, 0f),
            new(17.7f, 6.4f),
            new(0f, 18.8f),
            new(9.7f, 0f),
            new(0f, 9.7f)
        )
        .Assignments(markingsOrder.List)
        .ApplyPositions(SpinnerRotation, state.NewNorthB.Apply);
    }

    private void FarGlitchWaveCannonAdjustment(IAiPositions move)
    {
        if (state.GlitchType == GlitchType.Far)
        {
            move.Multiply(1.5f);
        }
    }

    private void SpinnerRotation(IAiPositions move)
    {
        move.MultiplyX(state.SpinnerRotation.Mul);
    }
}
