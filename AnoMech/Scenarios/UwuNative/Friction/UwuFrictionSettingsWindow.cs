using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UwuNative.Friction;

public sealed class UwuFrictionSettingsWindow
{
    public UwuFrictionStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##uwufriction")) return;
        SettingsGrid.ChoiceRow("Mistral Song:", "##uwufrictionsong", Overrides.MistralSongHealer, v => Overrides.MistralSongHealer = v,
            [(PartyRole.RegenHealer, "H1"), (PartyRole.ShieldHealer, "H2")]);
        SettingsGrid.End();
    }
}
