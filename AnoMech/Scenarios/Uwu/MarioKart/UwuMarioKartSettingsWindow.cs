using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Uwu.MarioKart;

public sealed class UwuMarioKartSettingsWindow
{
    public UwuMarioKartStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##uwumario")) return;
        UwuSettings.ChoiceRow("Titan jumps:", "##uwumariojump", Overrides.Jump, v => Overrides.Jump = v,
            [(0, "N"), (90, "E"), (180, "S"), (270, "W")]);
        UwuSettings.ChoiceRow("Gaol:", "##uwumariogaol", Overrides.GaolHealer, v => Overrides.GaolHealer = v,
            [(PartyRole.RegenHealer, "H1"), (PartyRole.ShieldHealer, "H2")]);
        SettingsGrid.End();
    }
}
