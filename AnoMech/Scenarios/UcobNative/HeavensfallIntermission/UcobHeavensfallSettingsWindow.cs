using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UcobNative.HeavensfallIntermission;

public sealed class UcobHeavensfallSettingsWindow
{
    public UcobHeavensfallStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##ucobheavensfall")) return;
        UwuSettings.ChoiceRow("First cones hit:", "##ucobheavensfallcones", Overrides.FirstBurstOnTheCardinals,
            v => Overrides.FirstBurstOnTheCardinals = v, [(true, "N / NE / E …"), (false, "between them")]);
        UwuSettings.ChoiceRow("Second cones hit:", "##ucobheavensfallcones2", Overrides.SecondBurstOnTheCardinals,
            v => Overrides.SecondBurstOnTheCardinals = v, [(true, "N / NE / E …"), (false, "between them")]);
        SettingsGrid.End();
    }
}
