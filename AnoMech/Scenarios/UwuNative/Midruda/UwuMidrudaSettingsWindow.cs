using System.Linq;

namespace AnoMech.Scenarios.UwuNative.Midruda;

public sealed class UwuMidrudaSettingsWindow
{
    public UwuMidrudaStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##uwumidruda")) return;
        SettingsGrid.ChoiceRow("Sisters:", "##uwumidrudasisters", Overrides.Sisters, v => Overrides.Sisters = v,
            UwuMidrudaState.CardinalPairs.Select((p, i) => (i, $"{Name(p.Chirada)}+{Name(p.Suparna)}")).ToArray());
        SettingsGrid.End();
    }

    private static string Name(int bearing) => bearing switch { 0 => "N", 90 => "E", 180 => "S", _ => "W" };
}
