using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UcobNative.NaelLines;

public sealed class UcobNaelLinesSettingsWindow
{
    private static readonly (PartyRole, string)[] Anyone = UcobNativeSettings.Named(PerRole.All);

    public UcobNaelLinesStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##ucobnaellines")) return;
        UwuSettings.ChoiceRow("First line ends with:", "##ucobnael1", Overrides.FirstLineChariot, v => Overrides.FirstLineChariot = v, [(true, "Chariot"), (false, "Beam")]);
        UwuSettings.ChoiceRow("Second line ends with:", "##ucobnael2", Overrides.SecondLineChariot, v => Overrides.SecondLineChariot = v, [(true, "Chariot"), (false, "Dynamo")]);
        UwuSettings.ChoiceRow("Third line ends with:", "##ucobnael3", Overrides.ThirdLineChariot, v => Overrides.ThirdLineChariot = v, [(true, "Chariot"), (false, "Dynamo")]);
        UwuSettings.ChoiceRow("First Fire:", "##ucobnaelf1", Overrides.FirstFire, v => Overrides.FirstFire = v, Anyone);
        UwuSettings.ChoiceRow("Second Fire:", "##ucobnaelf2", Overrides.SecondFire, v => Overrides.SecondFire = v, Anyone);
        UwuSettings.ChoiceRow("Raven Dive:", "##ucobnaelraven", Overrides.RavenDive, v => Overrides.RavenDive = v, Anyone);
        SettingsGrid.End();
    }
}
