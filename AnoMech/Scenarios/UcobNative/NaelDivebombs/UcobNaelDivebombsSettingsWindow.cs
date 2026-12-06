using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UcobNative.NaelDivebombs;

public sealed class UcobNaelDivebombsSettingsWindow
{
    private static readonly (PartyRole, string)[] Baiters = UcobNativeSettings.Named(PerRole.All.Where(r => r != PartyRole.OffTank));

    public UcobNaelDivebombsStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##ucobdivebombs")) return;
        SettingsGrid.ChoiceRow("Line:", "##ucobdiveline", Overrides.MeteorFirst, v => Overrides.MeteorFirst = v,
            [(true, "Meteor → Dalamud"), (false, "Dalamud → Beam")]);
        SettingsGrid.ChoiceRow("First bait:", "##ucobdive1", Overrides.FirstBait, v => Overrides.FirstBait = v, Baiters);
        SettingsGrid.ChoiceRow("Second bait:", "##ucobdive2", Overrides.SecondBait, v => Overrides.SecondBait = v, Baiters);
        SettingsGrid.ChoiceRow("Third bait:", "##ucobdive3", Overrides.ThirdBait, v => Overrides.ThirdBait = v, Baiters);
        SettingsGrid.End();
    }
}
