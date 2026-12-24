using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Phase 5's other attacks: the lines of Fulgent Blade, the two Akh Morn stacks and Polarizing Strikes.
public sealed class FruPandoraCheck : IMechanicCheck
{
    internal const uint AkhMornLeft = 40311, AkhMornRight = 40312;
    private const uint AkhMorn = 40310, LightLine = 40317, DarkLine = 40318, LightEcho = 40119, DarkEcho = 40120, LightDown = 4164, DarkDown = 3323;
    internal static readonly uint[] Paths = [40307, 40308, 40118, 40309];
    private const string Lines = "Polarizing Strikes";
    // A line kept its direction within 33 degrees from one wave to the next.
    private const float Turned = 40;

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (FruLog.Struck(pull, pull.Hits.Where(h => Paths.Contains(h.Action)), "Fulgent Blade", "the path of one of the lines", "The lines cross the arena in steps. The party moves through the gaps between them.") is { } struck) yield return struck;
        foreach (var wave in FruLog.Waves(pull, 1, 0, double.MaxValue, AkhMornLeft, AkhMornRight))
        {
            if (!P1Log.StillOpen(pull, wave[0][0].T)) break;
            if (SameGroup(pull, wave) is { } both) yield return both;
            else if (FruLog.Counts(pull, wave[0][0].T) && FruLog.Uneven(pull, wave, 4, "Akh Morn", "Each of the two stacks needs four players.") is { Victims.Count: > 0 } uneven) yield return uneven;
        }
        List<List<Hit>>? before = null;
        foreach (var wave in FruLog.Waves(pull, 1, 0, double.MaxValue, LightLine, DarkLine))
        {
            if (!P1Log.StillOpen(pull, wave[0][0].T)) break;
            var previous = before != null && wave[0][0].T - before[0][0].T < 8 ? before : null;
            before = wave;
            if (SameSide(pull, wave, previous) is { } both) { yield return both; continue; }
            foreach (var (line, down, name) in new[] { (LightLine, LightDown, "light"), (DarkLine, DarkDown, "dark") })
                if (Again(pull, wave.Where(r => r[0].Action == line).SelectMany(r => r).ToList(), down, name) is { } again) yield return again;
        }
    }

    private static List<Member> InBoth(Pull pull, List<List<Hit>> wave)
        => wave.Count != 2 ? [] : P1Log.Members(pull, wave[0].Select(h => h.Target).Intersect(wave[1].Select(h => h.Target)));

    private static string Whom(List<Member> both) => both.Count == 3 ? P1Log.Names(both) : $"{both.Count} players";

    private static Finding? SameGroup(Pull pull, List<List<Hit>> wave)
    {
        if (InBoth(pull, wave) is not { Count: >= 3 } both) return null;
        var t = wave[0][0].T;
        const string rule = "Each stack goes at the closest player on one side of the line Pandora is facing along.";
        return Across(pull, t) is { } across
            ? FruLog.Report(pull, t, "Akh Morn", $"{across.Name} stood on the other half's side of Pandora, so both Akh Morns went to their group", $"{both.Count} players took both. {rule}", wave.SelectMany(r => r), [across], Confidence.Likely)
            : FruLog.Report(pull, t, "Akh Morn", $"Both Akh Morns went to the same group, so {Whom(both)} took both", $"{rule} Nobody is named, because the log doesn't show who the second one was aimed at.", wave.SelectMany(r => r), [], Confidence.Certain);
    }

    // Of a group that took both Akh Morns, whoever drew the one meant for the other half: the closest to
    // Pandora of those standing on the other half's side.
    internal static Member? Across(Pull pull, double t)
    {
        var wave = FruLog.Waves(pull, 1, t - 1, t + 1, AkhMornLeft, AkhMornRight).FirstOrDefault();
        if (wave == null || InBoth(pull, wave) is not { Count: >= 3 } both || pull.HitsOf(AkhMorn, t - 2, t + 1).FirstOrDefault() is not { SourceHeading: var facing } cast) return null;
        var from = cast.SourceAt ?? Vector2.Zero;
        var forward = new Vector2(MathF.Sin(facing), MathF.Cos(facing));
        float Side(Member m) => P1Log.At(pull, m.Id, t) is { } at ? Cross(forward, at - from) : 0;
        var others = pull.Party.Where(m => !both.Contains(m) && !pull.IsDead(m.Id, t) && P1Log.At(pull, m.Id, t) is not null).ToList();
        if (others.Count == 0 || others.Select(m => MathF.Sign(Side(m))).Distinct().ToList() is not [var theirs] || theirs == 0) return null;
        return both.Where(m => MathF.Sign(Side(m)) == theirs).MinBy(m => Vector2.Distance(P1Log.At(pull, m.Id, t)!.Value, from));
    }

    private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    // The lines keep their directions, so one that swings over to the other group followed the player it was aimed at.
    private static Finding? SameSide(Pull pull, List<List<Hit>> wave, List<List<Hit>>? previous)
    {
        if (InBoth(pull, wave) is not { Count: >= 3 } both) return null;
        var t = wave[0][0].T;
        var swung = previous == null ? [] : wave.Where(line => previous.FirstOrDefault(p => p[0].Action == line[0].Action) is { } last
            && MathF.Abs(MathF.IEEERemainder(line[0].SourceHeading - last[0].SourceHeading, MathF.Tau)) * 180 / MathF.PI > Turned).ToList();
        if (swung is [var one] && Aimed(pull, one) is { } aimed)
        {
            var (name, other) = one[0].Action == LightLine ? ("light", "dark") : ("dark", "light");
            var weak = one[0].Action == LightLine ? DarkDown : LightDown;
            var changed = pull.Statuses.Any(s => s.Target == aimed.Id && s.Status == weak && s.Gained < t - 0.3 && s.Gained > t - 6);
            return FruLog.Report(pull, t, Lines, $"{aimed.Name} drew the {name} line into the {other} group, so {Whom(both)} took both lines",
                $"{(changed ? $"They had been first in the {other} line just before and had to change to the {name} side. " : "")}Each line follows one player, and it went to where they were standing instead of to its own side of Pandora.",
                wave.SelectMany(r => r), [aimed], Confidence.Likely);
        }
        return FruLog.Report(pull, t, Lines, $"Both lines went to the same side, so {Whom(both)} took both",
            "Each line follows one player on its side of Pandora. Nobody is named, because the log doesn't show which of the two was in the wrong place.", wave.SelectMany(r => r), [], Confidence.Certain);
    }

    private static Member? Aimed(Pull pull, List<Hit> line)
    {
        var heading = line[0].SourceHeading;
        var from = line[0].SourceAt ?? Vector2.Zero;
        var direction = new Vector2(MathF.Sin(heading), MathF.Cos(heading));
        return line.Where(h => P1Log.At(pull, h.Target, h.T) is not null).MinBy(h => FruLog.Degrees(P1Log.At(pull, h.Target, h.T)!.Value - from, direction)) is { } hit ? pull.Get(hit.Target) : null;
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
