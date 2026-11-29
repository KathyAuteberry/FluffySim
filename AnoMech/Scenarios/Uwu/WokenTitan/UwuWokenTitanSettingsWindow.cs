namespace AnoMech.Scenarios.Uwu.WokenTitan;

public sealed class UwuWokenTitanSettingsWindow
{
    public UwuWokenTitanStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##uwuwokentitan")) return;
        UwuSettings.ChoiceRow("Titan stands:", "##uwuwokenland", Overrides.Landing, v => Overrides.Landing = v,
            [(0, "N"), (90, "E"), (180, "S"), (270, "W")]);
        SettingsGrid.End();
    }
}
