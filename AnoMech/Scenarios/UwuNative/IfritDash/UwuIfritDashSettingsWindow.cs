using System.Linq;

namespace AnoMech.Scenarios.UwuNative.IfritDash;

public sealed class UwuIfritDashSettingsWindow
{
    public UwuIfritDashStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##uwuifritdash")) return;
        SettingsGrid.ChoiceRow("Ifrit:", "##uwuifritdashifrit", Overrides.IfritBearing, v => Overrides.IfritBearing = v,
            UwuIfritDashState.Cardinals.Select(b => (b, Name(b))).ToArray());
        SettingsGrid.ChoiceRow("Outer plumes:", "##uwuifritdashplumes", Overrides.OuterPlumes, v => Overrides.OuterPlumes = v,
            UwuIfritDashState.Cardinals.Select(b => (b, $"{Name(b)}+{Name((b + 90) % 360)}")).ToArray());
        SettingsGrid.End();
    }

    private static string Name(int bearing) => bearing switch { 0 => "N", 90 => "E", 180 => "S", _ => "W" };
}
