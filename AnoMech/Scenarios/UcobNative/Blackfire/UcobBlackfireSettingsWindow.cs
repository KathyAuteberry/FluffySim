using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UcobNative.Blackfire;

public sealed class UcobBlackfireSettingsWindow
{
    private static readonly (PartyRole, string)[] Anyone = UcobNativeSettings.Named(PerRole.All);

    public UcobBlackfireStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##ucobblackfire")) return;
        UwuSettings.ChoiceRow("Nael:", "##ucobblackfiren", Overrides.NaelBearing, v => Overrides.NaelBearing = v, UcobNativeSettings.Bearings);
        UwuSettings.ChoiceRow("Megaflare Dive on:", "##ucobblackfired", Overrides.Dive, v => Overrides.Dive = v, Anyone);
        UwuSettings.ChoiceRow("Tank in the stack:", "##ucobblackfiret", Overrides.MainTankMarked, v => Overrides.MainTankMarked = v, [(true, "MT"), (false, "ST")]);
        SettingsGrid.End();
    }
}
