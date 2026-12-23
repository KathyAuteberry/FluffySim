using System;

namespace AnoMech.Scenarios.TeaNative.LimitCut;

public sealed class TeaLimitCutAi : TeaLimitCut1211Ai
{
    public override string Name => "Mana – 1211";
    public override string Group => "Mana";

    protected override float StartHeading(int axis) => NorthOrEast(axis);
    protected override (float ClockwiseOfLine, float Radius) BaitSpot(bool odd) => (0f, odd ? 18f : 12f);
    protected override float ClockwiseOfOutward(bool odd) => 0f;

    internal static float NorthOrEast(int axis) => axis switch
    {
        0 => 0, 1 => 45, 2 => 90, 3 => 315,
        _ => throw new ArgumentOutOfRangeException(nameof(axis)),
    };
}
