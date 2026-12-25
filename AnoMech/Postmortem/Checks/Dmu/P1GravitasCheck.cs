using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.DmuNative.GravenImage2;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

// Graven Image 2: Gravitas leaves puddles that nobody may touch until they go off on their own, not
// by standing in one once it has settled and not with a Vitrophyre.
public sealed class P1GravitasCheck : IMechanicCheck
{
    private const string Puddles = "Gravitas puddles", Vitrophyre = "Vitrophyre", Cleave = "Half-room cleave", Soak = "Gravity III";
    // The puddles settle this long after Gravitas lands; until then the party is still walking out.
    private const double Settles = 2.4;
    private const float PuddleReach = 6f;
    // How far from the strategy's spot people stand when it goes well.
    private const float SpreadPlay = 6f, MiddlePlay = 2f;

    public uint Territory => 1363;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (Exploded(pull) is { } exploded) yield return exploded;
        foreach (var set in new[] { 1, 2 })
            if (Clipped(ctx, set) is { } clipped) yield return clipped;
        foreach (var found in Cleaved(pull)) yield return found;
        if (LeftPuddle(pull) is { } left) yield return left;
    }

    private static Finding? Exploded(Pull pull)
    {
        if (pull.HitsOf(ActionId.GravitationalExplosion, 80, 118).FirstOrDefault(h => Pull.IsPlayer(h.Target)) is not { } blast) return null;
        var t = blast.T;
        if (!P1Log.StillOpen(pull, t) || !P1Log.WipedSoonAfter(pull, t)) return null;
        var drops = P1Log.Resolves(pull, ActionId.Gravitas, 80, t).Where(r => r.Count > 0).ToList();
        if (drops.Count == 0) return null;
        var victims = pull.Party.Select(m => m.Id).ToList();
        var last = drops.Max(r => r[0].T);

        if (t - last < Settles)
        {
            if (drops.FirstOrDefault(r => r.Count == 1) is not { } alone || pull.Get(alone[0].Target) is not { } loner) return null;
            return Found(alone[0].T, [loner], $"{loner.Name} wasn't in the Gravitas stack and dropped a puddle alone", "Everyone stacks for Gravitas, so that all four puddles land in one spot.");
        }

        var puddles = drops.SelectMany(r => r.Where(h => h.TargetIndex == r.Min(x => x.TargetIndex)).Select(h => P1Log.At(pull, h.Target, h.T))).OfType<Vector2>().ToList();
        float Gap(uint member, double at) => P1Log.At(pull, member, at) is { } p ? puddles.Min(c => Vector2.Distance(c, p)) : float.MaxValue;

        var spreads = P1Log.Resolves(pull, ActionId.Vitrophyre, t - 0.7, t + 0.2).Where(r => r.Count > 0).ToList();
        if (spreads.Count > 0)
        {
            var near = P1Log.Members(pull, spreads.Select(r => r.MinBy(h => h.TargetIndex)!.Target)).Select(m => (Member: m, Gap: Gap(m.Id, spreads[0][0].T))).OrderBy(x => x.Gap).ToList();
            var close = near.Where(x => x.Gap < near[0].Gap + 0.7f).Select(x => x.Member).ToList();
            return Found(t, close, $"{P1Log.Names(close)} had Vitrophyre too close to the Gravitas puddles and set them off",
                $"{near[0].Member.Name} was {P1Log.Yalms(near[0].Gap)} from the nearest puddle, at {P1Log.Place(P1Log.At(pull, near[0].Member.Id, t) ?? default)}. The spread spots are further out.");
        }

        var inside = pull.Party.Where(m => !pull.IsDead(m.Id, t)).Select(m => (Member: m, Gap: Gap(m.Id, t))).OrderBy(x => x.Gap).ToList();
        if (inside[0].Gap > PuddleReach) return null;
        var touching = inside.Where(x => x.Gap < PuddleReach && x.Gap < inside[0].Gap + 0.7f).Select(x => x.Member).ToList();
        return Found(t, touching, t - last < 4
                ? $"{P1Log.Names(touching)} left the Gravitas puddles too late and set them off"
                : $"{P1Log.Names(touching)} walked into the Gravitas puddles and set them off",
            $"A puddle explodes on the whole party when touched. {inside[0].Member.Name} was {P1Log.Yalms(inside[0].Gap)} from the middle of one.");

        Finding Found(double at, List<Member> who, string summary, string detail) => new(at, Puddles, summary)
        {
            Detail = detail, AtFault = who, Victims = victims, Confidence = who.Count == 1 ? Confidence.Certain : Confidence.Likely, Impact = Impact.Wipes, Until = t + 6,
        };
    }

    private static Finding? Clipped(PullContext ctx, int set)
    {
        var pull = ctx.Pull;
        var (from, to) = set == 1 ? (85, 97) : (103, 115);
        var hits = P1Log.Resolves(pull, ActionId.Vitrophyre, from, to).Where(r => r.Count > 0).ToList();
        if (hits.Count == 0 || !P1Log.FullParty(pull, hits[0][0].T) || !P1Log.StillOpen(pull, hits[0][0].T)) return null;
        // An explosion kills everyone at the same moment and already has its own finding.
        if (pull.HitsOf(ActionId.GravitationalExplosion, hits[0][0].T - 1, hits[0][0].T + 1).Any()) return null;
        var overlap = hits.Where(r => r.Count > 1 && r.Any(h => P1Log.Killed(pull, h))).ToList();
        if (overlap.Count == 0) return null;
        var t = overlap[0][0].T;
        var tethered = pull.Tethers.Where(x => x.Id == TetherId.GravenImage && x.T > t - 14 && x.T < t && P1Log.At(pull, x.Source, x.T) is { X: > 15 }).Select(x => x.Target).ToHashSet();
        var involved = P1Log.Members(pull, overlap.SelectMany(r => r).Select(h => h.Target));
        var atFault = ctx.YanOpening && involved.All(m => m.Role != null)
            ? P1Log.MostOff(involved.Select(m => (m, tethered.Contains(m.Id)
                ? P1Log.OffSpot(P1Log.At(pull, m.Id, t)!.Value, DmuGravenImage2Ai.SpreadSlot(m.Role!.Value, set)) - SpreadPlay : P1Log.At(pull, m.Id, t)!.Value.Length() - MiddlePlay)), 1f)
            : involved;
        var others = involved.Except(atFault).ToList();
        return new(t, Vitrophyre, $"{P1Log.Names(atFault)} stood too close {(others.Count > 0 ? $"to {P1Log.Names(others)}" : "together")} when Vitrophyre hit")
        {
            Detail = "The four with Vitrophyre spread out, the other four wait in the middle.",
            AtFault = atFault, Victims = P1Log.KilledBy(pull, overlap.SelectMany(r => r)), Confidence = others.Count == 0 ? Confidence.Likely : Confidence.Certain, Until = t + 5,
        };
    }

    private static IEnumerable<Finding> Cleaved(Pull pull)
    {
        foreach (var (action, side) in new[] { (ActionId.GravitationalWave, "west"), (ActionId.IntemperateWill, "east") })
            foreach (var hits in P1Log.Resolves(pull, action, 95, 118).Where(r => r.Count > 0 && P1Log.StillOpen(pull, r[0].T)))
            {
                var killed = P1Log.KilledBy(pull, hits);
                if (killed.Count == 0) continue;
                var members = P1Log.Members(pull, killed);
                yield return new(hits[0].T, Cleave, $"{P1Log.Names(members)} stood in the {side} half when the statue cleaved it")
                {
                    AtFault = members, Victims = killed, Confidence = Confidence.Certain, Until = hits[0].T + 4,
                };
            }
    }

    // Four puddles lie on top of each other at each end, and four players share each pile.
    private static Finding? LeftPuddle(Pull pull)
    {
        var hits = P1Log.Resolves(pull, ActionId.GravityIII, 117, 125).Where(r => r.Count > 0).ToList();
        if (hits.Count == 0 || !P1Log.StillOpen(pull, hits[0][0].T) || !P1Log.FullParty(pull, hits[0][0].T)) return null;
        var killed = P1Log.KilledBy(pull, hits.SelectMany(r => r));
        var soaking = hits.SelectMany(r => r).Select(h => h.Target).ToHashSet();
        var missing = pull.Party.Where(m => !soaking.Contains(m.Id)).ToList();
        if (missing.Count is 0 or > 2 || !hits.Any(r => r.Count < 4 && r.Any(h => killed.Contains(h.Target)))) return null;
        var t = hits[0][0].T;
        return new(t, Soak, $"{P1Log.Names(missing)} {P1Log.Were(missing)}n't in the puddles to share Gravity III")
        {
            Detail = "Four players share each pile of puddles.",
            AtFault = missing, Victims = killed, Confidence = Confidence.Certain, Until = t + 4,
        };
    }
}
