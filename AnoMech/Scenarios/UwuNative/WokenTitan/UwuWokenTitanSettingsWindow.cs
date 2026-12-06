using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UwuNative.WokenTitan;

public sealed class UwuWokenTitanSettingsWindow
{
    public UwuWokenTitanStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##uwuwokentitan")) return;
        SettingsGrid.ChoiceRow("Titan stands:", "##uwuwokenland", Overrides.Landing, v => Overrides.Landing = v,
            [(0, "N"), (90, "E"), (180, "S"), (270, "W")]);
        SettingsGrid.ChoiceRow("Titan jumps:", "##uwuwokenjump", Overrides.Jump, v => Overrides.Jump = v,
            [(0, "N"), (90, "E"), (180, "S"), (270, "W")]);
        SettingsGrid.ChoiceRow("Gaol:", "##uwuwokengaol", Overrides.GaolHealer, v => Overrides.GaolHealer = v,
            [(PartyRole.RegenHealer, "H1"), (PartyRole.ShieldHealer, "H2")]);
        SettingsGrid.End();
    }
}
