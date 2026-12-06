using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.DmuNative.ForsakenNull;

// Forsaken's black holes, by octant clockwise from north (0 north, 1 north-east, ...), or Centre:
// the centre and one number marker, two number markers, the last one and a cardinal, two cardinals.
public sealed class DmuForsakenNullState
{
    public const int Centre = -1;
    public const int Rounds = 4;
    public const float GridStep = 13.5f;

    public IReadOnlyList<IReadOnlyList<int>> Grounds { get; }
    public IReadOnlyList<PartyRole> StackTargets { get; }
    public int SafeCardinal { get; }

    public DmuForsakenNullState(Rng rng)
    {
        var numbers = rng.Shuffle(1, 3, 5, 7);
        var cardinals = rng.Shuffle(0, 2, 4, 6);
        Grounds = [[Centre, numbers[0]], [numbers[1], numbers[2]], [numbers[3], cardinals[0]], [cardinals[1], cardinals[2]]];
        SafeCardinal = cardinals[3];
        StackTargets = Enumerable.Range(0, Rounds).Select(_ => rng.NextRole()).ToArray();
        DiagnosticLog.Info($"[DmuForsakenNull] Holes {string.Join(" | ", Grounds.Select(g => string.Join(",", g)))}, safe cardinal {SafeCardinal}.");
    }

    public static Vector2 Position(int octant) => octant == Centre ? Vector2.Zero : new Vector2(
        octant is 1 or 2 or 3 ? 1f : octant is 5 or 6 or 7 ? -1f : 0f,
        octant is 7 or 0 or 1 ? -1f : octant is 3 or 4 or 5 ? 1f : 0f) * GridStep;

    // Between four hole positions, so no hole ever covers it.
    public static Vector2 Gap(int intercardinal) => Position(intercardinal) / 2f;

    // Where a round's Forsaken lands: the gap or hole-free cardinal nearest its stack target.
    public Vector2 ForsakenSpot(int round, Vector2 target)
    {
        var holed = Grounds.Take(round + 1).SelectMany(g => g).ToHashSet();
        return Enumerable.Range(0, 8).Where(octant => !holed.Contains(octant) || octant % 2 == 1)
            .Select(octant => octant % 2 == 1 ? Gap(octant) : Position(octant))
            .MinBy(spot => Vector2.Distance(spot, target));
    }

    public bool HoledBefore(int round, int octant) => Grounds.Take(round).Any(g => g.Contains(octant));
}
