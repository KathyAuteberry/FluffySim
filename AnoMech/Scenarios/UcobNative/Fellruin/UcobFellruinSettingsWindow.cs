using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UcobNative.Fellruin;

public sealed class UcobFellruinSettingsWindow
{
    private static readonly (PartyRole, string)[] Anyone = UcobNativeSettings.Named(PerRole.All);

    private static readonly (int, string)[] Spots = [(300, "NW"), (60, "NE"), (180, "S")];

    public UcobFellruinStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##ucobfellruin")) return;
        SettingsGrid.ChoiceRow("Line:", "##ucobfellruinl", Overrides.RavenFirst, v => Overrides.RavenFirst = v,
            [(true, "Spread → In → Spread"), (false, "In → Spread → Spread")]);
        SettingsGrid.ChoiceRow("Nael:", "##ucobfellruinn", Overrides.NaelBearing, v => Overrides.NaelBearing = v, Spots);
        SettingsGrid.ChoiceRow("Twintania:", "##ucobfellruint", Overrides.TwintaniaBearing, v => Overrides.TwintaniaBearing = v, Spots);
        SettingsGrid.ChoiceRow("Raven Dive:", "##ucobfellruinr", Overrides.RavenDive, v => Overrides.RavenDive = v, Anyone);
        SettingsGrid.End();
    }
}
