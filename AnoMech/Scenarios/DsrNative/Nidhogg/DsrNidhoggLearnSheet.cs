using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.DsrNative.Nidhogg;

// What the player's Dive from Grace number and arrow mean, the same for every strat.
public static class DsrNidhoggLearnSheet
{
    public const float NumbersGivenAt = 22.45f;
    public const float ArrowsGivenAt = 28.15f;
    public const float SoulTethersGivenAt = 83.96f;
    public const float SoulTethersResolve = 91.10f;
    public static readonly float[] DiveTimes = [37.28f, 47.27f, 58.29f];

    private static readonly string[] Columns = ["Mechanic", "Your debuff", "Means"];

    public static LearnSheet Build(DsrNidhoggState state, PartyRole role)
    {
        var line = state.Lines[role];
        var dive = DiveTimes[line - 1];
        var arrow = state.Arrows[role];
        var rows = new List<LearnSheetRow>
        {
            new(NumbersGivenAt, dive, (ushort)(3003 + line), ["Dive from Grace", $"Number {line}", $"Dived in wave {line}, at {dive:0}s"]),
            new(ArrowsGivenAt, dive, (ushort)(arrow switch { DiveArrow.Up => 2756, DiveArrow.Down => 2757, _ => 2755 }), ["Your tower", arrow switch
            {
                DiveArrow.Up => "Spineshatter Dive (up arrow)",
                DiveArrow.Down => "Elusive Jump (down arrow)",
                _ => "High Jump (circle)",
            }, arrow switch
            {
                DiveArrow.Up => "Your tower drops 14y in front of you",
                DiveArrow.Down => "Your tower drops 14y behind you",
                _ => "Your tower drops right under you",
            }]),
        };
        if (state.SoulTetherTargets.Contains(role))
            rows.Add(new(SoulTethersGivenAt, SoulTethersResolve, 0, ["Soul Tether", "Tethered", "A tank must take it off you"]));
        return new LearnSheet(Columns, rows);
    }
}
