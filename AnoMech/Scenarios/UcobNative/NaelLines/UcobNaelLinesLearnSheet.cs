using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.UcobNative.NaelLines.UcobNaelLinesScenario;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;

namespace AnoMech.Scenarios.UcobNative.NaelLines;

// Nael's quotes and the player's own Lightnings, Fireballs, Dooms and Raven Dive, the same for
// every strat.
public static class UcobNaelLinesLearnSheet
{
    private static readonly string[] Columns = ["Mechanic", "Yours", "Means"];

    public static LearnSheet Build(UcobNaelLinesState state, PartyRole role)
    {
        var rows = new List<LearnSheetRow>
        {
            new(FirstQuoteAt, FirstLineEndsAt, 0, ["Line 1", "Nael's quote",
                state.FirstLineChariot ? "Dynamo (get in), then Chariot (get out)" : "Dynamo (get in), then Beam (stack)"]),
            new(SecondQuoteAt, SecondLineEndsAt, 0, ["Line 2", "Nael's quote",
                state.SecondLineChariot ? "Beam (stack), then Chariot (get out)" : "Beam (stack), then Dynamo (get in)"]),
            new(ThirdQuoteAt, ThirdLineEndsAt, 0, ["Line 3", "Nael's quote",
                state.ThirdLineChariot ? "Raven Dive, then Chariot (get out)" : "Raven Dive, then Dynamo (get in)"]),
        };
        for (var i = 0; i < state.Lightnings.Count; i++)
            if (state.Lightnings[i].Contains(role))
                rows.Add(new(LightningAt[i] + 1.03f, LightningHitsAt[i], StatusId.Thunderstruck,
                    [$"Chain Lightning {i + 1}", "Thunderstruck", "It explodes on you: keep it off the others"]));
        for (var i = 0; i < state.Fires.Count; i++)
            if (state.Fires[i] == role)
                rows.Add(new(TetherAt[i], FireAt[i], 0, [$"Fireball {i + 1}", "Firehorn's tether", "The fireball lands on you"]));
        for (var set = 0; set < state.Dooms.Count; set++)
        {
            var order = state.Dooms[set].ToList().IndexOf(role);
            if (order < 0) continue;
            rows.Add(new(DoomsAt[set], DoomsAt[set] + DoomSeconds[order], StatusId.Doom,
                [$"Dooms {set + 1}", $"Doom, {Ordinal(order)} to run out", "Cleanse it in a Wings of Salvation puddle"]));
        }
        if (state.RavenDive == role)
            rows.Add(new(ThirdQuoteAt, RavenDiveAt, 0, ["Raven Dive", "Targeted", "Nael leaps onto you"]));
        return new LearnSheet(Columns, rows.OrderBy(r => r.ResolvesAt).ToList());
    }

    private static string Ordinal(int index) => index switch { 0 => "first", 1 => "second", _ => "third" };
}
