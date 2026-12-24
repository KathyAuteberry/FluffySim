using AnoMech.Scenarios.UcobNative.Exaflares;

namespace AnoMech.Scenarios.UcobNative.GoldenBahamut;

public sealed class UcobGoldenBahamutSettingsWindow
{
    public UcobGoldenBahamutStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##ucobgolden")) return;
        for (var i = 0; i < Overrides.ExaflareDirections.Length; i++)
        {
            var set = i;
            UcobExaflaresSettingsWindow.Row($"Exaflare {set + 1} toward:", $"##ucobgoldenexa{set}", Overrides.ExaflareDirections[set],
                v => Overrides.ExaflareDirections[set] = v);
        }
        SettingsGrid.End();
    }
}
