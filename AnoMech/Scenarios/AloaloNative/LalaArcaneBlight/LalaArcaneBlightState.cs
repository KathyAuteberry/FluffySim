using System;
using AnoMech.Core;

namespace AnoMech.Scenarios.AloaloNative.LalaArcaneBlight;

public sealed class LalaArcaneBlightState
{
    public const float LalaFacing = MathF.PI;
    private static readonly float[] SideOffsets = [0f, MathF.PI, MathF.PI / 2f, -MathF.PI / 2f];

    public int Multiplier { get; }
    public bool Clockwise { get; }
    // 0 front, 1 back, 2 left, 3 right.
    public int Side { get; }

    // The side's cleave turns a quarter per multiplier step: ×3 clockwise ends a quarter counter-clockwise.
    public float ConeFacing => LalaFacing + SideOffsets[Side] + (Clockwise ? -1f : 1f) * Multiplier * MathF.PI / 2f;
    public float SafeFacing => ConeFacing + MathF.PI;

    public LalaArcaneBlightState(Rng rng, LalaArcaneBlightStateOverrides overrides)
    {
        Multiplier = (overrides.TimesFive ?? rng.NextBool()) ? 5 : 3;
        Clockwise = overrides.Clockwise ?? rng.NextBool();
        Side = overrides.Side ?? rng.Next(4);
        DiagnosticLog.Info($"[LalaArcaneBlight] Roll: x{Multiplier} {(Clockwise ? "clockwise" : "counter-clockwise")} side={Side}");
    }
}

// Null leaves a roll random.
public sealed class LalaArcaneBlightStateOverrides
{
    public bool? TimesFive { get; set; }
    public bool? Clockwise { get; set; }
    public int? Side { get; set; }
}
