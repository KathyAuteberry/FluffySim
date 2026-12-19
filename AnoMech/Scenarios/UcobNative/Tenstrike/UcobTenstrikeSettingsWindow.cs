using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UcobNative.Tenstrike;

public sealed class UcobTenstrikeSettingsWindow
{
    private static readonly (PartyRole, string)[] Anyone = UcobNativeSettings.Named(PerRole.All);

    public UcobTenstrikeStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##ucobtenstrike")) return;
        SettingsGrid.ChoiceRow("Hatch on:", "##ucobtenstrikeh", Overrides.Hatch, v => Overrides.Hatch = v, Anyone);
        SettingsGrid.ChoiceRow("First Earth Shaker on:", "##ucobtenstrikee", Overrides.FirstEarthShaker, v => Overrides.FirstEarthShaker = v, Anyone);
        SettingsGrid.End();
    }
}
