using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.KetudukeRoar;

public sealed class KetudukeRoarAi : IScenarioAi<KetudukeRoarState>
{
    public string Name => "JP – game8";
    public string Group => "JP";

    private const float BehindTheZaratan = 1.1f;
    private const float SpreadApart = 16.5f;
    private const float TileInset = 4f;

    private KetudukeRoarState state = null!;

    public void Run(KetudukeRoarState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.3f, () => AiMove.ByRole((MainTank, new(-2f, -7f)), (PhysRangedDps, new(2f, -9f)), (RegenHealer, new(-2f, 9f)), (MeleeDpsA, new(2f, 7f))), jitter: 0.3f);
        ai.Move(29f, SpreadOnTheTileClockwiseOfYourZaratan, jitter: 0f);
        ai.Move(40.15f, BehindYourZaratan, jitter: 0f, reaction: BotReaction.Prepared);
    }

    private Vector2 HandlerSpot(PartyRole role) => KetudukeRoarState.Zaratans[state.ZaratanOf(role)] * BehindTheZaratan;

    private static bool InQuadrantClockwiseOf(Vector2 tile, int zaratan) => zaratan switch
    {
        0 => tile is { X: > 0f, Y: < 0f },
        1 => tile is { X: > 0f, Y: > 0f },
        2 => tile is { X: < 0f, Y: > 0f },
        _ => tile is { X: < 0f, Y: < 0f },
    };

    private IAiMove SpreadOnTheTileClockwiseOfYourZaratan()
    {
        var roles = KetudukeRoarState.Priority;
        var options = roles.Select(r =>
        {
            var tile = state.SafeTiles.First(t => InQuadrantClockwiseOf(t, state.ZaratanOf(r)));
            return Enumerable.Range(-1, 3).SelectMany(i => Enumerable.Range(-1, 3).Select(j => tile + new Vector2(i, j) * TileInset)).ToList();
        }).ToList();
        var best = (Walk: float.MaxValue, Spots: roles.Select((_, i) => options[i][4]).ToArray());
        foreach (var a in options[0])
        foreach (var b in options[1])
        foreach (var c in options[2])
        foreach (var d in options[3])
        {
            Vector2[] spots = [a, b, c, d];
            if (spots.SelectMany((p, i) => spots.Skip(i + 1).Select(q => Vector2.Distance(p, q))).Min() < SpreadApart) continue;
            var walk = spots.Select((p, i) => Vector2.Distance(p, HandlerSpot(roles[i]))).Max();
            if (walk < best.Walk) best = (walk, spots);
        }
        return AiMove.ByRole([.. roles.Select((r, i) => (r, best.Spots[i]))]);
    }

    private IAiMove BehindYourZaratan() => AiMove.ByRole([.. KetudukeRoarState.Priority.Select(r => (r, HandlerSpot(r)))]);
}
