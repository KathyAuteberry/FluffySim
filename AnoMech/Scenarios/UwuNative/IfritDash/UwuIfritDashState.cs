using System.Linq;
using AnoMech.Core;

namespace AnoMech.Scenarios.UwuNative.IfritDash;

public sealed class UwuIfritDashStateOverrides
{
    public int? IfritBearing { get; set; }
    // Bearing of the first of the two neighbouring cardinals that get an outer Radiant Plume.
    public int? OuterPlumes { get; set; }
}

public sealed class UwuIfritDashState
{
    public static readonly int[] Cardinals = [0, 90, 180, 270];

    public int IfritBearing { get; }
    public (int First, int Second) OuterPlumes { get; }

    // The one perpendicular cardinal the outer plumes leave free.
    public int SafeBearing => new[] { (IfritBearing + 90) % 360, (IfritBearing + 270) % 360 }
        .First(b => b != OuterPlumes.First && b != OuterPlumes.Second);

    public UwuIfritDashState(Rng rng, UwuIfritDashStateOverrides overrides)
    {
        IfritBearing = overrides.IfritBearing ?? rng.NextObj(Cardinals);
        var first = overrides.OuterPlumes ?? rng.NextObj(Cardinals);
        OuterPlumes = (first, (first + 90) % 360);
        DiagnosticLog.Info($"[UwuIfritDash] Ifrit at {IfritBearing}, outer plumes at {OuterPlumes.First} and {OuterPlumes.Second}, safe at {SafeBearing}.");
    }
}
