using System.Collections.Generic;
using AnoMech.Core.Game.Learn;

namespace AnoMech.Scenarios.DmuNative.Forsaken;

// Kefka's four Ends in order, each running from its cast bar to the All Things Ending that follows.
public static class DmuForsakenLearnSheet
{
    private const float AllThingsEndingAfterCast = 17.87f;
    private static readonly string[] Columns = ["Mechanic", "Cast", "Hits"];

    public static LearnSheet Build(DmuForsakenState state, IReadOnlyList<float> endCastTimes)
    {
        var rows = new List<LearnSheetRow>();
        for (var i = 0; i < state.EndAttacks.Length && i < endCastTimes.Count; i++)
        {
            var future = state.EndAttacks[i] == EndAttack.FuturesEnd;
            rows.Add(new(endCastTimes[i], endCastTimes[i] + AllThingsEndingAfterCast, 0,
                [$"End {i + 1}", future ? "Future's End" : "Past's End", future ? "Half facing its target" : "Half away from its target"]));
        }
        return new LearnSheet(Columns, rows);
    }
}
