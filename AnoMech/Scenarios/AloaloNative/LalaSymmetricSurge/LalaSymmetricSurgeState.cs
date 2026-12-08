using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.AloaloNative.LalaAnalysis;

namespace AnoMech.Scenarios.AloaloNative.LalaSymmetricSurge;

public sealed class LalaSymmetricSurgeState
{
    public const float TileSize = 8f;
    public static readonly PartyRole[] Seats = LalaAnalysisState.Seats;

    // The squares Arcane Plot pulses, one step every 1.2 s; the golems stand east, facing west, firing
    // down the 16, 0 and -16 rows. The other retail layout is this one turned half a circle.
    private static readonly Vector2[][] PlotSteps =
    [
        [new(-16f, 16f), new(-8f, 16f)],
        [new(-16f, 8f), new(0f, 16f)],
        [new(-16f, 0f), new(8f, 16f)],
        [new(-16f, -8f), new(8f, 8f)],
        [new(-16f, -16f), new(8f, 0f)],
        [new(8f, -8f)],
        [new(8f, -16f)],
    ];
    public static readonly float[] GolemRows = [16f, 0f, -16f];
    public const float GolemX = 22.5f;

    public bool HalfTurned { get; }
    public IReadOnlyList<PartyRole> SurgeTargets { get; }

    public LalaSymmetricSurgeState(Rng rng, LalaSymmetricSurgeStateOverrides overrides)
    {
        HalfTurned = overrides.HalfTurned ?? rng.NextBool();
        SurgeTargets = overrides.SurgeTargets ?? [.. rng.Shuffle(Seats).Take(2)];
        DiagnosticLog.Info($"[LalaSymmetricSurge] Roll: halfTurned={HalfTurned} surge={string.Join(",", SurgeTargets)}");
    }

    public int StepCount => PlotSteps.Length;
    public IEnumerable<Vector2> PlotStep(int step) => PlotSteps[step].Select(Oriented);
    public IEnumerable<Vector2> PlotSquares => PlotSteps.SelectMany(s => s).Select(Oriented);
    public IEnumerable<(Vector2 At, float Facing)> Golems => GolemRows.Select(z => (Oriented(new Vector2(GolemX, z)), HalfTurned ? MathF.PI / 2f : -MathF.PI / 2f));

    public Vector2 Oriented(Vector2 p) => HalfTurned ? -p : p;

    public static Vector2 SquareOf(Vector2 at) => new(System.MathF.Round(at.X / TileSize) * TileSize, System.MathF.Round(at.Y / TileSize) * TileSize);
    public static byte Slot(Vector2 square) => (byte)(13 + 5 * (int)((square.Y + 16f) / TileSize) + (int)((square.X + 16f) / TileSize));
}

// Null leaves a roll random.
public sealed class LalaSymmetricSurgeStateOverrides
{
    public bool? HalfTurned { get; set; }
    public PartyRole[]? SurgeTargets { get; set; }
}
