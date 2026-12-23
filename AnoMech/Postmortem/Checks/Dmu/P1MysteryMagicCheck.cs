using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.DmuNative.GravenImage1;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

public sealed class P1MysteryMagicCheck : IMechanicCheck
{
    private const string Mechanic = "Mystery Magic";
    private static readonly uint[] Ice = [ActionId.BlizzardShown, ActionId.BlizzardHidden];
    private static readonly uint[] Thunder = [ActionId.ThunderShown, ActionId.ThunderHidden];

    public uint Territory => 1363;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        var fire = Spreads(ctx) ?? Stacks(ctx);
        if (fire != null) yield return fire;
        foreach (var (from, to, mechanic) in new[] { (34.0, 42.0, Mechanic), (50.0, 58.0, Mechanic + " 2"), (84.0, 91.0, "Blizzard III Blowout") })
            foreach (var found in StoodInIt(pull, from, to, mechanic))
                if (fire == null || from > 42) yield return found;
    }

    private static string Told(string name, bool lie) => lie ? $"The {name} Kefka showed was a lie, so the gaps in it were dangerous." : $"The {name} Kefka showed was real.";

    // Null for any other attack.
    internal static string? Told(uint action)
        => Ice.Contains(action) ? Told("Blizzard", action == ActionId.BlizzardHidden) : Thunder.Contains(action) ? Told("Thunder", action == ActionId.ThunderHidden) : null;

    private static IEnumerable<Finding> StoodInIt(Pull pull, double from, double to, string mechanic)
    {
        var hits = pull.Hits.Where(h => h.T >= from && h.T <= to && (Ice.Contains(h.Action) || Thunder.Contains(h.Action)) && Pull.IsPlayer(h.Target)).ToList();
        var dead = new List<(Member Member, string Areas, string Told)>();
        foreach (var group in hits.GroupBy(h => h.Target))
        {
            var first = group.First();
            if (pull.Get(group.Key) is not { } member || pull.IsDead(member.Id, first.T) || !P1Log.StillOpen(pull, first.T)) continue;
            // One area alone is survivable; it kills together with the other one or the hit that follows.
            if (!pull.Hits.Any(h => h.Target == member.Id && h.T >= first.T && h.T < first.T + 2 && !Pull.IsPlayer(h.Source) && P1Log.Killed(pull, h))) continue;
            var areas = new List<(string Name, bool Lie)>();
            if (group.FirstOrDefault(h => Ice.Contains(h.Action)) is { } ice) areas.Add(("Blizzard", ice.Action == ActionId.BlizzardHidden));
            if (group.FirstOrDefault(h => Thunder.Contains(h.Action)) is { } thunder) areas.Add(("Thunder", thunder.Action == ActionId.ThunderHidden));
            dead.Add((member, string.Join(" and ", areas.Select(a => a.Name)), string.Join(" ", areas.Select(a => Told(a.Name, a.Lie)))));
        }
        foreach (var same in dead.GroupBy(d => (d.Areas, d.Told)))
        {
            var members = same.Select(d => d.Member).ToList();
            yield return new(hits[0].T, mechanic, $"{P1Log.Names(members)} stood in the real {same.Key.Areas}")
            {
                Detail = same.Key.Told,
                AtFault = members, Victims = members.Select(m => m.Id).ToList(), Confidence = Confidence.Certain, Until = hits[0].T + 5,
            };
        }
    }

    private static Finding? Spreads(PullContext ctx)
    {
        var pull = ctx.Pull;
        var hits = P1Log.Resolves(pull, ActionId.FlagrantFireSpread, 30, 45).Where(r => r.Count > 0).ToList();
        if (hits.Count == 0 || !P1Log.FullParty(pull, hits[0][0].T) || !P1Log.StillOpen(pull, hits[0][0].T)) return null;
        var killed = P1Log.KilledBy(pull, hits.SelectMany(r => r));
        var overlap = hits.Where(r => r.Count > 1 && r.Any(h => killed.Contains(h.Target))).ToList();
        if (overlap.Count == 0) return null;
        var t = hits[0][0].T;
        var involved = P1Log.Members(pull, overlap.SelectMany(r => r).Select(h => h.Target));
        var atFault = Between(overlap, involved) is { } middle ? [middle]
            : ctx.YanOpening && P1Log.IceSouthwestNortheast(pull, 28, 36) is { } ice ? P1Log.MostOff(involved.Select(m => (m, Off(pull, m, t, ice))), 1f)
            : involved;
        var others = involved.Except(atFault).ToList();
        var wrongQuadrant = atFault.Where(m => pull.Hits.Any(h => h.Target == m.Id && Ice.Contains(h.Action) && h.T > t - 3 && h.T < t)).ToList();
        var evidence = atFault.Select(m => new Evidence(t, $"{m.Name} was at {P1Log.Place(P1Log.At(pull, m.Id, t)!.Value)}{Belongs(m)}.")).ToList();
        if (wrongQuadrant.Count > 0) evidence.Insert(0, new(t - 1, $"The real Blizzard hit {P1Log.Names(wrongQuadrant)}, who had to get out of the wrong quadrant first."));
        return new(t, Mechanic, others.Count == 0
            ? $"{P1Log.Names(atFault)} stood too close together when the fire had to be spread"
            : $"{P1Log.Names(atFault)} stood too close to {P1Log.Names(others)} when the fire had to be spread")
        {
            Detail = "Each player's fire hits everyone near them, and nobody survives two.",
            AtFault = atFault, Victims = killed, Confidence = others.Count == 0 || involved.Any(m => m.Role == null) ? Confidence.Likely : Confidence.Certain, Until = t + 5,
            Evidence = evidence,
        };

        string Belongs(Member m) => ctx.YanOpening && m.Role is { } role && P1Log.IceSouthwestNortheast(pull, 28, 36) is { } i
            ? $"; their spread spot is at {P1Log.Place(DmuGravenImage1Ai.FinalSpot(role, i, stacks: false))}" : "";
    }

    // With three or more, whoever was too close to all of the others while those kept clear of each other.
    private static Member? Between(List<List<Hit>> overlap, List<Member> involved)
    {
        if (involved.Count < 3) return null;
        var close = overlap.SelectMany(r => r.Where(h => h.TargetIndex != r.Min(x => x.TargetIndex)).Select(h => (Owner: r.MinBy(x => x.TargetIndex)!.Target, h.Target))).ToList();
        return involved.Where(m => close.All(p => p.Owner == m.Id || p.Target == m.Id)).ToList() is [var one] ? one : null;
    }

    private static float Off(Pull pull, Member member, double t, bool ice)
    {
        var at = P1Log.At(pull, member.Id, t)!.Value;
        PartyRole[] seats = member.Role is { } role ? [role]
            : member.IsTank ? [PartyRole.MainTank, PartyRole.OffTank]
            : member.IsMelee ? [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB]
            : member.IsHealer ? [PartyRole.RegenHealer, PartyRole.ShieldHealer]
            : [PartyRole.PhysRangedDps, PartyRole.CasterDps];
        return seats.Min(s => P1Log.OffSpot(at, DmuGravenImage1Ai.FinalSpot(s, ice, stacks: false)));
    }

    private static Finding? Stacks(PullContext ctx)
    {
        var pull = ctx.Pull;
        var hits = P1Log.Resolves(pull, ActionId.FlagrantFireStack, 30, 45).Where(r => r.Count > 0).ToList();
        if (hits.Count == 0 || !P1Log.FullParty(pull, hits[0][0].T) || !P1Log.StillOpen(pull, hits[0][0].T)) return null;
        // Surviving a thin stack leaves its players too low for the beams that follow.
        var killed = P1Log.KilledBy(pull, hits.SelectMany(r => r).Concat(pull.HitsOf(ActionId.WaveCannon, 38, 48)));
        if (hits.FirstOrDefault(r => r.Count < 4 && r.Any(h => killed.Contains(h.Target))) is not { } thin) return null;
        var hit = hits.SelectMany(r => r).Select(h => h.Target).ToHashSet();
        var support = pull.Get(thin[0].Target)?.IsSupport;
        // Without the groups, whoever is in neither stack is only missing from this one if the other is full.
        if (!ctx.YanOpening && hits.Count(r => r.Count < 4) != 1) return null;
        var missing = pull.Party.Where(m => (!ctx.YanOpening || m.IsSupport == support) && !hit.Contains(m.Id)).ToList();
        if (missing.Count == 0) return null;
        var t = thin[0].T;
        if (P1Log.Alone(pull, thin, missing, 4) is { } loner)
            return new(t, Mechanic, $"{loner.Name} had the fire stack and wasn't with the rest of the group")
            {
                Detail = $"This fire was a stack{(ctx.YanOpening ? ": tanks and healers share one, damage dealers the other" : " for four players")}. {loner.Name} was at {P1Log.Place(P1Log.At(pull, loner.Id, t)!.Value)}.",
                AtFault = [loner], Victims = killed, Confidence = Confidence.Likely, Until = t + 9,
            };
        return new(t, Mechanic, $"{P1Log.Names(missing)} {P1Log.Were(missing)}n't in the fire stack, and {thin.Count} players weren't enough for it")
        {
            Detail = $"This fire was a stack{(ctx.YanOpening ? ": tanks and healers share one, damage dealers the other" : " for four players")}. {missing[0].Name} was at {P1Log.Place(P1Log.At(pull, missing[0].Id, t)!.Value)}.",
            AtFault = missing, Victims = killed, Confidence = Confidence.Certain, Until = t + 9,
        };
    }
}
