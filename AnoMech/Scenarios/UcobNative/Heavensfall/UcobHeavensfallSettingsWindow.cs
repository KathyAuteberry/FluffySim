using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UcobNative.Heavensfall;

public sealed class UcobHeavensfallSettingsWindow
{
    public UcobHeavensfallStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##ucobheavensfall")) return;
        SettingsGrid.ChoiceRow("First cones hit:", "##ucobheavensfallcones", Overrides.FirstBurstOnTheCardinals,
            v => Overrides.FirstBurstOnTheCardinals = v, [(true, "N / NE / E …"), (false, "between them")]);
        SettingsGrid.ChoiceRow("Second cones hit:", "##ucobheavensfallcones2", Overrides.SecondBurstOnTheCardinals,
            v => Overrides.SecondBurstOnTheCardinals = v, [(true, "N / NE / E …"), (false, "between them")]);
        SettingsGrid.End();
    }
}
