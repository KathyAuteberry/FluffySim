using System;

namespace AnoMech.Scenarios.TeaNative.LimitCut;

public sealed class TeaLimitCutElementalAi : TeaLimitCut1211Ai
{
    public override string Name => "Elemental – Tuufless";
    public override string Group => "Elemental";

    protected override float StartHeading(int axis) => WestToNorthEast(axis);
    protected override (float ClockwiseOfLine, float Radius) BaitSpot(bool odd) => (odd ? 9f : -9f, 18f);
    protected override float ClockwiseOfOutward(bool odd) => odd ? 45f : -45f;

    internal static float WestToNorthEast(int axis) => axis switch
    {
        0 => 0, 1 => 45, 2 => 270, 3 => 315,
        _ => throw new ArgumentOutOfRangeException(nameof(axis)),
    };
}
