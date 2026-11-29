using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Uwu.CrimsonCyclone1;

public sealed class UwuCrimsonCyclone1SettingsWindow
{
    public UwuCrimsonCyclone1StateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##uwucc1")) return;
        UwuSettings.ChoiceRow("Top-left nail:", "##uwucc1rot", Overrides.NailRotation, v => Overrides.NailRotation = v,
            UwuNails.Rotations.Select(r => (r, $"{r}°")).ToArray());
        UwuSettings.ChoiceRow("First Searing Wind:", "##uwucc1sw", Overrides.FirstSearingWindHealer, v => Overrides.FirstSearingWindHealer = v,
            [(PartyRole.RegenHealer, "H1"), (PartyRole.ShieldHealer, "H2")]);
        SettingsGrid.End();
    }
}
