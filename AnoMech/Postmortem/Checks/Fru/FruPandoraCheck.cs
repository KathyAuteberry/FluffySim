using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Phase 5's other attacks: the lines of Fulgent Blade, the two Akh Morn stacks and Polarizing Strikes.
public sealed class FruPandoraCheck : IMechanicCheck
{
    private const uint AkhMornLeft = 40311, AkhMornRight = 40312, LightLine = 40317, DarkLine = 40318, LightEcho = 40119, DarkEcho = 40120, LightDown = 4164, DarkDown = 3323;
    private static readonly uint[] Paths = [40307, 40308, 40118, 40309];
    private const string Lines = "Polarizing Strikes";

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (FruLog.Struck(pull, pull.Hits.Where(h => Paths.Contains(h.Action)), "Fulgent Blade", "the path of one of the lines", "The lines cross the arena in steps. The party moves through the gaps between them.") is { } struck) yield return struck;
        foreach (var wave in FruLog.Waves(pull, 1, 0, double.MaxValue, AkhMornLeft, AkhMornRight))
        {
            if (!P1Log.StillOpen(pull, wave[0][0].T)) break;
            if (OneSide(pull, wave, "Akh Morn", "Both Akh Morns went to the same group", "Each half of the party has to be on its own side of Pandora.") is { } both) yield return both;
            else if (FruLog.Counts(pull, wave[0][0].T) && FruLog.Uneven(pull, wave, 4, "Akh Morn", "Each of the two stacks needs four players.") is { Victims.Count: > 0 } uneven) yield return uneven;
        }
        foreach (var wave in FruLog.Waves(pull, 1, 0, double.MaxValue, LightLine, DarkLine))
        {
            if (!P1Log.StillOpen(pull, wave[0][0].T)) break;
            if (OneSide(pull, wave, Lines, "Both lines went to the same side", "Each line goes for the closest player on its side of Pandora.") is { } both) { yield return both; continue; }
            foreach (var (line, down, name) in new[] { (LightLine, LightDown, "light"), (DarkLine, DarkDown, "dark") })
                if (Again(pull, wave.Where(r => r[0].Action == line).SelectMany(r => r).ToList(), down, name) is { } again) yield return again;
        }
    }

    private static Finding? OneSide(Pull pull, List<List<Hit>> wave, string mechanic, string says, string rule)
    {
        if (wave.Count != 2) return null;
        var both = P1Log.Members(pull, wave[0].Select(h => h.Target).Intersect(wave[1].Select(h => h.Target)));
        return both.Count < 3 ? null : FruLog.Report(pull, wave[0][0].T, mechanic, $"{says}, so {(both.Count == 3 ? P1Log.Names(both) : $"{both.Count} players")} took both", rule, wave.SelectMany(r => r), [], Confidence.Certain);
    }

    // Being first in a line, or in its echo, makes a player weak to that element for 16 seconds.
    private static Finding? Again(Pull pull, List<Hit> line, uint down, string name)
    {
        var weak = line.Select(h => (Hit: h, Weak: pull.Statuses.FirstOrDefault(s => s.Target == h.Target && s.Status == down && s.Gained < h.T - 0.3 && s.Gained + s.Duration > h.T && (s.Lost ?? h.T) >= h.T))).Where(x => x.Weak != null && FruLog.KilledBy(pull, [x.Hit]).Count > 0).ToList();
        if (weak.Count == 0) return null;
        var t = line[0].T;
        var who = P1Log.Members(pull, weak.Select(x => x.Hit.Target));
        var how = weak.Select(x =>
        {
            var from = pull.Hits.LastOrDefault(h => h.Target == x.Hit.Target && h.Action is LightLine or DarkLine or LightEcho or DarkEcho && h.T <= x.Weak!.Gained && h.T > x.Weak.Gained - 1.5);
            return $"{pull.NameOf(x.Hit.Target)} had {(from?.Action is LightEcho or DarkEcho ? "stood where a line goes off a second time" : "been first in one")} at {ReportText.Clock(x.Weak!.Gained)}.{(from?.Action is LightEcho or DarkEcho ? " Step out right after the first hit." : " Whoever was first changes sides right after it.")}";
        });
        return FruLog.Report(pull, t, Lines, $"{P1Log.Names(who)} took a {name} line while still weak to {name}",
            string.Join(" ", how), line, who.Count <= 2 ? who : [], Confidence.Certain);
    }
}
