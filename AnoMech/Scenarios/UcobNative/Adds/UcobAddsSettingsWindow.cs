using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UcobNative.Adds;

public sealed class UcobAddsSettingsWindow
{
    private static readonly (PartyRole, string)[] Dps = UcobNativeSettings.Named(UcobAddsState.Dps);
    private static readonly (ushort, string)[] Lines = UcobAddsState.Lines.Select(l => (l, UcobNaelQuotes.Order(UcobNaelQuotes.All[l]))).ToArray();

    public UcobAddsStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (!SettingsGrid.Begin("##ucobadds")) return;
        SettingsGrid.ChoiceRow("First line:", "##ucobaddsl1", Overrides.FirstLine, v => Overrides.FirstLine = v, Lines);
        SettingsGrid.ChoiceRow("Second line:", "##ucobaddsl2", Overrides.SecondLine, v => Overrides.SecondLine = v, Lines);
        SettingsGrid.ChoiceRow("No Hatch, first:", "##ucobaddsu1", Overrides.FirstUnmarked, v => Overrides.FirstUnmarked = v, Dps);
        SettingsGrid.ChoiceRow("No Hatch, second:", "##ucobaddsu2", Overrides.SecondUnmarked, v => Overrides.SecondUnmarked = v, Dps);
        SettingsGrid.End();
    }
}
