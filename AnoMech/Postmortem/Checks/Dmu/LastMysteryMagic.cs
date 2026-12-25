using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Scenarios.DmuNative;
using AnoMech.Scenarios.DmuNative.GravenImage3;
using static System.FormattableString;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

// Thunder lines, the statue's gaze and Flagrant Fire, a second apart. Only deaths are reported.
internal static class LastMysteryMagic
{
    private const string Mechanic = "Last Mystery Magic";
    private const int StackSize = 4;
    private const float SpreadReach = 5f;

    public static IEnumerable<Finding> Check(GravenImage3Facts facts)
    {
        var pull = facts.Pull;
        if (pull.Hits.FirstOrDefault(h => h.Action is ActionId.AveMaria or ActionId.IndolentWill && h.T > facts.Start) is { } gaze && !facts.WalkedOutBefore(gaze.T))
        {
            var failed = new[] { Thunder(facts, gaze.T), Gaze(facts, gaze) }.OfType<Finding>().ToList();
            foreach (var finding in failed.Concat(Fire(facts, gaze.T, failed.SelectMany(f => f.Victims).ToHashSet()))) yield return finding;
        }
        foreach (var finding in Enrage(facts)) yield return finding;
    }

    private static bool DiedOf(GravenImage3Facts facts, Hit h) => facts.DiedWithin(h.Target, h.T, 5);

    private static Finding? Thunder(GravenImage3Facts facts, double t)
    {
        var hits = facts.Pull.Hits.Where(h => h.Action is ActionId.ThunderShown or ActionId.ThunderHidden && h.T > t - 3 && h.T < t + 2 && h.Damage > 0).ToList();
        var hit = hits.Where(h => DiedOf(facts, h)).Select(h => facts.Pull.Get(h.Target)).OfType<Member>().Distinct().ToList();
        if (hit.Count == 0) return null;
        var lie = hits[0].Action == ActionId.ThunderHidden;
        return new(hits[0].T, Mechanic, $"{TeleTrouncingCheck.Names(hit)} stood in {(lie ? "the real thunder line" : "a thunder line")} and died")
        {
            Detail = lie ? "Kefka lied about the thunder: the lines that showed were safe and the gaps between them were not." : "Kefka told the truth about the thunder: the lines that showed were real.",
            AtFault = hit, Victims = hit.Select(m => m.Id).ToList(), Confidence = Confidence.Certain, Until = t + 5,
        };
    }

    private static Finding? Gaze(GravenImage3Facts facts, Hit gaze)
    {
        var failed = facts.Pull.HitsOf(gaze.Action, gaze.T - 0.5, gaze.T + 1).Where(h => h.Damage > 0 && DiedOf(facts, h)).Select(h => facts.Pull.Get(h.Target)).OfType<Member>().ToList();
        if (failed.Count == 0) return null;
        var lookAt = gaze.Action == ActionId.AveMaria;
        return new(gaze.T, Mechanic, $"{TeleTrouncingCheck.Names(failed)} {(lookAt ? "did not look at Ave Maria" : "looked at Indolent Will")} and died")
        {
            Detail = lookAt ? "Ave Maria has to be faced: turn north, towards the statue." : "Indolent Will must not be faced: turn south, away from the statue.",
            AtFault = failed, Victims = failed.Select(m => m.Id).ToList(), Confidence = Confidence.Certain, Until = gaze.T + 5,
        };
    }

    private static IEnumerable<Finding> Fire(GravenImage3Facts facts, double t, HashSet<uint> alreadyDead)
    {
        var pull = facts.Pull;
        var thunder = Lines(pull, t);
        var spreads = pull.Resolves(ActionId.FlagrantFireSpread, t - 1, t + 3).Select(g => g.OrderBy(h => h.TargetIndex).ToList()).ToList();
        var done = new HashSet<(uint, uint)>();
        foreach (var g in spreads)
            foreach (var other in g.Skip(1))
            {
                var pair = (System.Math.Min(g[0].Target, other.Target), System.Math.Max(g[0].Target, other.Target));
                if (!done.Add(pair) || pull.Get(g[0].Target) is not { } a || pull.Get(other.Target) is not { } b) continue;
                var dead = new[] { a, b }.Where(m => !alreadyDead.Contains(m.Id) && facts.DiedWithin(m.Id, other.T, 5)).Select(m => m.Id).ToList();
                if (dead.Count == 0 || facts.At(a, other.T) is not { } pa || facts.At(b, other.T) is not { } pb) continue;
                IReadOnlyList<Member> atFault = [];
                var detail = "";
                if (facts.Mana && thunder != null && a.Role is { } ra && b.Role is { } rb)
                {
                    var (sa, sb) = (DmuGravenImage3Ai.FinalSpot(ra, thunder, false), DmuGravenImage3Ai.FinalSpot(rb, thunder, false));
                    atFault = Blame.Culprits(Blame.Split([(a, pa, sa), (b, pb, sb)], p => MathF.Max(0f, SpreadReach + 1f - Vector2.Distance(p[0], p[1]))), least: 0.2f);
                    detail = string.Join(" ", atFault.Select(m => Invariant($"{m.Name}'s own spot was {(m == a ? Vector2.Distance(pa, sa) : Vector2.Distance(pb, sb)):F0}y away, in the {TeleTrouncingCheck.Name(m == a ? sa : sb)}.")));
                }
                yield return new(other.T, Mechanic, atFault is [var one]
                    ? $"{one.Name} stood on {(one == a ? b : a).Name} for the fire spread, and {(dead.Count == 2 ? "both" : pull.NameOf(dead[0]))} died"
                    : $"{a.Name} and {b.Name} stood too close for the fire spread, and {(dead.Count == 2 ? "both" : pull.NameOf(dead[0]))} died")
                {
                    Detail = $"The fire was a spread{Shown(pull, t)}. {detail}".TrimEnd(),
                    AtFault = atFault.Count > 0 ? atFault : [a, b],
                    Victims = dead, Confidence = Confidence.Certain, Until = other.T + 5,
                    Evidence = [new(other.T, Invariant($"They were {Vector2.Distance(pa, pb):F1}y apart; the fire reaches 5y."))],
                };
            }

        var stacks = pull.Resolves(ActionId.FlagrantFireStack, t - 1, t + 3).ToList();
        foreach (var stack in stacks.Where(g => g.Count() < StackSize))
        {
            // Without the groups, whoever is in neither stack is only missing from this one if the other is full.
            if (!facts.Mana && (stacks.Count != 2 || stacks.Count(g => g.Count() < StackSize) != 1)) continue;
            var dead = stack.Where(h => DiedOf(facts, h) && !alreadyDead.Contains(h.Target)).Select(h => h.Target).ToList();
            var inside = stack.Select(h => pull.Get(h.Target)).OfType<Member>().ToList();
            if (dead.Count == 0 || inside.Count == 0) continue;
            var support = inside.Count(m => m.IsSupport) * 2 > inside.Count;
            // With someone dead the stack is short whatever the others do.
            var missing = pull.Party.Where(m => (facts.Mana ? m.IsSupport == support : stacks.All(g => g.All(h => h.Target != m.Id))) && !inside.Contains(m) && !alreadyDead.Contains(m.Id) && facts.Alive(m, stack.First().T)
                && !pull.Deaths.Any(d => d.Victim == m.Id && d.T > t && d.T < t + 4 && facts.WalkedOut(d))).ToList();
            if (missing.Count == 0) continue;
            if (P1Log.Alone(pull, stack.ToList(), missing, StackSize) is { } loner)
            {
                yield return new(stack.First().T, Mechanic, $"{loner.Name} had a fire stack and wasn't with the rest of the group, and it killed them")
                {
                    Detail = $"The fire was two stacks{Shown(pull, t)}{(facts.Mana ? ": DPS north-west, tanks and healers south-east" : " of four")}.",
                    AtFault = [loner], Victims = dead, Confidence = Confidence.Likely, Until = t + 5,
                };
                continue;
            }
            yield return new(stack.First().T, Mechanic, $"{TeleTrouncingCheck.Names(missing)} {(missing.Count == 1 ? "was" : "were")} missing from the {(!facts.Mana ? "" : support ? "tank and healer " : "DPS ")}fire stack, which killed {TeleTrouncingCheck.Names(dead.Select(pull.Get).OfType<Member>())}")
            {
                Detail = $"The fire was two stacks{Shown(pull, t)}{(facts.Mana ? ": DPS north-west, tanks and healers south-east" : " of four")}.",
                AtFault = missing, Victims = dead, Confidence = Confidence.Likely, Until = t + 5,
                Evidence = [new(stack.First().T, $"Only {inside.Count} shared the stack.")],
            };
        }
    }

    private static string Shown(Pull pull, double t)
    {
        var lie = pull.Markers.Any(m => m.Id == LockonId.FireLie && m.T > t - 8 && m.T < t);
        var truth = pull.Markers.Any(m => m.Id == LockonId.FireTruth && m.T > t - 8 && m.T < t);
        return lie ? ", the opposite of the markers, because Kefka lied" : truth ? ", as the markers showed" : "";
    }

    private static ThunderRoll? Lines(Pull pull, double t)
    {
        var real = pull.Hits.Where(h => h.Action is ActionId.ThunderShown or ActionId.ThunderHidden && h.T > t - 3 && h.T < t + 2 && h.SourceAt != null).ToList();
        foreach (var southeast in new[] { true, false })
            foreach (var first in new[] { true, false })
                if (real.Any(h => ThunderRoll.Origins(southeast, first).Any(o => Vector2.Distance(new(o.X, o.Z), h.SourceAt!.Value) < 1f)))
                    return new(false, southeast, first);
        return null;
    }

    private const string EnrageKey = "p1-enrage";
    // UNVERIFIED: seen to end at 14.6% and to enrage at 15.9%, so the limit lies between the two.
    private const double PhaseEndsAt = 0.15;

    // The phase ends early only if Kefka is low enough; otherwise he casts his enrage.
    private static IEnumerable<Finding> Enrage(GravenImage3Facts facts)
    {
        var pull = facts.Pull;
        if (!facts.WipedHere || pull.Casts.FirstOrDefault(c => c.Action == ActionId.LightOfJudgmentEnrage) is not { } cast) yield break;
        var last = pull.Hits.LastOrDefault(h => h.Target == cast.Source && h.T < cast.T && h.MaxHp > 0);
        if (last != null && MarkedDamage.Decisive(pull, 0, cast.T, last.HpBefore - last.MaxHp * PhaseEndsAt, EnrageKey) is { } decisive) yield return decisive;
        yield return new(cast.T, "End of phase 1", $"Kefka had too much HP left{(last == null ? "" : Invariant($" ({100.0 * last.HpBefore / last.MaxHp:F0}%)")) } and cast his enrage")
        {
            Detail = "The party's damage was too low, counting any deaths before this.",
            Victims = pull.Party.Select(m => m.Id).ToList(), Confidence = Confidence.Certain, Impact = Impact.Wipes, Until = cast.T + 15, Key = EnrageKey,
        };
    }
}
