using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.DmuNative.GravenImage3;
using static System.FormattableString;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

// The third Graven Image, from the arrows to the end of the phase.
public sealed class TeleTrouncingCheck : IMechanicCheck
{
    private const string Mechanic = "Tele-trouncing";
    private const float SleepRadius = 5f;
    // Nearer than this to their spots is how everyone plays it.
    private const float Loose = 1.5f;

    public uint Territory => 1363;

    public IEnumerable<SeatHint> SeatHints(PullContext ctx) => ctx.Mana ? Hints(ctx.Pull) : [];

    internal static IEnumerable<SeatHint> Hints(Pull pull)
    {
        if (GravenImage3Facts.Read(pull) is not { WillsAt: { } wills } || pull.Party.Any(m => pull.IsDead(m.Id, wills))) yield break;
        yield return new(wills, role => DmuGravenImage3Ai.SpreadSpot(role));
    }

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        if (GravenImage3Facts.Read(ctx.Pull, ctx.Mana) is not { } facts) yield break;
        var trap = facts.TrapAt ?? facts.Start + 21;
        var walks = Walks(facts).ToList();
        // In the order they happen. Once one of them has lost the pull, whatever goes wrong next
        // happens to a party that is giving up.
        foreach (var step in new Func<IEnumerable<Finding>>[]
                 {
                     () => VanishedArrows(facts).GroupBy(f => string.Join(",", f.AtFault.Select(m => m.Id))).Select(Merge),
                     () => walks.Where(f => f.T < trap),
                     () => GravenImage3Trap.Check(facts),
                     () => walks.Where(f => f.T >= trap),
                     () => LastMysteryMagic.Check(facts),
                 })
        {
            var findings = step().ToList();
            foreach (var finding in findings) yield return finding;
            if (findings.Any(f => f.Impact == Impact.Wipes)) yield break;
        }
    }

    private static IEnumerable<Finding> Walks(GravenImage3Facts facts)
    {
        var walks = Unhealed(facts).Concat(Sleep(facts)).Concat((facts.Mana ? GravenImage3Facts.Corners : []).Select(c => UnfinishedCorner(facts, c)).OfType<Finding>()).ToList();
        // A party can live with unridden arrows, so they only explain a wipe when nothing worse happened.
        var worse = walks.Any(f => f.Key != LeftoverKey);
        foreach (var finding in walks.Where(f => !worse || f.Key != LeftoverKey)) yield return finding;
    }

    private const string LeftoverKey = "p1-arrows-left";

    private static Finding Merge(IEnumerable<Finding> same)
    {
        var all = same.ToList();
        return all.Count == 1 ? all[0] : all[0] with
        {
            Detail = string.Join(" ", all.Select(f => f.Detail).Distinct()),
            Victims = all.SelectMany(f => f.Victims).Distinct().ToList(),
            Impact = all.Max(f => f.Impact),
            Evidence = all.SelectMany(f => f.Evidence).ToList(),
        };
    }

    // The Wills hit hard enough to kill anyone still hurt from the trap.
    private static IEnumerable<Finding> Unhealed(GravenImage3Facts facts)
    {
        if (facts.WillsAt is not { } wills) yield break;
        var hits = facts.Pull.Hits.Where(h => h.Action is ActionId.IdyllicWill or ActionId.IndulgentWill && h.T > wills - 1 && h.T < wills + 2).ToList();
        var low = hits.GroupBy(h => h.Target).Where(g => g.Count() == 1).Select(g => g.First())
            .Where(h => h.HpBefore > 0 && h.HpBefore <= h.Damage && facts.DiedWithin(h.Target, h.T, 5) && facts.Pull.Get(h.Target) != null).ToList();
        if (low.Count == 0) yield break;
        yield return new(wills, Mechanic, $"{Names(low.Select(h => facts.Pull.Get(h.Target)!))} died to the statues' hit because their HP was too low")
        {
            Detail = Invariant($"The Wills hit for up to {low.Max(h => h.Damage) / 1000}k. Everyone has to be healed up after the trap."),
            Victims = low.Select(h => h.Target).ToList(), Confidence = Confidence.Certain, Until = wills + 5,
            Evidence = low.Select(h => new Evidence(h.T, Invariant($"{facts.Pull.NameOf(h.Target)} had {h.HpBefore / 1000}k HP and took {h.Damage / 1000}k."))).ToList(),
        };
    }

    // Two arrows dropped close together cancel each other, and someone's ride is gone.
    private static IEnumerable<Finding> VanishedArrows(GravenImage3Facts facts)
    {
        var gone = facts.Arrows.Where(a => a.Cancelled).OrderBy(a => a.T).ToList();
        while (gone.Count > 1)
        {
            var second = gone[^1];
            gone.RemoveAt(gone.Count - 1);
            var first = gone.MinBy(a => Vector2.Distance(a.At, second.At))!;
            var gap = Vector2.Distance(first.At, second.At);
            if (gap > DmuGravenImage3Scenario.ArrowsCollide + 1f) continue;
            gone.Remove(first);
            var killed = GravenImage3Facts.Corners.Where(c => GravenImage3Facts.SameCorner(c, first.Spot) || GravenImage3Facts.SameCorner(c, second.Spot))
                .SelectMany(c => KilledByConfused(facts, ConfusedIn(facts, c))).Distinct().ToList();
            if (Cost(facts, second.T, killed) is not { } cost) continue;

            var own = first.Who == second.Who;
            var atFault = own ? [first.Who] : !facts.Mana ? [] : Blame.Culprits(Blame.Split([(first.Who, first.At, first.Spot), (second.Who, second.At, second.Spot)], at => -Vector2.Distance(at[0], at[1])));
            if (atFault.Count == 1 && !own && new[] { first, second }.All(a => a.Off >= Loose) && MathF.Min(first.Off, second.Off) >= 0.6f * MathF.Max(first.Off, second.Off)) atFault = [first.Who, second.Who];
            var summary = own ? $"{first.Who.Name} dropped both arrows too close together, so they cancelled each other"
                : atFault.Count == 1 ? $"{atFault[0].Name} dropped an arrow next to {(atFault[0] == first.Who ? second : first).Who.Name}'s, so both arrows vanished"
                : $"{first.Who.Name} and {second.Who.Name} dropped their arrows too close together, so both arrows vanished";
            yield return new(second.T, Mechanic, summary)
            {
                Detail = !facts.Mana ? "" : string.Join(" ", new[] { first, second }.Where(a => own ? a.Off == MathF.Max(first.Off, second.Off) : atFault.Contains(a.Who)).Select(Misplaced)),
                AtFault = atFault,
                Victims = cost.Victims,
                Confidence = atFault.Count == 0 ? Confidence.Possible : Confidence.Certain,
                Impact = cost.Impact,
                Until = second.T + 40,
                Evidence = [new(second.T, gap < DmuGravenImage3Scenario.ArrowsCollide ? Invariant($"The two arrows were {gap:F1}y apart; under {DmuGravenImage3Scenario.ArrowsCollide:F0}y they cancel.")
                    : Invariant($"The two arrows landed within about {DmuGravenImage3Scenario.ArrowsCollide:F0}y of each other, close enough to cancel."))],
            };
        }
    }

    // Sleep is aimed at four players and hits everyone near them. A confused player it reaches falls
    // asleep instead of walking, so their arrows never get ridden.
    private static IEnumerable<Finding> Sleep(GravenImage3Facts facts)
    {
        if (facts.WillsAt is not { } wills) yield break;
        var pull = facts.Pull;
        foreach (var resolve in pull.Resolves(ActionId.IdyllicWill, wills - 1, wills + 2).Where(g => g.Count() > 1))
        {
            var hit = resolve.OrderBy(h => h.TargetIndex).ToList();
            if (pull.Get(hit[0].Target) is not { } sleeper) continue;
            foreach (var also in hit.Skip(1))
            {
                if (pull.Get(also.Target) is not { } victim || !facts.Confused(victim)) continue;
                if (Cost(facts, also.T, facts.DiedWithin(victim.Id, also.T, 5) ? [victim.Id] : []) is not { } cost) continue;
                var stood = new[] { victim, sleeper }.Select(m => (Who: m, At: facts.At(m, also.T))).ToList();
                IReadOnlyList<Member> atFault = [victim, sleeper];
                var detail = "";
                if (facts.Mana && stood is [{ At: { } a, Who.Role: { } ra }, { At: { } b, Who.Role: { } rb }])
                {
                    var (sa, sb) = (DmuGravenImage3Ai.SpreadSpot(ra), DmuGravenImage3Ai.SpreadSpot(rb));
                    var named = Blame.Culprits(Blame.Split([(victim, a, sa), (sleeper, b, sb)], at => -Vector2.Distance(at[0], at[1])));
                    if (named.Count > 0) atFault = named;
                    // The one further off counts as well, even where stepping back alone would not have been enough.
                    var (offA, offB) = (Vector2.Distance(a, sa), Vector2.Distance(b, sb));
                    if (atFault.Count == 1 && (atFault[0] == victim ? offB >= Loose && offB > offA : offA >= Loose && offA > offB)) atFault = offA > offB ? [victim, sleeper] : [sleeper, victim];
                    detail = " " + string.Join(" ", atFault.Select(m => m == victim ? OffSpot(m, a, sa, "towards " + sleeper.Name) : OffSpot(m, b, sb, "towards " + victim.Name)));
                }
                var gap = stood is [{ At: { } p }, { At: { } q }] ? Vector2.Distance(p, q) : (float?)null;
                yield return new(also.T, Mechanic, atFault.Count == 1
                    ? $"{atFault[0].Name} stood too close to {(atFault[0] == victim ? sleeper : victim).Name}, so the sleep meant for {sleeper.Name} also hit {victim.Name}"
                    : $"{victim.Name} and {sleeper.Name} stood too close, so the sleep meant for {sleeper.Name} also hit {victim.Name}")
                {
                    Detail = $"{victim.Name} was confused and should have walked through the arrows, but slept instead and never moved.{detail}",
                    AtFault = atFault,
                    Victims = cost.Victims,
                    Confidence = Confidence.Certain,
                    Impact = cost.Impact,
                    Until = also.T + 30,
                    Evidence = [new(also.T, $"One Idyllic Will hit both players{(gap is { } g ? Invariant($", {g:F1}y apart; it reaches {SleepRadius:F0}y") : "")}.")],
                };
            }
        }
    }

    // One confused player should ride all four arrows of their corner, each landing them on the next.
    private static Finding? UnfinishedCorner(GravenImage3Facts facts, Vector2 corner)
    {
        var arrows = facts.Corner(corner);
        if (arrows.Count < 4 || arrows.Any(a => a.Cancelled)) return null;
        var confused = ConfusedIn(facts, corner);
        var killed = KilledByConfused(facts, confused);
        var left = arrows.Count(a => a.RiddenAt == null);
        if (left == 0 && killed.Count == 0) return null;
        var reached = facts.WillsAt is { } wills && confused != null;
        var from = reached ? facts.WillsAt!.Value + 1 : arrows.Max(a => a.T);
        if (Cost(facts, from, killed) is not { } cost) return null;

        // Before the confusion a bad arrow only matters if it made the party leave.
        if (!reached && !facts.LeavingByTrap) return null;
        if (Broken(arrows) is { Count: > 0 } misplaced)
        {
            var names = misplaced.Select(a => a.Who).Distinct().ToList();
            var walker = reached ? confused!.Name : "the confused player";
            return new(from, Mechanic, $"{Names(names)} dropped {(names.Count == 1 ? "an arrow" : "arrows")} in the wrong place, so {walker} could not ride all four arrows in the {Name(corner)}")
            {
                Detail = string.Join(" ", misplaced.Select(Misplaced)),
                AtFault = names,
                Victims = cost.Victims,
                Confidence = reached ? Confidence.Certain : Confidence.Likely,
                Impact = cost.Impact,
                Until = from + 30,
                Key = reached && killed.Count == 0 ? LeftoverKey : "",
                Evidence = [new(from, reached ? $"{left} of the 4 arrows there were never ridden." : "The party gave the pull up before the arrows were used.")],
            };
        }
        if (!reached || facts.WillsAt is not { } t) return null;

        if (Stolen(facts, corner, arrows, confused!, killed, cost) is { } stolen) return stolen;

        // Someone rode the corner before the confusion came, so its confused player had nothing to ride.
        if (arrows.Where(a => a.RiddenAt < t).OrderBy(a => a.RiddenAt).ToList() is { Count: > 0 } early)
        {
            if (early.Select(a => a.Rider).FirstOrDefault(r => r != null) is not { } rider || killed.Count == 0) return null;
            var at = early[0].RiddenAt!.Value;
            var knocked = facts.TrapAt is { } trap && at > trap && at < trap + 2.5 && facts.Pull.HitsOf(ActionId.DoubleTroubleTrapBurst, trap - 0.5, trap + 0.5).Any(h => h.Target == rider.Id);
            var also = GravenImage3Facts.Corners.Where(c => Partner(facts, c, ConfusedIn(facts, c)) == rider).SelectMany(c => KilledByConfused(facts, ConfusedIn(facts, c)));
            return new(at, Mechanic, $"{rider.Name} {(knocked ? "was knocked by the trap into" : "walked into")} the {Name(corner)} arrows, so {(confused == rider ? "they" : confused!.Name)} had none left to ride and killed {VictimNames(facts, killed)}")
            {
                Detail = knocked ? "The trap's knockback has to go straight along the middle, between the arrows." : "The arrows must stay untouched until the confusion.",
                AtFault = [rider],
                Victims = cost.Victims.Concat(also).Distinct().ToList(),
                Confidence = Confidence.Likely,
                Impact = cost.Impact,
                Until = t + 12,
                Evidence = [new(at, $"{rider.Name} was teleported by {early.Count} arrow{(early.Count == 1 ? "" : "s")} before the Wills.")],
            };
        }
        return facts.Pull.StatusesOf(confused!.Id, StatusId.Sleep).Any(s => s.Gained > t && s.Gained < t + 2) || arrows.Any(a => a.RiddenAt != null)
            ? null : WrongWay(facts, corner, confused, t, killed, cost);
    }

    // An arrow carries off anyone who stands close enough when it goes live, and each lands them on the next.
    private static Finding? Stolen(GravenImage3Facts facts, Vector2 corner, IReadOnlyList<ArrowDrop> arrows, Member confused, IReadOnlyList<uint> killed, (Impact Impact, IReadOnlyList<uint> Victims) cost)
    {
        if (arrows.Any(a => a.Rider == confused) || arrows.Where(a => a.RiddenAt >= facts.WillsAt && a.Rider != null).MinBy(a => a.RiddenAt) is not { } first) return null;
        var (at, rider) = (first.RiddenAt!.Value, first.Rider!);
        if (rider.Role is not { } role || facts.At(rider, at - 0.4) is not { } stood) return null;
        var spot = DmuGravenImage3Ai.SpreadSpot(role);
        var atFault = Blame.Culprits(Blame.Split([(rider, stood, spot), (first.Who, first.At, first.Spot)], p => -Vector2.Distance(p[0], p[1])));
        var end = killed.Count > 0 ? $"had none left to ride and killed {VictimNames(facts, killed)}" : "had none left to ride";
        return new(at, Mechanic, atFault.Count == 1 && atFault[0] == first.Who
            ? $"{first.Who.Name} dropped an arrow too close to {rider.Name}'s spot. It carried {rider.Name} off through the {Name(corner)} arrows, so {confused.Name} {end}"
            : $"{rider.Name} stood too close to {first.Who.Name}'s arrow and was carried off through the {Name(corner)} arrows, so {confused.Name} {end}")
        {
            Detail = string.Join(" ", atFault.Select(m => m == rider ? OffSpot(rider, stood, spot) : Invariant($"{first.Who.Name}'s {first.Direction.ToString().ToLowerInvariant()} arrow was {first.Off:F1}y off its spot, towards the middle.")))
                     + $" Those four arrows were for {confused.Name}, who was confused.",
            AtFault = atFault, Victims = cost.Victims, Confidence = atFault.Count == 0 ? Confidence.Possible : Confidence.Certain, Impact = cost.Impact, Until = at + 14,
            Evidence = [new(at, Invariant($"{rider.Name} stood {Vector2.Distance(stood, first.At):F1}y from the arrow when it went live and rode {arrows.Count(a => a.Rider == rider)} of the 4.")),
                new(at, $"{confused.Name} rode none of them.")],
        };
    }

    // A confused player runs to whoever is nearest. That has to be the sleeper across their corner's arrows.
    private static Finding? WrongWay(GravenImage3Facts facts, Vector2 corner, Member confused, double wills, IReadOnlyList<uint> killed, (Impact Impact, IReadOnlyList<uint> Victims) cost)
    {
        var pull = facts.Pull;
        var t = wills + 0.7;
        if (confused.Role is not { } role || facts.At(confused, t) is not { } at) return null;
        if (Partner(facts, corner, confused) is not { Role: { } partnerRole } partner) return null;
        // Carried away by another corner's arrows; that corner tells the story.
        if (facts.Arrows.Any(a => a.Rider == partner && a.RiddenAt < wills)) return null;
        if (!facts.Alive(partner, t) || facts.At(partner, t) is not { } partnerAt) return null;
        var others = pull.Party.Where(m => m != confused && m != partner && m.Role != null && facts.Alive(m, t) && facts.At(m, t) != null).ToList();
        if (others.Count == 0) return null;
        var other = others.MinBy(m => Vector2.Distance(at, facts.At(m, t)!.Value))!;
        var otherAt = facts.At(other, t)!.Value;
        var (toPartner, toOther) = (Vector2.Distance(at, partnerAt), Vector2.Distance(at, otherAt));
        // Positions are samples; a near tie can go either way.
        if (toPartner < toOther - 0.7f) return null;

        var (spot, partnerSpot, otherSpot) = (DmuGravenImage3Ai.SpreadSpot(role), DmuGravenImage3Ai.SpreadSpot(partnerRole), DmuGravenImage3Ai.SpreadSpot(other.Role!.Value));
        var atFault = Blame.Culprits(Blame.Split([(confused, at, spot), (partner, partnerAt, partnerSpot), (other, otherAt, otherSpot)],
            p => Vector2.Distance(p[0], p[1]) - Vector2.Distance(p[0], p[2])));
        var result = killed.Count > 0 ? $"walked off and killed {VictimNames(facts, killed)}" : "walked away from the arrows";
        return new(wills, Mechanic, atFault.Count == 0
            ? $"{confused.Name} was confused and {result} instead of walking to {partner.Name}"
            : $"{Names(atFault)} {(atFault.Count == 1 ? "was" : "were")} off position for the confusion, so {confused.Name} {result}")
        {
            Detail = Invariant($"Confused players run to the nearest player. {partner.Name} was {toPartner:F1}y away, across the arrows, but {other.Name} was {toOther:F1}y away. ")
                + string.Join(" ", atFault.Select(m => m == confused ? OffSpot(m, at, spot) : m == partner ? OffSpot(m, partnerAt, partnerSpot) : OffSpot(m, otherAt, otherSpot))),
            AtFault = atFault,
            Victims = cost.Victims,
            Confidence = atFault.Count == 0 ? Confidence.Possible : Confidence.Likely,
            Impact = cost.Impact,
            Until = wills + 14,
            Evidence = [new(wills + 1, $"{confused.Name} never touched the {Name(corner)} arrows.")],
        };
    }

    // The drops that keep a corner from working: putting that player's arrows right would have fixed it.
    private static IReadOnlyList<ArrowDrop> Broken(IReadOnlyList<ArrowDrop> arrows)
    {
        var entrance = arrows.Select(a => a.Spot).MinBy(s => s.Length());
        bool Works(Func<ArrowDrop, bool> corrected) => GravenImage3Facts.ChainLength(arrows.Select(a => (corrected(a) ? a.Spot : a.At, a.Direction)).ToList(), entrance) == arrows.Count;
        if (Works(_ => false)) return [];
        var people = arrows.Select(a => a.Who).Distinct().ToList();
        var fixers = people.Where(p => Works(a => a.Who == p)).ToList();
        var worst = (fixers.Count > 0 ? fixers : people).Select(p => arrows.Where(a => a.Who == p).MaxBy(a => a.Off)!).OrderByDescending(a => a.Off).ToList();
        return worst.Where(a => a.Off > 1.5f && a.Off >= worst[0].Off * 0.6f).ToList();
    }

    // What a failure cost: the wipe if the party gave up over it, else the players it killed, else nothing worth telling.
    private static (Impact Impact, IReadOnlyList<uint> Victims)? Cost(GravenImage3Facts facts, double t, IReadOnlyList<uint> killed)
        => facts.WipedHere && facts.GaveUpAfter(t) ? (Impact.Wipes, facts.Pull.Party.Select(m => m.Id).ToList()) : killed.Count > 0 ? (Impact.Kills, killed) : null;

    private static Member? Partner(GravenImage3Facts facts, Vector2 corner, Member? confused)
        => confused == null ? null : facts.Pull.Party.FirstOrDefault(m => m != confused && m.Role is { } r && GravenImage3Facts.SameCorner(DmuGravenImage3Ai.SpreadSpot(r), corner));

    private static Member? ConfusedIn(GravenImage3Facts facts, Vector2 corner)
        => facts.WillsAt is not { } t ? null : facts.Pull.Party.FirstOrDefault(m => facts.Confused(m) && facts.Alive(m, t) && facts.At(m, t) is { } at && GravenImage3Facts.SameCorner(at, corner) && at.Length() < 18f);

    private static IReadOnlyList<uint> KilledByConfused(GravenImage3Facts facts, Member? confused)
        => confused == null ? [] : facts.Pull.Deaths.Where(d => d.Killer == confused.Id && d.T > facts.WillsAt && d.T < facts.WillsAt + 12).Select(d => d.Victim).ToList();

    private static string Misplaced(ArrowDrop a)
    {
        var corner = GravenImage3Facts.SameCorner(a.At, a.Spot) ? $"in the {Name(a.Spot)}" : $"in the {Name(a.Spot)}, not the {Name(a.At)}";
        return Invariant($"{a.Who.Name}'s {a.Direction.ToString().ToLowerInvariant()} arrow landed {a.Off:F0}y from its spot {corner}.");
    }

    private static string OffSpot(Member who, Vector2 at, Vector2 spot, string how = "") => Invariant($"{who.Name} was {Vector2.Distance(at, spot):F1}y off their spot{(how == "" ? "" : ", " + how)}.");

    internal static string Name(Vector2 at) => (at.Y < 0 ? "north" : "south") + (at.X < 0 ? "west" : "east");
    internal static string Names(IEnumerable<Member> members) => members.Select(m => m.Name).ToList() switch
    {
        [] => "someone", [var one] => one, var many => string.Join(", ", many.SkipLast(1)) + " and " + many[^1],
    };
    private static string VictimNames(GravenImage3Facts facts, IReadOnlyList<uint> killed) => Names(killed.Select(facts.Pull.Get).OfType<Member>());
}
