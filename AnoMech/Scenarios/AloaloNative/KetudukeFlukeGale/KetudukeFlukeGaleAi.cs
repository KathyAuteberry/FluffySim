using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.KetudukeFlukeGale;

public sealed class KetudukeFlukeGaleAi : IScenarioAi<KetudukeFlukeGaleState>
{
    public string Name => "JP – game8";
    public string Group => "JP";

    private const float StackPartnerOffset = 1f;
    private const float TowardsTheTileEdge = 4f;

    private KetudukeFlukeGaleState state = null!;

    public void Run(KetudukeFlukeGaleState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.3f, TankAndRangedNorthHealerAndMeleeSouth, jitter: 0.3f);
        ai.Move(33.8f, CrystalSpots, jitter: 0f, arrivalTime: 46f);
    }

    private static IAiMove TankAndRangedNorthHealerAndMeleeSouth() => AiMove.ByRole(
        (MainTank, new(-2f, -7f)), (PhysRangedDps, new(2f, -9f)),
        (RegenHealer, new(-2f, 9f)), (MeleeDpsA, new(2f, 7f)));

    private IAiMove CrystalSpots() => AiMove.ByRole([.. (BubbleBesideTheLyingCrystal() ?? (state.SpreadFirst ? SpreadSpots() : StackSpots())).Select(kv => (kv.Key, kv.Value))]);

    private Dictionary<PartyRole, Vector2>? BubbleBesideTheLyingCrystal()
    {
        var twoInAColumn = state.Crystals.GroupBy(c => c.Tile.X).Any(g => g.Count() == 2);
        var spots = new Dictionary<PartyRole, Vector2>();
        foreach (var (quadrant, bubble, fetter) in new[]
                 {
                     (new Vector2(-1f, -1f), state.Bubbles[0], state.Fetters.First(IsNorth)),
                     (new Vector2(1f, 1f), state.Bubbles[1], state.Fetters.First(r => !IsNorth(r))),
                 })
        {
            if (state.Crystals.FirstOrDefault(c => !c.FiresAlongRow && MathF.Sign(c.Tile.X) == quadrant.X && MathF.Sign(c.Tile.Y) == quadrant.Y) is not { } lying)
                return null;
            var start = new Vector2(lying.Tile.X == quadrant.X * 5f ? quadrant.X * 15f : quadrant.X * 5f, lying.Tile.Y);
            var otherRowOfTheQuadrant = start.Y == quadrant.Y * 5f ? quadrant.Y * 15f : quadrant.Y * 5f;
            var fetterTile = (twoInAColumn, state.SpreadFirst) switch
            {
                (true, false) => new Vector2(start.X, otherRowOfTheQuadrant),
                (true, true) => new Vector2(start.X - quadrant.X * 20f, otherRowOfTheQuadrant),
                (false, false) => lying.Tile,
                (false, true) => new Vector2(lying.Tile.X < start.X ? 15f : -15f, start.Y),
            };
            if (state.SpreadFirst)
            {
                spots[bubble] = start + AwayFromTheOtherSafeLines(KetudukeArena.AfterGales(start));
                spots[fetter] = fetterTile + AwayFromTheOtherSafeLines(fetterTile);
            }
            else
            {
                spots[bubble] = start;
                spots[fetter] = fetterTile + new Vector2(0f, StackPartnerOffset * quadrant.Y);
            }
        }
        return spots;
    }

    private Vector2 AwayFromTheOtherSafeLines(Vector2 tile)
    {
        var safe = state.SafeTiles;
        return new Vector2(
            tile.X <= safe.Min(t => t.X) ? -TowardsTheTileEdge : TowardsTheTileEdge,
            tile.Y <= safe.Min(t => t.Y) ? -TowardsTheTileEdge : TowardsTheTileEdge);
    }

    private static bool IsNorth(PartyRole role) => KetudukeFlukeGaleState.NorthPair.Contains(role);
    private static float HalfOf(Vector2 tile) => tile.Y < 0f ? -1f : 1f;
    private static float HalfOf(PartyRole role) => IsNorth(role) ? -1f : 1f;

    private static IEnumerable<Vector2> StartsLandingOn(Vector2 tile) => KetudukeArena.Tiles.Where(t => KetudukeArena.AfterGales(t) == tile);

    private static Vector2? BubbleStart(PartyRole bubble, Vector2 landing, IReadOnlyCollection<Vector2> taken)
        => StartsLandingOn(landing)
            .OrderBy(t => HalfOf(t) == HalfOf(bubble) ? 0 : 1)
            .ThenBy(t => taken.Contains(t) ? 1 : 0)
            .ThenBy(t => Vector2.Distance(t, new Vector2(0f, HalfOf(bubble) * 8f)))
            .Cast<Vector2?>().FirstOrDefault();

    private Dictionary<PartyRole, Vector2> SpreadSpots()
    {
        var safe = state.SafeTiles;
        var best = (Cost: float.MaxValue, Spots: new Dictionary<PartyRole, Vector2>());
        foreach (var fetterTiles in Permutations(safe, 2))
        {
            var spots = new Dictionary<PartyRole, Vector2>();
            for (var i = 0; i < 2; i++) spots[state.Fetters[i]] = fetterTiles[i];
            var landings = safe.Except(fetterTiles).ToList();
            foreach (var bubbleLandings in Permutations(landings, 2))
            {
                var trial = new Dictionary<PartyRole, Vector2>(spots);
                var ok = true;
                for (var i = 0; i < 2 && ok; i++)
                    if (BubbleStart(state.Bubbles[i], bubbleLandings[i], fetterTiles) is { } start) trial[state.Bubbles[i]] = start;
                    else ok = false;
                if (!ok) continue;
                var cost = trial.Sum(kv => (HalfOf(kv.Value) == HalfOf(kv.Key) ? 0f : 15f) + Vector2.Distance(kv.Value, new Vector2(0f, HalfOf(kv.Key) * 8f)));
                if (cost >= best.Cost) continue;
                for (var i = 0; i < 2; i++)
                {
                    trial[state.Fetters[i]] += AwayFromTheOtherSafeLines(fetterTiles[i]);
                    trial[state.Bubbles[i]] += AwayFromTheOtherSafeLines(bubbleLandings[i]);
                }
                best = (cost, trial);
            }
        }
        return best.Spots;
    }

    private Dictionary<PartyRole, Vector2> StackSpots()
    {
        var best = (Cost: float.MaxValue, Spots: new Dictionary<PartyRole, Vector2>());
        foreach (var tiles in Permutations(state.SafeTiles, 2))
        {
            if (Vector2.Distance(tiles[0], tiles[1]) < 15f) continue;
            var spots = new Dictionary<PartyRole, Vector2>();
            var ok = true;
            foreach (var (half, tile) in new[] { (-1f, tiles[0]), (1f, tiles[1]) })
            {
                var fetter = state.Fetters.First(r => HalfOf(r) == half);
                var bubble = state.Bubbles.First(r => HalfOf(r) == half);
                if (BubbleStart(bubble, tile, Array.Empty<Vector2>()) is not { } start) { ok = false; break; }
                spots[fetter] = tile + new Vector2(StackPartnerOffset * half, 0f);
                spots[bubble] = start - new Vector2(StackPartnerOffset * half, 0f);
            }
            if (!ok) continue;
            var cost = (HalfOf(tiles[0]) < 0 ? 0f : 15f) + (HalfOf(tiles[1]) > 0 ? 0f : 15f)
                       + spots.Sum(kv => Vector2.Distance(kv.Value, new Vector2(0f, HalfOf(kv.Key) * 8f)));
            if (cost < best.Cost) best = (cost, spots);
        }
        return best.Spots;
    }

    private static IEnumerable<IReadOnlyList<Vector2>> Permutations(IReadOnlyList<Vector2> items, int count)
    {
        if (count == 0) { yield return []; yield break; }
        for (var i = 0; i < items.Count; i++)
            foreach (var rest in Permutations([.. items.Where((_, j) => j != i)], count - 1))
                yield return [items[i], .. rest];
    }
}
