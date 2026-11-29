namespace AnoMech.Scenarios.Uwu.WakingTitan;

public sealed class UwuWakingTitanSettingsWindow
{
    public UwuWakingTitanStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##uwuwakingtitan")) return;
        UwuSettings.ChoiceRow("Titan jumps:", "##uwuwtland", Overrides.Landing, v => Overrides.Landing = v,
            [(0, "N"), (90, "E"), (180, "S"), (270, "W")]);
        UwuSettings.ChoiceRow("Hole:", "##uwuwthole", Overrides.HoleSide, v => Overrides.HoleSide = v,
            [(1, "Titan's left"), (-1, "Titan's right")]);
        SettingsGrid.End();
    }
}
