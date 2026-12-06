using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UcobNative.Quickmarch;

public sealed class UcobQuickmarchSettingsWindow
{
    private static readonly (PartyRole, string)[] Dps = UcobNativeSettings.Named(UcobQuickmarchState.Dps);

    public UcobQuickmarchStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##ucobquickmarch")) return;
        SettingsGrid.ChoiceRow("Bosses:", "##ucobquickmarchb", Overrides.Bearing, v => Overrides.Bearing = v, UcobNativeSettings.Bearings);
        SettingsGrid.ChoiceRow("DPS without Megaflare:", "##ucobquickmarchd", Overrides.UnmarkedDps, v => Overrides.UnmarkedDps = v, Dps);
        SettingsGrid.End();
    }
}
