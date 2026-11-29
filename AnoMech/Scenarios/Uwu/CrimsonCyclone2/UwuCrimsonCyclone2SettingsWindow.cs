using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Uwu.CrimsonCyclone2;

public sealed class UwuCrimsonCyclone2SettingsWindow
{
    public UwuCrimsonCyclone2StateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##uwucc2")) return;
        UwuSettings.ChoiceRow("Top-left nail:", "##uwucc2rot", Overrides.NailRotation, v => Overrides.NailRotation = v,
            UwuNails.Rotations.Select(r => (r, $"{r}°")).ToArray());
        UwuSettings.ChoiceRow("Searing Wind:", "##uwucc2sw", Overrides.SearingWindHealer, v => Overrides.SearingWindHealer = v,
            [(PartyRole.RegenHealer, "H1"), (PartyRole.ShieldHealer, "H2")]);
        SettingsGrid.End();
    }
}
