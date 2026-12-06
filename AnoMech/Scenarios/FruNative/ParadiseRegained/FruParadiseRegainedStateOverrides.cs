namespace AnoMech.Scenarios.FruNative.ParadiseRegained;

// User-forced rolls for FruParadiseRegainedState; null leaves a field randomized.
public sealed class FruParadiseRegainedStateOverrides
{
    public bool RequireInvulnerability { get; set; }
    public int? Rotation { get; set; }
    public bool? EastSecond { get; set; }
    public bool? DarkFirst { get; set; }
}
