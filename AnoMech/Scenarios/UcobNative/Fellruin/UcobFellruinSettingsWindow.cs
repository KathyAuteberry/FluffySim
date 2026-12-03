using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UcobNative.Fellruin;

public sealed class UcobFellruinSettingsWindow
{
    private static readonly (PartyRole, string)[] Anyone = UcobNativeSettings.Named(PerRole.All);

    public UcobFellruinStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##ucobfellruin")) return;
        UwuSettings.ChoiceRow("Line:", "##ucobfellruinl", Overrides.RavenFirst, v => Overrides.RavenFirst = v,
            [(true, "Spread → In → Spread"), (false, "In → Spread → Spread")]);
        UwuSettings.ChoiceRow("Nael:", "##ucobfellruinn", Overrides.NaelBearing, v => Overrides.NaelBearing = v, [(300, "NW"), (60, "NE"), (180, "S")]);
        UwuSettings.ChoiceRow("Raven Dive:", "##ucobfellruinr", Overrides.RavenDive, v => Overrides.RavenDive = v, Anyone);
        SettingsGrid.End();
    }
}
