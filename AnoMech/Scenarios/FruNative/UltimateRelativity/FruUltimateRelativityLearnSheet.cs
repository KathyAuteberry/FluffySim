using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.FruNative.UltimateRelativity;

// The player's own Relativity debuffs, in the order they go off.
public static class FruUltimateRelativityLearnSheet
{
    public const float DebuffsAt = 13.83f;
    public static readonly float[] FireAt = [24.9f, 34.9f, 44.9f];
    public static readonly float[] LasersAt = [30.03f, 40.07f, 51.06f];
    public static readonly float[] ReturnSavedAt = [29.8f, 39.83f];
    public const float RewindAt = 55.3f;
    public const float FinalAt = 56.9f;
    public const float ShellAt = 61.22f;

    private static readonly string[] Columns = ["Mechanic", "Your debuff", "Means"];

    public static IReadOnlyList<LearnMarker> Timeline { get; } =
    [
        new(FireAt[0], "Fire 1"), new(LasersAt[0], "Lasers 1"),
        new(FireAt[1], "Fire 2"), new(LasersAt[1], "Lasers 2"),
        new(FireAt[2], "Fire 3"), new(LasersAt[2], "Lasers 3"),
        new(RewindAt, "Rewind"), new(FinalAt, "Eruption / Water / Eye"), new(ShellAt, "Shell Crusher"),
    ];

    public static LearnSheet Build(FruUltimateRelativityState state, PartyRole role)
    {
        var rows = new List<LearnSheetRow>();
        if (state.IsIce(role))
            rows.Add(new(DebuffsAt, FireAt[1], 2462, ["Spell", "Dark Blizzard III", "A donut on you: stay in the middle"]));
        else
            rows.Add(new(DebuffsAt, FireAt[state.FireGroup(role) - 1], 2455, ["Spell", "Dark Fire III", "A big circle on you: run out to the edge"]));
        var stack = state.StackTargets.ToList().IndexOf(role);
        if (stack >= 0)
            rows.Add(new(DebuffsAt, FireAt[stack], 2454, ["Spell", "Unholy Darkness", "A stack on you: stay in the middle"]));
        var wave = state.LaserOrder(role);
        rows.Add(new(DebuffsAt, LasersAt[wave - 1], 0, ["Hourglass", $"Laser wave {wave}", "Stand just beside your hourglass to aim it"]));
        rows.Add(new(DebuffsAt, ReturnSavedAt[state.ReturnOrder(role) - 1], 2464, ["Return", "Return", "Saves where you stand; the rewind puts you back"]));
        rows.Add(state.FinalStatus(role) switch
        {
            2461 => new LearnSheetRow(DebuffsAt, FinalAt, 2461, ["Rewind", "Dark Water III", "A stack on you: save your Return in the middle"]),
            2456 => new LearnSheetRow(DebuffsAt, FinalAt, 2456, ["Rewind", "Shadoweye", "Everyone else looks away from you"]),
            _ => new LearnSheetRow(DebuffsAt, FinalAt, 2460, ["Rewind", "Dark Eruption", "A circle on you: save your Return out wide"]),
        });
        rows.Add(new(FinalAt, ShellAt, 0, ["Shell Crusher", "None", "Everyone stacks in the middle"]));
        return new LearnSheet(Columns, rows.OrderBy(r => r.ResolvesAt).ToList());
    }
}
