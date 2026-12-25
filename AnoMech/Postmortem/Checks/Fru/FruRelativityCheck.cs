using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Ultimate Relativity: three rounds of fire outside and a stack in the middle, each followed by lasers
// from the hourglasses, and at the end everyone is pulled back to where their rewind was set.
public sealed class FruRelativityCheck : IMechanicCheck
{
    private const string Mechanic = "Ultimate Relativity";
    private const uint Start = 40266, Fire = 40276, Stack = 40277, Ice = 40279, LaserCast = 40291, FirstLaser = 40235, TurningLaser = 40292, Eruption = 40274;
    private const uint FireHeld = 2455, IceHeld = 2462, EruptionHeld = 2460;
    private const float Outside = 10, AtHourglass = 5, Middle = 5, RewindOut = 7.7f;

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (pull.Hits.FirstOrDefault(h => h.Action == Start && Pull.IsPlayer(h.Target)) is not { } start) yield break;
        var held = pull.Statuses.Where(s => s.Gained > start.T - 1 && s.Gained < start.T + 8 && pull.Get(s.Target) != null).ToList();
        foreach (var found in Fires(pull, held, start.T).Concat(Lasers(pull, held, start.T)).Concat(Rewinds(pull, held, start.T)).Concat(Eyes(pull, start.T))) yield return found;
    }

    // Spells also go off when their holder dies, which is nobody's position.
    private static List<Member> Due(Pull pull, List<StatusSpan> held, uint status, double t)
        => P1Log.Members(pull, held.Where(s => s.Status == status && Math.Abs(s.Gained + s.Duration - t) < 3).Select(s => s.Target));

    private static IEnumerable<Finding> Fires(Pull pull, List<StatusSpan> held, double start)
    {
        foreach (var expected in new[] { 11.9, 21.9, 31.9 })
        {
            var t = start + expected;
            if (!FruLog.Counts(pull, t)) continue;
            var burning = Due(pull, held, FireHeld, t);
            foreach (var fire in FruLog.Resolves(pull, t - 0.6, t + 0.6, Fire).Where(f => f.Count > 1 && P1Log.KilledBy(pull, f).Count > 0))
            {
                var caught = P1Log.Members(pull, fire.Select(h => h.Target));
                var inside = caught.Where(m => burning.Contains(m) && Out(pull, m, t) < Outside).ToList();
                var strayed = caught.Where(m => !burning.Contains(m) && Out(pull, m, t) > Middle).ToList();
                if (inside.Count == 0 && strayed.Count == 0) continue;
                yield return inside.Count > 0
                    ? FruLog.Report(pull, t, Mechanic, $"{P1Log.Names(inside)} had Dark Fire III and {P1Log.Were(inside)} still in the middle when it went off", FireRule, fire, inside, Confidence.Certain)!
                    : FruLog.Report(pull, t, Mechanic, $"{P1Log.Names(strayed)} {P1Log.Were(strayed)} too close to a Dark Fire III outside", FireRule, fire, strayed, Confidence.Certain)!;
            }
            if (Due(pull, held, IceHeld, t) is [var ice] && pull.HitsOf(Ice, t - 0.6, t + 0.6).Where(h => Pull.IsPlayer(h.Target)).ToList() is { Count: > 0 } frozen
                && P1Log.KilledBy(pull, frozen) is { Count: > 0 } killed)
            {
                var hit = P1Log.Members(pull, killed);
                yield return Out(pull, ice, t) > 3
                    ? FruLog.Report(pull, t, Mechanic, $"{ice.Name} wasn't in the middle when their Dark Blizzard III went off", IceRule, frozen, [ice], Confidence.Certain)!
                    : FruLog.Report(pull, t, Mechanic, $"{P1Log.Names(hit)} {P1Log.Were(hit)} hit by Dark Blizzard III, only {P1Log.Yalms(hit.Max(m => Out(pull, m, t)))} from the middle", IceRule, frozen, hit, Confidence.Certain)!;
            }
            if (pull.HitsOf(Stack, t - 0.6, t + 0.6).Where(h => Pull.IsPlayer(h.Target)).ToList() is { Count: > 0 } stack && P1Log.KilledBy(pull, stack).Count > 0)
            {
                var missing = pull.Party.Where(m => !burning.Contains(m) && stack.All(h => h.Target != m.Id)).ToList();
                var loner = missing.Count > 1 && stack.Count == 1 && P1Log.Together(pull, missing, t) ? pull.Get(stack[0].Target) : null;
                if (missing.Count > 0 && (loner != null
                        ? FruLog.Report(pull, t, Mechanic, $"{loner.Name} wasn't with the others for the stack in the middle", FireRule, stack, [loner], Confidence.Likely)
                        : FruLog.Report(pull, t, Mechanic, $"{P1Log.Names(missing)} {P1Log.Were(missing)} missing from the stack in the middle", FireRule, stack, missing.Count <= 2 ? missing : [], missing.Count <= 2 ? Confidence.Certain : Confidence.Likely)) is { } alone) yield return alone;
            }
        }
    }

    private const string FireRule = "Whoever has Dark Fire III takes it far outside; everyone else shares the stack in the middle.";
    private const string IceRule = "Dark Blizzard III is a ring around its holder in the middle. It is safe right beside them or further than 12y away.";

    // Which of the three rounds of lasers a player takes follows from their debuffs.
    private static int Round(Member m, List<StatusSpan> held)
        => held.FirstOrDefault(s => s.Target == m.Id && s.Status == FireHeld) is { } fire ? fire.Duration switch { < 15 => 2, < 25 => 3, _ => 1 }
            : held.Any(s => s.Target == m.Id && s.Status == IceHeld) ? m.IsSupport ? 2 : 1 : 0;

    private static IEnumerable<Finding> Lasers(Pull pull, List<StatusSpan> held, double start)
    {
        var round = 0;
        var explained = new HashSet<uint>();
        foreach (var expected in new[] { 17.0, 27.1, 38.1 })
        {
            round++;
            var first = pull.HitsOf(FirstLaser, start + expected - 1.5, start + expected + 1.5).Where(h => Pull.IsPlayer(h.Target)).ToList();
            var glasses = pull.Casts.Where(c => c.Action == LaserCast && c.T > start + expected - 6 && c.T < start + expected).Select(c => c.At).OfType<Vector2>().ToList();
            if (first.Count == 0 || glasses.Count == 0 || !P1Log.StillOpen(pull, first[0].T)) continue;
            var t = first[0].T;
            var turning = pull.HitsOf(TurningLaser, t, t + 6).Where(h => Pull.IsPlayer(h.Target)).ToList();
            var due = pull.Party.Where(m => Round(m, held) == round).ToList();
            // Hit without having had to take one: by the first beam itself, or by it turning over them next.
            var wrongly = first.Where(h => due.All(m => m.Id != h.Target)).Select(h => h.Target).ToHashSet();
            var hits = first.Concat(turning.Where(h => wrongly.Contains(h.Target))).ToList();
            if (due.Count != glasses.Count || FruLog.KilledBy(pull, hits).Count == 0) continue;
            if (Laser(pull, t, due, glasses, first, wrongly, hits) is { } found)
            {
                explained.UnionWith(found.Victims);
                yield return found with { Until = t + 7 };
            }
        }
        if (FruLog.Struck(pull, pull.HitsOf(TurningLaser, start, start + 55).Where(h => !explained.Contains(h.Target)), Mechanic, "a laser as it turned",
                "The lasers turn after the first beam. Take the beam, then step into the middle against the turn.") is { } struck) yield return struck;
    }

    private static Finding? Laser(Pull pull, double t, List<Member> due, List<Vector2> glasses, List<Hit> first, HashSet<uint> wrongly, List<Hit> hits)
    {
        const string rule = "Each hourglass aims its laser at the closest player, so everyone whose turn it is needs their own one and has to stand on its outside.";
        var at = due.ToDictionary(m => m, m => P1Log.At(pull, m.Id, t));
        Vector2? Glass(Member m) => at[m] is { } spot && glasses.MinBy(g => Vector2.Distance(g, spot)) is var near && Vector2.Distance(near, spot) < AtHourglass ? near : null;
        var victims = P1Log.Names(pull, FruLog.KilledBy(pull, hits));

        var absent = due.Where(m => Glass(m) == null).ToList();
        if (absent.Count > 0)
        {
            var (atFault, why) = Raised(pull, absent, t - 40, t);
            var raised = absent.All(m => pull.Deaths.Any(d => d.Victim == m.Id && d.T < t && d.T > t - 40));
            return FruLog.Report(pull, t, Mechanic, $"{P1Log.Names(absent)} {P1Log.Were(absent)} not at an hourglass for their laser{(raised ? " after an earlier death" : "")}, so it hit {victims}", $"{rule}{why}", hits, atFault, why != "" ? Confidence.Likely : Confidence.Certain);
        }
        var shared = due.GroupBy(m => Glass(m)!.Value).FirstOrDefault(g => g.Count() > 1);
        if (shared != null)
        {
            var free = glasses.Where(g => due.All(m => Glass(m) != g)).ToList();
            var both = shared.ToList();
            var place = P1Log.Place(free[0]).Replace("the ", "").Replace(" edge", "");
            return free.Count == 1 && Misplaced(pull, t, due, glasses, free[0], both) is var (who, why)
                ? FruLog.Report(pull, t, Mechanic, $"{who.Name} went to {both.First(m => m != who).Name}'s hourglass instead of the {place} one, and that laser hit {victims}", $"{rule} {why}", hits, [who], Confidence.Likely)
                : FruLog.Report(pull, t, Mechanic, $"{P1Log.Names(both)} went to the same hourglass, so nobody took the {place} one and it hit {victims}", $"{rule} Nobody is named, because the log doesn't show which of them belonged at the other one.", hits, [], Confidence.Likely);
        }
        var inside = due.Where(m => at[m]!.Value.Length() < Glass(m)!.Value.Length() - 1 && first.Any(h => h.Target == m.Id)).ToList();
        if (inside.Count > 0 && first.Count > glasses.Count)
            return FruLog.Report(pull, t, Mechanic, $"{P1Log.Names(inside)} stood on the inside of {(inside.Count == 1 ? "their" : "the")} hourglass, so the laser went through the middle", rule, hits, inside, Confidence.Certain);
        var took = P1Log.Members(pull, wrongly).Where(m => P1Log.At(pull, m.Id, t) is { } spot && glasses.Any(g => Vector2.Distance(g, spot) < AtHourglass)).ToList();
        return took.Count == 0 ? null
            : FruLog.Report(pull, t, Mechanic, $"{P1Log.Names(took)} stood at an hourglass when it was somebody else's turn, and {P1Log.Were(took)} closer to it", rule, hits, took, Confidence.Likely);
    }

    // Two of the three hourglasses are next to each other and the third is across from them. Of the three
    // players, two are DPS and one isn't, or the other way round, and that one goes across. The party's
    // marks say which of the two goes where.
    private static (Member Who, string Why)? Misplaced(Pull pull, double t, List<Member> due, List<Vector2> glasses, Vector2 free, List<Member> both)
    {
        if (due.Count != 3 || both.Count != 2 || glasses.Where(g => glasses.All(o => o == g || FruLog.Degrees(g, o) > 120)).ToList() is not [var across]) return null;
        if (due.GroupBy(m => m.IsSupport).FirstOrDefault(g => g.Count() == 1)?.Single() is not { } single) return null;
        var kind = single.IsSupport ? "tank or healer" : "DPS";
        if (free == across) return both.Contains(single) ? (single, $"The only {kind} of the three takes the one across from the other two.") : null;
        if (both.Contains(single)) return (both.First(m => m != single), $"{single.Name} was the only {kind} of the three, who takes the one across from the other two.");
        IEnumerable<uint> Signs(Vector2 glass) => Marks.Where(x => x.Clockwise == (FruLog.Octant(glass) - FruLog.Octant(across) + 8) % 8).Select(x => x.Sign);
        bool Holds(Member m, Vector2 glass) => Signs(glass).Any(x => pull.SignHolder(x, t) == m.Id);
        var taken = glasses.First(g => g != free && g != across);
        if (both.Where(m => Holds(m, free)).ToList() is [var one] && !Holds(one, taken)) return (one, "Their mark put them at the other one.");
        // Two who wore the same mark one after the other each had a reason to be there.
        return both.Where(m => Holds(m, taken)).ToList() is [var right] && both.First(m => m != right) is var other
               && !pull.Signs.Any(x => x.On && x.Target == other.Id && x.T < t && x.T > t - 40 && Signs(taken).Contains(x.Id))
            ? (other, $"{right.Name} had the mark for that one.") : null;
    }

    // Attack 1 and 2 and Bind 1 and 2, with how many eighths clockwise of the hourglass across theirs is.
    private static readonly (uint Sign, int Clockwise)[] Marks = [(0, 3), (1, 5), (5, 5), (6, 3)];

    private static IEnumerable<Finding> Rewinds(Pull pull, List<StatusSpan> held, double start)
    {
        const string rule = "Everyone is pulled back to where they were when their rewind was set. Dark Eruption hits everybody near its holder, so it has to be set well outside, and the stack in the middle.";
        var resolves = FruLog.Resolves(pull, start + 40, start + 48, Eruption);
        if (!resolves.Any(r => r.Count > 1 && P1Log.KilledBy(pull, r).Count > 0)) yield break;
        var hits = resolves.SelectMany(r => r).ToList();
        var t = hits[0].T;
        if (!P1Log.StillOpen(pull, t)) yield break;
        var holders = P1Log.Members(pull, held.Where(s => s.Status == EruptionHeld).Select(s => s.Target)).Where(m => resolves.Any(r => r.Count > 1 && r.Any(h => h.Target == m.Id))).ToList();
        var middle = holders.Where(m => Out(pull, m, t) < Middle).ToList();
        if (middle.Count > 0)
        {
            var (atFault, why) = Raised(pull, middle, start, t);
            var raised = middle.All(m => pull.Deaths.Any(d => d.Victim == m.Id && d.T > start && d.T < t));
            yield return FruLog.Report(pull, t, Mechanic, raised
                    ? $"{P1Log.Names(middle)} had died earlier and lost their rewind, so Dark Eruption went off in the middle"
                    : $"{P1Log.Names(middle)} set {(middle.Count == 1 ? "their" : "the")} rewind in the middle with Dark Eruption on {(middle.Count == 1 ? "them" : "both")}",
                $"{rule}{why}", hits, atFault, why != "" ? Confidence.Likely : Confidence.Certain)!;
            yield break;
        }
        var close = holders.Where(m => Out(pull, m, t) < RewindOut).ToList();
        if (close.Count > 0 && FruLog.Report(pull, t, Mechanic, $"{P1Log.Names(close)} set {(close.Count == 1 ? "their" : "the")} rewind only {P1Log.Yalms(close.Min(m => Out(pull, m, t)))} from the middle, so Dark Eruption reached the stack",
                rule, hits, close, Confidence.Likely) is { } reached) yield return reached;
    }

    // Whoever was raised in between isn't at fault for what their death cost them, only whoever caused that death.
    private static (List<Member> AtFault, string Why) Raised(Pull pull, List<Member> who, double from, double t)
    {
        var deaths = who.Select(m => pull.Deaths.LastOrDefault(d => d.Victim == m.Id && d.T > from && d.T < t)).OfType<Death>().ToList();
        return (who.Where(m => deaths.All(d => d.Victim != m.Id)).Concat(deaths.SelectMany(d => FruLog.Blamed(pull, d))).Distinct().ToList(),
            string.Concat(deaths.Select(d => $" {FruLog.Because(pull, d)}")));
    }

    // Looking at one of the eyes is a Doom that nothing removes. Its death can come late enough that somebody
    // the party no longer healed dies first.
    private static IEnumerable<Finding> Eyes(Pull pull, double start)
    {
        if (Judge.Collapse(pull) is not { } collapse) yield break;
        var looked = pull.Statuses.Where(s => s.Status == FruLog.Doom && s.Gained > start + 40 && s.Gained < start + 50 && pull.Get(s.Target) != null).Select(s => s.Target).Distinct()
            .Select(id => pull.Deaths.FirstOrDefault(d => d.Victim == id && P1Log.Fell(d) && d.T > start + 45 && d.T < start + 60)).OfType<Death>().ToList();
        if (looked.Count == 0) yield break;
        var t = pull.Statuses.First(s => s.Status == FruLog.Doom && s.Gained > start + 40).Gained - 0.6;
        if (!P1Log.StillOpen(pull, t)) yield break;
        var unhealed = pull.Deaths.Where(d => d.T >= collapse.T - 0.05 && !looked.Contains(d) && DeathCause.Fatal(pull, d).Hit is { } hit && FruRaidDamageCheck.Expected.ContainsKey(hit.Action)
                                              && hit.T > looked[0].T && hit.T < looked[0].T + 10 && looked.Any(l => pull.IsDead(l.Victim, hit.T))).Select(d => d.Victim).ToList();
        // Somebody raised in time cost the party nothing it couldn't afford.
        if (unhealed.Count == 0 && looked.All(d => d.T < collapse.T - 0.05)) yield break;
        var who = P1Log.Members(pull, looked.Select(d => d.Victim));
        yield return new(t, Mechanic, $"{P1Log.Names(who)} looked at a Shadoweye and got Doom")
        {
            Detail = $"Everyone has to face away from the players with Shadoweye when it goes off. The Doom kills a few seconds later and can't be removed.{(unhealed.Count > 0 ? $" {P1Log.Names(pull, unhealed)} then died to an attack that needed the whole party's healing and mitigation." : "")}",
            AtFault = who, Victims = [.. who.Select(m => m.Id), .. unhealed], Confidence = Confidence.Likely, Until = looked[0].T + 14,
        };
    }

    private static float Out(Pull pull, Member m, double t) => P1Log.At(pull, m.Id, t)?.Length() ?? 0;
}
