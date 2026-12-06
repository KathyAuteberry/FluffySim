using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.AloaloNative.LalaAnalysis;
using AnoMech.Scenarios.AloaloNative.LalaArcaneBlight;

namespace AnoMech.Scenarios.AloaloNative.LalaSpatialTactics;

public sealed class LalaSpatialTacticsState
{
    public static readonly PartyRole[] Seats = LalaAnalysisState.Seats;
    private static readonly int[] StackCounts = [1, 2, 3, 4];

    // Fonts as (path, step): a font fires as its path's pulse crosses it. The globe sits on the south
    // path's second tile. The other retail layout is this one turned half a circle.
    private static readonly (bool NorthPath, int Step)[] Fonts =
        [(true, 1), (true, 3), (false, 6), (true, 7), (false, 9), (true, 9)];
    private static readonly (bool NorthPath, int Step) Globe = (false, 1);

    public bool HalfTurned { get; }
    public IReadOnlyDictionary<PartyRole, int> Stacks { get; }
    public LalaArcaneBlightState Blight { get; }

    public LalaSpatialTacticsState(Rng rng, LalaSpatialTacticsStateOverrides overrides)
    {
        HalfTurned = overrides.HalfTurned ?? rng.NextBool();
        var counts = rng.Shuffle(StackCounts);
        Stacks = Seats.Select((r, i) => (r, counts[i])).ToDictionary(p => p.r, p => p.Item2);
        Blight = new LalaArcaneBlightState(rng, new());
        DiagnosticLog.Info($"[LalaSpatialTactics] Roll: halfTurned={HalfTurned} stacks={string.Join(",", Stacks.Select(kv => $"{kv.Key}:{kv.Value}"))}");
    }

    public IEnumerable<(bool NorthPath, int Step)> FontSteps => Fonts.Select(Turned);
    public (bool NorthPath, int Step) GlobeStep => Turned(Globe);
    public static Vector2 TileOf((bool NorthPath, int Step) at) => LalaAnalysisState.PathTile(at.NorthPath, at.Step);

    private (bool NorthPath, int Step) Turned((bool NorthPath, int Step) at) => HalfTurned ? (!at.NorthPath, at.Step) : at;

    // Positions in the untouched layout; the half-turned one mirrors them through the centre.
    public Vector2 Oriented(Vector2 p) => HalfTurned ? -p : p;
}

// Null leaves a roll random.
public sealed class LalaSpatialTacticsStateOverrides
{
    public bool? HalfTurned { get; set; }
}
