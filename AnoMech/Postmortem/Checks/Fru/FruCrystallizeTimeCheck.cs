using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Crystallize Time: four players with Wyrmclaw each take a dragon head, the four with Wyrmfang use the
// puddles those leave, and everyone's spells go off in between.
public sealed class FruCrystallizeTimeCheck : IMechanicCheck
{
    private const string Mechanic = "Crystallize Time";
    private const uint Start = 40298, Claw = 3263, Fang = 3264, Head = 40241, HeadsLeft = 40242, Aero = 40280, HasAero = 2463, Blizzard = 40279, HasBlizzard = 2462,
        Unholy = 40277, HasUnholy = 2454, Maelstrom = 40299, TidalFirst = 40252, Tidal = 40253, Wings = 40332, Surecast = 160, ArmsLength = 1209;
    private const string HeadRule = "Taking a head hits everybody within 12y, and only whoever still has Wyrmclaw survives that.";
    private const int Lethal = 300_000;
    // The two with Dark Blizzard take theirs about 14.5 seconds in, the two with Dark Aero by 20.7 seconds.
    private const double FirstHeads = 17, SecondHeads = 21, FangEnds = 40;

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (pull.HitsOf(Start).FirstOrDefault(h => Pull.IsPlayer(h.Target)) is not { } start) yield break;
        var (from, to) = (start.T, start.T + 45);
        List<StatusSpan> With(uint status) => pull.Statuses.Where(s => s.Status == status && Pull.IsPlayer(s.Target) && s.Gained > from - 2 && s.Gained < from + 5).ToList();
        var (claws, fangs) = (With(Claw), With(Fang));
        if (claws.Count != 4 || fangs.Count != 4) yield break;

        foreach (var found in Heads(pull, from, to, claws)) yield return found;
        if (Blizzards(pull, from, to, claws) is { } blizzard) yield return blizzard;
        if (Aeros(pull, from, to) is { } aero) yield return aero;
        if (Stack(pull, from, to, fangs) is { } stack) yield return stack;
        if (FruLog.Struck(pull, pull.HitsOf(Maelstrom, from, to), Mechanic, "an hourglass", "The hourglasses go off in pairs around the arena.") is { } hourglass) yield return hourglass;
        if (FruLog.Struck(pull, pull.HitsOf(TidalFirst, from, to).Concat(pull.HitsOf(Tidal, from, to)), Mechanic, "Tidal Light", "It moves across the arena in steps, once from each of two sides.") is { } tidal) yield return tidal;
        if (Fanged(pull, from, fangs) is { } fanged) yield return fanged;
        foreach (var push in pull.HitsOf(Wings, from, from + 60).Where(h => Pull.IsPlayer(h.Target)).GroupBy(h => h.Seq).Select(g => g.First()))
            if (Pushed(pull, push.T) is { } pushed) yield return pushed;
    }

    private static IEnumerable<Finding> Heads(Pull pull, double from, double to, List<StatusSpan> claws)
    {
        var took = new HashSet<uint>();
        foreach (var head in FruLog.Resolves(pull, from, to, Head).Where(r => r.Count > 0).OrderBy(r => r[0].T))
        {
            var t = head[0].T;
            var takers = head.Where(h => claws.Any(s => s.Target == h.Target) && !took.Contains(h.Target) && h.Damage < Lethal).Select(h => h.Target).ToList();
            var late = pull.Get(head.FirstOrDefault(h => claws.Any(s => s.Target == h.Target) && !took.Contains(h.Target))?.Target ?? 0);
            foreach (var id in takers) took.Add(id);
            if (takers.Count == 2)
            {
                var both = P1Log.Members(pull, takers);
                yield return new(t, Mechanic, $"{P1Log.Names(both)} took the same dragon head, so another one was left over")
                    { Detail = HeadRule, AtFault = both, Victims = LeftOver(pull, t, to), Confidence = Confidence.Likely, Until = to };
                continue;
            }
            var caught = P1Log.Members(pull, head.Where(h => h.Damage >= Lethal && !takers.Contains(h.Target) && h.Target != late?.Id).Select(h => h.Target));
            if (caught.Count == 0 || !P1Log.StillOpen(pull, t)) continue;
            var hits = head.Where(h => h.Damage >= Lethal);
            if (late == null)
            {
                var nobody = P1Log.Members(pull, claws.Select(s => s.Target).Where(id => !took.Contains(id)));
                var (whose, cause) = Untaken(pull, nobody, from, t);
                if (FruLog.Report(pull, t, Mechanic, $"{P1Log.Names(caught)} died to a dragon head that was still there{(nobody.Count is 1 or 2 ? $", because {P1Log.Names(nobody)} never took one" : "")}", $"It went off at {ReportText.Clock(t)}.{cause} {HeadRule}", hits, whose, cause == "" ? Confidence.Certain : Confidence.Likely) is { } left)
                    yield return left with { T = Math.Min(t, from + SecondHeads) };
                continue;
            }
            // Late counts from when it was due: whatever the wait led to comes after that.
            var due = from + (claws.First(s => s.Target == late.Id).Duration < 25 ? FirstHeads : SecondHeads);
            if ((t > due
                    ? FruLog.Report(pull, t, Mechanic, $"{late.Name} took their dragon head too late and too close to {P1Log.Names(caught)}", $"They took it at {ReportText.Clock(t)}.{(pull.Deaths.LastOrDefault(d => d.Victim == late.Id && d.T > from && d.T < t) is { } died ? $" {FruLog.Why(pull, died)}" : "")} {HeadRule}", hits, [late], Confidence.Likely)
                    : FruLog.Report(pull, t, Mechanic, $"{P1Log.Names(caught)} stood too close to the dragon head {late.Name} took", HeadRule, hits, caught, Confidence.Likely)) is { } found) yield return found with { T = Math.Min(t, due) };
        }

        if (pull.HitsOf(HeadsLeft, from, from + 50).FirstOrDefault(h => Pull.IsPlayer(h.Target)) is not { } ended) yield break;
        var never = P1Log.Members(pull, claws.Select(s => s.Target).Where(id => !took.Contains(id)));
        var (atFault, why) = Untaken(pull, never, from, ended.T);
        // Dated to when the heads come, as nothing that happens after that can still save the party.
        yield return new(from + 14, Mechanic, never.Count is 1 or 2 ? $"{P1Log.Names(never)} never took their dragon head" : "A dragon head was left over")
        {
            Detail = "Any head that is left when Crystallize Time ends kills the whole party." + why, AtFault = atFault, Victims = FruLog.DiedAfter(pull, ended.T, 5), Confidence = why == "" ? Confidence.Certain : Confidence.Likely, Until = ended.T + 5,
        };
    }

    // Whoever died before taking their head isn't at fault for the head, only for a death of their own making.
    private static (IReadOnlyList<Member> AtFault, string Why) Untaken(Pull pull, List<Member> never, double from, double t)
    {
        if (never.Count is not (1 or 2)) return ([], "");
        var deaths = never.Select(m => pull.Deaths.FirstOrDefault(d => d.Victim == m.Id && d.T > from && d.T < t - 0.5)).OfType<Death>().ToList();
        return (never.Where(m => deaths.All(d => d.Victim != m.Id)).Concat(deaths.SelectMany(d => FruLog.Blamed(pull, d))).Distinct().ToList(),
            string.Concat(deaths.Select(d => $" {FruLog.Because(pull, d)}")));
    }

    // Everyone a head hit that nobody was left to take.
    private static List<uint> LeftOver(Pull pull, double after, double to)
        => FruLog.KilledBy(pull, pull.HitsOf(Head, after + 5, to).Where(h => Pull.IsPlayer(h.Target) && h.Damage >= Lethal).ToList());

    // Dark Blizzard is a ring: safe right next to whoever has it, or well away.
    private static Finding? Blizzards(Pull pull, double from, double to, List<StatusSpan> claws)
    {
        if (FruLog.Resolves(pull, from, to, Blizzard).Select(r => (Hits: r, Killed: FruLog.KilledBy(pull, r).Count)).Where(x => x.Killed > 0).OrderByDescending(x => x.Killed).FirstOrDefault().Hits is not { } hits
            || !P1Log.StillOpen(pull, hits[0].T)) return null;
        var t = hits[0].T;
        var struck = P1Log.Members(pull, hits.Select(h => h.Target));
        if (struck.Select(m => P1Log.At(pull, m.Id, t)).OfType<Vector2>().ToList() is not { Count: > 0 } spots) return null;
        var middle = spots.Aggregate((a, b) => a + b) / spots.Count;
        var holder = P1Log.Members(pull, FruLog.Holders(pull, HasBlizzard, t)).Select(m => (Member: m, At: P1Log.At(pull, m.Id, t))).Where(x => x.At is { } && struck.All(s => s != x.Member)).OrderBy(x => Vector2.Distance(x.At!.Value, middle)).FirstOrDefault();
        const string rule = "Dark Blizzard III is a ring around whoever has it: safe right next to them, or more than 12y away.";
        if (holder.At is not { } at) return null;
        var spot = claws.Any(s => s.Target == holder.Member.Id) ? new Vector2(12.5f, 0) : new Vector2(9, 15);
        return Vector2.Distance(new(MathF.Abs(at.X), at.Y), spot) > 5
            ? FruLog.Report(pull, t, Mechanic, $"{holder.Member.Name} was out of position with Dark Blizzard III and hit {P1Log.Names(struck)}", $"They were {(P1Log.Place(at).EndsWith("edge") ? "at" : "in")} {P1Log.Place(at)}. {rule}", hits, [holder.Member], Confidence.Likely)
            : FruLog.Report(pull, t, Mechanic, $"{P1Log.Names(struck)} stood in {holder.Member.Name}'s Dark Blizzard III", rule, hits, struck.Count <= 2 ? struck : [], Confidence.Likely);
    }

    private static Finding? Aeros(Pull pull, double from, double to)
    {
        var aeros = FruLog.Resolves(pull, from, to, Aero).Where(r => r.Count > 0).ToList();
        if (aeros.Count != 2 || !P1Log.StillOpen(pull, aeros[0][0].T)) return null;
        var t = aeros[0][0].T;
        var twice = P1Log.Members(pull, aeros[0].Select(h => h.Target).Intersect(aeros[1].Select(h => h.Target)));
        if (twice.Count == 0) return null;
        var holders = FruLog.Holders(pull, HasAero, t);
        const string rule = "The two with Dark Aero III go to opposite sides, one southwest and one southeast.";
        if (holders.Count == 2 && holders.All(id => twice.Any(m => m.Id == id)))
            return FruLog.Report(pull, t, Mechanic, $"{P1Log.Names(pull, holders)} both went to the same side with Dark Aero III", rule, aeros.SelectMany(r => r), P1Log.Members(pull, holders), Confidence.Certain);
        return twice.Count > 2 ? null : FruLog.Report(pull, t, Mechanic, $"{P1Log.Names(twice)} {P1Log.Were(twice)} hit by both Dark Aeros", rule, aeros.SelectMany(r => r), twice, Confidence.Likely);
    }

    private static Finding? Stack(Pull pull, double from, double to, List<StatusSpan> fangs)
    {
        if (FruLog.Resolves(pull, from, to, Unholy).FirstOrDefault(r => r.Count > 0) is not { Count: < 4 } stack || !FruLog.Counts(pull, stack[0].T)) return null;
        var t = stack[0].T;
        var missing = P1Log.Members(pull, fangs.Select(s => s.Target).Where(id => stack.All(h => h.Target != id)));
        const string rule = "The four with Wyrmfang share it in the north, next to whoever has Dark Eruption.";
        if (missing.Count == 3 && P1Log.Members(pull, FruLog.Holders(pull, HasUnholy, t)) is [var holder])
            return FruLog.Report(pull, t, Mechanic, $"{holder.Name} had Unholy Darkness and was not with the others", rule, stack, [holder], Confidence.Likely);
        return missing.Count is 1 or 2 ? FruLog.Report(pull, t, Mechanic, $"{P1Log.Names(missing)} {P1Log.Were(missing)} not in the Unholy Darkness stack", rule, stack, missing, Confidence.Likely) : null;
    }

    // Wyrmfang kills whoever still has it at the end.
    private static Finding? Fanged(Pull pull, double from, List<StatusSpan> fangs)
    {
        if (Judge.Collapse(pull) is not { } collapse) return null;
        var kept = fangs.Where(s => (s.Lost ?? s.Gained + s.Duration) > from + FangEnds).Select(s => s.Target)
            .Where(id => pull.Deaths.Any(d => d.Victim == id && P1Log.Fell(d) && d.T >= collapse.T - 0.05 && d.T > from + FangEnds + 2 && d.T < from + FangEnds + 4)).ToList();
        if (kept.Count == 0) return null;
        var who = P1Log.Members(pull, kept);
        var heads = FruLog.Resolves(pull, from, from + 26, Head).Count(r => r.Count > 0);
        return new(from + 33, Mechanic, $"{P1Log.Names(who)} never stepped into a puddle to clear Wyrmfang")
        {
            Detail = heads < 4 ? $"Only {heads} dragon heads had been taken, so there were only {heads} puddles for four players." : "Every dragon head leaves one puddle, and each clears one player. Whoever still has Wyrmfang when Crystallize Time ends dies.",
            AtFault = heads < 4 ? [] : who, Victims = kept, Confidence = heads < 4 ? Confidence.Likely : Confidence.Certain, Until = from + FangEnds + 4,
        };
    }

    private static Finding? Pushed(Pull pull, double t)
    {
        if (Judge.Collapse(pull) is not { } collapse) return null;
        var off = P1Log.Members(pull, pull.Deaths.Where(d => pull.Get(d.Victim) != null && d.T >= collapse.T - 0.05 && d.T > t && d.T < t + 6 && P1Log.Fell(d) && Flew(pull, d, t)
                                                                && !Held(pull, d.Victim, t)).Select(d => d.Victim));
        if (off.Count == 0) return null;
        var why = off.Select(m => pull.Statuses.LastOrDefault(s => s.Target == m.Id && s.Status is Surecast or ArmsLength && s.Gained > t - 20 && s.Gained < t + 3)).ToList();
        return new(t, "Hallowed Wings", $"{P1Log.Names(off)} {P1Log.Were(off)} pushed off the arena by Hallowed Wings")
        {
            Detail = string.Join(" ", off.Zip(why, (m, s) => s == null ? $"{m.Name} had no Arm's Length or Surecast up." : s.Gained > t ? $"{m.Name} used {s.Name} {Seconds(s.Gained - t)} seconds too late." : $"{m.Name}'s {s.Name} ran out {Seconds(t - (s.Lost ?? s.Gained + s.Duration))} seconds before it.")),
            AtFault = off, Victims = off.Select(m => m.Id).ToList(), Confidence = Confidence.Certain, Until = t + 6,
        };
    }

    // The push shows about two seconds after its hit, and the log often stops tracking somebody in the middle of it.
    private static bool Flew(Pull pull, Death death, double t)
    {
        if (P1Log.LeftPlatform(pull, death) is var left && left < t + 3.2 && left < death.T) return left >= t;
        if (P1Log.At(pull, death.Victim, t + 0.5) is not { } stood || pull.TrackOf(death.Victim, t + 1, Math.Min(death.T, t + 3.5)).ToList() is not { Count: > 0 } track) return false;
        var moved = track[^1].At - stood;
        return moved.Length() > 5 && MathF.Min(MathF.Abs(moved.X), MathF.Abs(moved.Y)) < 1;
    }

    private static string Seconds(double s) => s.ToString("F1", CultureInfo.InvariantCulture);

    private static bool Held(Pull pull, uint id, double t) => pull.Statuses.Any(s => s.Target == id && s.Status is Surecast or ArmsLength && s.Gained <= t && (s.Lost ?? s.Gained + s.Duration) >= t);
}
