using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UwuNative.InfernalNails;

public sealed class UwuInfernalNailsSettingsWindow
{
    public UwuInfernalNailsStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##uwunails")) return;
        SettingsGrid.ChoiceRow("Top-left nail:", "##uwunailsrot", Overrides.NailRotation, v => Overrides.NailRotation = v,
            UwuNails.Rotations.Select(r => (r, $"{r}°")).ToArray());
        SettingsGrid.ChoiceRow("Searing Wind:", "##uwunailssw", Overrides.SearingWindHealer, v => Overrides.SearingWindHealer = v,
            [(PartyRole.RegenHealer, "H1"), (PartyRole.ShieldHealer, "H2")]);
        SettingsGrid.ChoiceRow("Cyclone Searing Wind:", "##uwunailscsw", Overrides.CycloneSearingWindHealer, v => Overrides.CycloneSearingWindHealer = v,
            [(PartyRole.RegenHealer, "H1"), (PartyRole.ShieldHealer, "H2")]);
        SettingsGrid.End();
    }
}
