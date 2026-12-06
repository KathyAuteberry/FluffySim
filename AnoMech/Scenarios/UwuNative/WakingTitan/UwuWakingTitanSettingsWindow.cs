namespace AnoMech.Scenarios.UwuNative.WakingTitan;

public sealed class UwuWakingTitanSettingsWindow
{
    public UwuWakingTitanStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##uwuwakingtitan")) return;
        SettingsGrid.ChoiceRow("Titan jumps:", "##uwuwtland", Overrides.Landing, v => Overrides.Landing = v,
            [(0, "N"), (90, "E"), (180, "S"), (270, "W")]);
        SettingsGrid.ChoiceRow("Hole:", "##uwuwthole", Overrides.HoleSide, v => Overrides.HoleSide = v,
            [(1, "Titan's left"), (-1, "Titan's right")]);
        SettingsGrid.End();
    }
}
