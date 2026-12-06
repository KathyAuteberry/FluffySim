namespace AnoMech.Scenarios.FruNative.FulgentBlade;

// User-forced rolls for FruFulgentBladeState; null leaves a field randomized.
public sealed class FruFulgentBladeStateOverrides
{
    // 0 = south, 1 = north, 2 = east, 3 = west pocket, before the mirror.
    public int? PositionIndex { get; set; }
    public int? RotationIndex { get; set; }
    public bool? Mirrored { get; set; }
    // One per group.
    public bool[]? CardinalDarkInward { get; set; }
}
