using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static System.FormattableString;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

// The last Double-trouble Trap: supports stack west, DPS east. Each burst needs its holder and three more.
internal static class GravenImage3Trap
{
    private const string Mechanic = "Double-trouble Trap";
    private const int Needed = 3;
    private static Vector2 Spot(bool support, bool holds) => new((support ? -1f : 1f) * (holds ? 8f : 4.5f), 0f);

    public static IEnumerable<Finding> Check(GravenImage3Facts facts)
    {
        if (facts.TrapAt is not { } t) yield break;
        var pull = facts.Pull;
        var hits = pull.HitsOf(ActionId.DoubleTroubleTrapBurst, t - 0.5, t + 1).ToList();
        var dead = hits.Where(h => facts.DiedWithin(h.Target, h.T, 4)).Select(h => h.Target).Distinct().ToList();
        if (dead.Count == 0) yield break;
        var holders = pull.Party.Where(m => pull.StatusesOf(m.Id, StatusId.DoubleTroubleTrap).Any(s => s.ActiveAt(t - 0.8))).ToList();

        if (hits.GroupBy(h => h.Target).Any(g => g.Count() > 1) && holders.FirstOrDefault(m => facts.At(m, t) is { } at && at.X < 0 != m.IsSupport) is { } stray)
        {
            yield return new(t, Mechanic, $"{stray.Name} took their trap to the {(stray.IsSupport ? "DPS" : "tanks and healers")}, so two traps burst on the same group")
            {
                Detail = "Tanks and healers stack west and DPS stack east, one trap in each group.",
                AtFault = [stray], Victims = dead, Confidence = Confidence.Certain, Impact = Impact.Wipes, Until = t + 5,
            };
            yield break;
        }

        foreach (var holder in holders)
        {
            var group = pull.Party.Where(m => m.IsSupport == holder.IsSupport && m != holder).ToList();
            var victims = group.Where(m => dead.Contains(m.Id)).Select(m => m.Id).ToList();
            var taken = pull.Resolves(ActionId.DoubleTroubleTrapBurst, t - 0.5, t + 1).Where(g => g.Any(h => victims.Contains(h.Target))).Select(g => g.Count()).DefaultIfEmpty(Needed).Min();
            var missing = group.Where(m => facts.Alive(m, t) && hits.All(h => h.Target != m.Id)).ToList();
            if (victims.Count == 0 || taken >= Needed || missing.Count == 0) continue;

            var atFault = missing;
            var why = "";
            if (missing is [var one] && facts.At(one, t) is { } at && facts.At(holder, t) is { } from && Vector2.Distance(at, from) < 8f)
            {
                atFault = [.. Blame.Culprits(Blame.Split([(holder, from, Spot(holder.IsSupport, true)), (one, at, Spot(holder.IsSupport, false))], p => Vector2.Distance(p[0], p[1])))];
                if (atFault.Count == 0) atFault = missing;
                why = Invariant($"{one.Name} was {Vector2.Distance(at, from):F1}y from {holder.Name}, just out of reach.");
            }
            else if (missing.FirstOrDefault(m => facts.Arrows.Any(a => a.Rider == m && a.RiddenAt < t)) is { } carried) why = $"{carried.Name} had stepped into an arrow and was carried away.";
            // Someone already running for the edge wasn't the mistake; what made them run is not in the log.
            var givingUp = missing.All(m => facts.DiedWithin(m.Id, t - 1, 5) && facts.At(m, t) is { } p && p.Length() > 10f);
            yield return new(t, Mechanic, atFault.SequenceEqual(missing)
                ? $"{TeleTrouncingCheck.Names(missing)} {(missing.Count == 1 ? "was" : "were")} missing from {holder.Name}'s trap stack, which killed {TeleTrouncingCheck.Names(victims.Select(pull.Get).OfType<Member>())}"
                : $"{TeleTrouncingCheck.Names(atFault)} stood too far out, so {(atFault is [var only] && only == holder ? "their" : holder.Name + "'s")} trap stack was one player short")
            {
                Detail = $"The burst needs all four {(holder.IsSupport ? "tanks and healers in the west" : "DPS in the east")}. {why}".TrimEnd(),
                AtFault = atFault, Victims = victims, Impact = Impact.Wipes, Until = t + 5,
                Confidence = givingUp ? Confidence.Possible : why == "" || atFault.Count > 1 ? Confidence.Likely : Confidence.Certain,
                Evidence = [new(t, $"The burst hit {taken} player{(taken == 1 ? "" : "s")} besides the holder.")],
            };
        }
    }
}
