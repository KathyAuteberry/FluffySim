using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

// Revolting Ruin III: two cones, the first at the top of Kefka's enmity list and the second at the
// next in line, so the other tank provokes in between and the marked tank takes both.
// Hyperdrive: three hits in a row on whoever is tanking.
public sealed class P1TankbusterCheck : IMechanicCheck
{
    private const string Ruin = "Revolting Ruin III", Hyperdrive = "Hyperdrive";
    private const uint HyperdriveId = 0xC24B, Provoke = 0x1D6D;
    private static readonly uint[] Invulnerabilities = [0x1E, 0x2B, 0xE36, 0x3F18];
    // Listed as evidence only, so a missing one costs a detail and not a verdict.
    private static readonly HashSet<uint> Defensives =
        [0x4A7, 0xEFB, 0x2EA, 0xA7A, 0x49A, 0x496, 0xA94, 0x4C2, 0xA72, 0x4A9, 0x4AB, 0x72A, 0x72E, 0xA76, 0xA7B, 0x52, 0x32A, 0x32B, 0x199, 0x72C];

    public uint Territory => 1363;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        foreach (var from in new[] { 8, 88 })
            if (RevoltingRuin(ctx.Pull, from, from + 17) is { } ruin) yield return ruin;
        foreach (var from in new[] { 60, 128 })
            if (HyperdriveDeath(ctx.Pull, from, from + 17) is { } drive) yield return drive;
    }

    private static Finding? RevoltingRuin(Pull pull, double from, double to)
    {
        if (P1Log.Resolves(pull, ActionId.RevoltingRuin, from, to).FirstOrDefault(r => r.Count > 0) is not { } first) return null;
        var second = P1Log.Resolves(pull, ActionId.RevoltingRuinSecond, from, to).FirstOrDefault(r => r.Count > 0) ?? [];
        if (!P1Log.StillOpen(pull, first[0].T)) return null;
        var killed = P1Log.KilledBy(pull, first.Concat(second));
        if (killed.Count == 0) return null;
        var mark = pull.Markers.LastOrDefault(m => m.Id == LockonId.Tankbuster && m.T >= from && m.T < first[0].T);
        if (pull.Get(mark?.Target ?? first[0].Target) is not { } marked) return null;
        var hit = first.FirstOrDefault(h => h.Target == marked.Id) ?? first[0];
        var end = (second.Count > 0 ? second[0].T : hit.T) + 4;
        var start = mark?.T ?? hit.T - 5;

        if (!marked.IsTank)
            return pull.Party.Any(m => m.IsTank && !pull.IsDead(m.Id, start))
                ? new(start, Ruin, $"Kefka was on {marked.Name} instead of a tank, so the tankbuster went to them")
                {
                    Detail = "A tank needs to hold the most enmity before the marker appears.",
                    Victims = killed, Confidence = Confidence.Certain, Impact = Impact.Wipes, Until = end,
                }
                : null;

        var clipped = P1Log.Members(pull, first.Where(h => h.Target != marked.Id && killed.Contains(h.Target)).Select(h => h.Target));
        if (clipped.Count > 0) return InCone(pull, hit.T, marked, clipped, killed, end);

        if (killed.Contains(marked.Id) && P1Log.Killed(pull, hit)) return TooHard(pull, Ruin, marked, hit, killed, end);

        if (second.Count == 0) return null;
        if (second.FirstOrDefault(h => h.Target == marked.Id) is { } both)
        {
            clipped = P1Log.Members(pull, second.Where(h => h.Target != marked.Id && killed.Contains(h.Target)).Select(h => h.Target));
            return clipped.Count > 0 ? InCone(pull, both.T, marked, clipped, killed, end) : TooHard(pull, Ruin, marked, both, killed, end);
        }

        // The second cone missed the marked tank although they were up: Kefka never changed hands.
        if (pull.Party.FirstOrDefault(m => m.IsTank && m != marked) is not { } other || pull.IsDead(marked.Id, second[0].T) || second.All(h => h.Target != other.Id)) return null;
        var provoke = pull.HitsOf(Provoke, start, second[0].T).FirstOrDefault(h => h.Source == other.Id);
        return new(second[0].T, Ruin, provoke == null
            ? $"{other.Name} didn't provoke, so the second hit went to {other.Name} instead of {marked.Name}"
            : $"{other.Name}'s Provoke didn't take Kefka in time, so the second hit went to {other.Name} instead of {marked.Name}")
        {
            Detail = $"The second hit goes to the player with the second most enmity. {other.Name} should provoke as soon as the marker appears on {marked.Name}.",
            AtFault = [other],
            Victims = killed,
            Confidence = provoke == null ? Confidence.Certain : Confidence.Likely,
            Until = end,
        };
    }

    private static Finding InCone(Pull pull, double t, Member marked, List<Member> clipped, List<uint> killed, double end)
        => new(t, Ruin, $"{P1Log.Names(clipped)} stood in the tankbuster cone aimed at {marked.Name}")
        {
            Detail = "Only the marked tank belongs in front of Kefka; everyone else stays behind him.",
            AtFault = clipped, Victims = killed, Confidence = Confidence.Certain, Until = end,
        };

    private static Finding? HyperdriveDeath(Pull pull, double from, double to)
    {
        var hits = P1Log.Resolves(pull, HyperdriveId, from, to).Where(r => r.Count > 0).ToList();
        if (hits.Count == 0 || !P1Log.StillOpen(pull, hits[0][0].T)) return null;
        if (pull.Get(hits[0].MinBy(h => h.TargetIndex)!.Target) is not { IsTank: true } tank) return null;
        var until = hits[^1][0].T + 4;
        if (hits.Skip(1).FirstOrDefault(r => r.All(h => h.Target != tank.Id)) is { } missed && P1Log.KilledBy(pull, missed) is { Count: > 0 } party
            && pull.Deaths.FirstOrDefault(d => d.Victim == tank.Id && P1Log.Fell(d) && d.T > hits[0][0].T - 4 && d.T < missed[0].T + 2) is { } fall)
            return new(P1Log.LeftPlatform(pull, fall), Hyperdrive, $"{tank.Name} left the platform before Hyperdrive was over, so the next hit went into the party")
            {
                Detail = "Three hits follow each other on the tank.",
                AtFault = [tank], Victims = [tank.Id, .. party], Confidence = Confidence.Certain, Until = until,
            };
        if (hits.SelectMany(r => r).FirstOrDefault(h => h.Target == tank.Id && P1Log.Killed(pull, h)) is not { } deadly) return null;
        var victims = P1Log.KilledBy(pull, hits.SelectMany(r => r).Where(h => h.T >= deadly.T));
        var found = TooHard(pull, Hyperdrive, tank, deadly, victims, until);
        // The second set outdamages a tank's health, so it is taken with an invulnerability.
        if (from < 100 || pull.Hits.Any(h => h.Source == tank.Id && Invulnerabilities.Contains(h.Action) && h.T <= deadly.T)) return found;
        return found with
        {
            Summary = $"{tank.Name} took Hyperdrive without an invulnerability and died to {P1Log.Thousands(deadly.Damage)} damage",
            Detail = "These hits need an invulnerability, and it hadn't been used this pull." + (victims.Count > 1 ? " With the tank dead, the next hit went into the party." : ""),
            AtFault = [tank],
        };
    }

    private static Finding TooHard(Pull pull, string mechanic, Member tank, Hit hit, List<uint> victims, double until)
    {
        var missed = Mitigation.Missed(pull, hit);
        var before = pull.HitsOf(hit.Action, hit.T - 6, hit.T - 0.4).Where(h => h.Target == tank.Id).Sum(h => h.Damage);
        var late = pull.Statuses.Where(s => s.Target == tank.Id && Defensives.Contains(s.Status) && s.Gained > hit.T && s.Gained < hit.T + 1.2).Select(s => s.Name).Distinct().ToList();
        var beside = P1Log.Members(pull, pull.HitsOf(hit.Action, hit.T - 0.2, hit.T + 0.2).Where(h => h.Target != tank.Id && victims.Contains(h.Target)).Select(h => h.Target));
        var evidence = new List<Evidence> { new(hit.T, Mitigation.Describe(pull, hit)) };
        if (late.Count > 0) evidence.Add(new(hit.T, $"Landed too late to count: {string.Join(", ", late)}."));
        return new(hit.T, mechanic, $"{tank.Name} died to the tankbuster: {P1Log.Thousands(hit.Damage)} damage on {P1Log.Thousands(hit.HpBefore)} health{(hit.Damage > hit.HpBefore ? $", {P1Log.Thousands(hit.Damage - hit.HpBefore)} too much" : "")}")
        {
            Detail = (missed is { } gone ? $"{gone.Name} ran out {P1Log.Seconds(gone.Early)} before the hit; with it, {tank.Name} would have lived." : "It needed more mitigation or healing.")
                     + (before > hit.MaxHp * 0.2 ? $" The hits just before it had already taken {P1Log.Thousands(before)}." : hit.HpBefore < hit.MaxHp * 0.95 && hit.Damage < hit.MaxHp ? " At full health it would have been survived too." : "")
                     + (beside.Count > 0 ? $" {P1Log.Names(beside)} stood close enough to be hit too." : "")
                     + (victims.Count > 1 + beside.Count ? " With the tank dead, the next hit went into the party." : ""),
            Victims = victims, Confidence = Confidence.Likely, Until = until, Evidence = evidence,
        };
    }
}
