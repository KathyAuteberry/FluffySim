using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Uwu.SpinyPlume;

public sealed class UwuSpinyPlumeSettingsWindow
{
    public UwuSpinyPlumeStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##uwuspiny")) return;
        UwuSettings.ChoiceRow("Mistral Song:", "##uwuspinysong", Overrides.MistralSongHealer, v => Overrides.MistralSongHealer = v,
            [(PartyRole.RegenHealer, "H1"), (PartyRole.ShieldHealer, "H2")]);
        SettingsGrid.End();
    }
}
