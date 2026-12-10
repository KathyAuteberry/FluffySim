using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UcobNative.GrandOctet;

public sealed class UcobGrandOctetSettingsWindow
{
    private static readonly (PartyRole, string)[] Anyone = UcobNativeSettings.Named(PerRole.All);

    public UcobGrandOctetStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##ucobgrandoctet")) return;
        SettingsGrid.ChoiceRow("Bahamut:", "##ucobgrandoctetb", Overrides.BahamutBearing, v => Overrides.BahamutBearing = v, UcobNativeSettings.Bearings);
        SettingsGrid.ChoiceRow("Nael's dive on:", "##ucobgrandoctetn", Overrides.NaelBait, v => Overrides.NaelBait = v, Anyone);
        SettingsGrid.ChoiceRow("Twintania's dive on:", "##ucobgrandoctett", Overrides.TwintaniaBait, v => Overrides.TwintaniaBait = v, Anyone);
        SettingsGrid.End();
    }
}
