using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Dmu.ForsakenNull;

// Forsaken's black holes, by octant clockwise from north (0 north, 1 north-east, ...), or Centre.
// Two retail pulls fit one rule: the first number marker A and a handedness s fix every round, and
// the cardinal 45° clockwise of A is the one left safe.
public sealed class DmuForsakenNullState
{
    public const int Centre = -1;
    public const int Rounds = 4;
    public const float GridStep = 13.5f;

    public int FirstNumber { get; }
    public bool Clockwise { get; }
    public IReadOnlyList<IReadOnlyList<int>> Grounds { get; }
    public IReadOnlyList<PartyRole> StackTargets { get; }
    public int SafeCardinal => Octant(FirstNumber + 1);

    // Where each round's Forsaken lands; the scenario fills it in as the round starts.
    public Vector2?[] Spots { get; } = new Vector2?[Rounds];

    public DmuForsakenNullState(Rng rng)
    {
        FirstNumber = rng.NextObj(1, 3, 5, 7);
        Clockwise = rng.NextBool();
        var s = Clockwise ? 1 : -1;
        var a = FirstNumber;
        int[] third = [Octant(a - 2 * s), Octant(a - 3 * s)];
        Grounds =
        [
            [Centre, a],
            [Octant(a + 2 * s), Octant(a + 4)],
            third,
            new[] { 0, 2, 4, 6 }.Where(c => c != SafeCardinal && c != third[1]).ToArray(),
        ];
        StackTargets = Enumerable.Range(0, Rounds).Select(_ => rng.NextRole()).ToArray();
        DiagnosticLog.Info($"[DmuForsakenNull] First number {FirstNumber}, {(Clockwise ? "clockwise" : "anti-clockwise")}, safe cardinal {SafeCardinal}.");
    }

    public static int Octant(int o) => ((o % 8) + 8) % 8;

    public static Vector2 Position(int octant) => octant == Centre ? Vector2.Zero : octant switch
    {
        0 => new(0f, -GridStep), 1 => new(GridStep, -GridStep), 2 => new(GridStep, 0f), 3 => new(GridStep, GridStep),
        4 => new(0f, GridStep), 5 => new(-GridStep, GridStep), 6 => new(-GridStep, 0f), _ => new(-GridStep, -GridStep),
    };

    public IEnumerable<int> PoolsBefore(int round) => Grounds.Take(round).SelectMany(g => g);
}
