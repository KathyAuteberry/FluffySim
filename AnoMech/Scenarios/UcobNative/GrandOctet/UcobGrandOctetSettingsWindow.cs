using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UcobNative.GrandOctet;

public sealed class UcobGrandOctetSettingsWindow
{
    private static readonly (PartyRole, string)[] Anyone = UcobNativeSettings.Named(PerRole.All);

    public UcobGrandOctetStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##ucobgrandoctet")) return;
        UwuSettings.ChoiceRow("Bahamut:", "##ucobgrandoctetb", Overrides.BahamutBearing, v => Overrides.BahamutBearing = v, UcobNativeSettings.Bearings);
        UwuSettings.ChoiceRow("Nael dives:", "##ucobgrandoctetn", Overrides.NaelBait, v => Overrides.NaelBait = v, Anyone);
        UwuSettings.ChoiceRow("Twintania dives:", "##ucobgrandoctett", Overrides.TwintaniaBait, v => Overrides.TwintaniaBait = v, Anyone);
        SettingsGrid.End();
    }
}
