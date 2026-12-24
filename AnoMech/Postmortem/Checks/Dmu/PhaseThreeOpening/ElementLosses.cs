using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.DmuNative.Elements;
using AnoMech.Scenarios.Umad;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu.PhaseThreeOpening;

internal static class ElementLosses
{
    private const float OffSpot = 5f;

    public static Cause Explain(PullContext ctx, List<Loss> losses, List<Loss> group)
    {
        var pull = ctx.Pull;
        var worst = group.MaxBy(l => l.Blow!.Damage)!.Blow!;
        // Tsunami is aimed at one player and hurts enough to kill them alone; the other three only kill people they shouldn't have reached.
        var alone = group.Where(l => l.Blow!.Action == ActionId.Tsunami && Blows(pull, l) == 1 && Shared(pull, l.Blow!) == 1).ToList();
        return alone.Count == group.Count ? Unmitigated(pull, group) : Overlapped(ctx, losses, group, worst);
    }

    private static int Blows(Pull pull, Loss loss) => pull.HitsOf(loss.Blow!.Action, loss.Blow.T - 0.5, loss.Blow.T + 0.5).Count(h => h.Target == loss.Who.Id);
    private static int Shared(Pull pull, Hit blow) => pull.Hits.Count(h => h.Seq == blow.Seq && h.Source == blow.Source && h.Action == blow.Action);

    private static Cause Unmitigated(Pull pull, List<Loss> group)
    {
        var t = group[0].Blow!.T;
        var struck = group.Where(l => pull.HitsOf(ActionId.Shockwave, t - 7, t).Any(h => h.Target == l.Who.Id)).ToList();
        // At full health they would have lived, so the Implosion hit is what killed them.
        var weakened = struck.Where(l => l.Blow!.Damage < l.Blow.MaxHp).ToList();
        if (weakened.Count == group.Count)
            return new(new(t, "Tsunami", $"{Facts.Names(group)} got hit by Implosion just before and had too little HP left to survive Tsunami")
            {
                Detail = "Without that Implosion hit, Tsunami would not have killed them.",
                AtFault = weakened.Select(l => l.Who).ToList(),
                Evidence = group.Select(Damage).ToList(),
            }, group, []);
        return new(new(t, "Tsunami", $"{Facts.Names(group)} died to Tsunami because it wasn't mitigated enough")
        {
            Detail = "Each Tsunami hits its target for more than a non-tank's full HP, so both targets need party mitigation or shields.",
            Evidence = [.. group.Select(Damage), .. struck.Select(l => new Evidence(t, $"{l.Who.Name} had also been hit by Implosion just before."))],
        }, group, []);

        Evidence Damage(Loss l) => new(l.Blow!.T, $"{l.Who.Name} took {Facts.Thousands(l.Blow.Damage)} at {Facts.Thousands(l.Blow.HpBefore)} HP {Facts.MitigationText(pull, l.Who.Id, l.Blow.T)}.");
    }

    private static Cause Overlapped(PullContext ctx, List<Loss> losses, List<Loss> group, Hit blow)
    {
        var pull = ctx.Pull;
        var gaps = ctx.Mana ? Gaps(pull, blow.T) : [];
        var firstSet = pull.HitsOf(ActionId.BowelsOfAgony, blow.T - 30, blow.T).Any();
        // Crystal shots aren't aimed at the carriers.
        var carriers = pull.Statuses.Where(s => blow.Action is ActionId.StrayFlames or ActionId.StraySpray && s.Status is StatusId.Entropy or StatusId.DynamicFluid && s.Lost is { } lost && Math.Abs(lost - blow.T) < 1.5).Select(s => pull.Get(s.Target)).OfType<Member>();
        // The tanks are still bringing the bosses in during the first set.
        var off = group.Select(l => l.Who).Concat(carriers).Distinct().Where(m => !(firstSet && m.IsTank))
            .Select(m => (Who: m, Gap: gaps.GetValueOrDefault(m))).Where(x => x.Gap > OffSpot).OrderByDescending(x => x.Gap).ToList();
        // Once the party is falling apart, being out of place is no longer anyone's mistake.
        var fault = Facts.StillDead(pull, losses, blow.T, _ => true).Count >= 2 ? [] : off.Where(x => x.Gap > off[0].Gap - 3).Take(2).ToList();
        var name = blow.Action switch { ActionId.Inferno => "Inferno", ActionId.Tsunami => "Tsunami", ActionId.StraySpray => "Stray Spray", _ => "Stray Flames" };
        var who = Facts.Names(group);
        var summary = fault.Count == 0 ? $"{who} died to {name} meant for someone else"
            : fault.All(f => group.Any(l => l.Who == f.Who)) && fault.Count == group.Count ? $"{who} stood in the wrong place and died to {name}"
            : $"{Facts.Names(fault.Select(f => f.Who))} stood in the wrong place, and {who} died to {name}";
        return new(new(blow.T, name, summary)
        {
            Detail = blow.Action switch
            {
                ActionId.Inferno when !ctx.Mana => "Inferno is a ring around each of its two targets. Stay right on a target or well away from both.",
                ActionId.Inferno => "Inferno is a ring around each of its two targets. The melee stay close together far out by the wind crystal, so the rings miss the stack and each other.",
                ActionId.StraySpray => "Stray Spray is a ring around each water carrier. Stay right on a carrier or well away from both.",
                _ => "These circles must not overlap: two of them on one player kill.",
            },
            AtFault = fault.Select(f => f.Who).ToList(),
            Evidence = [.. fault.Select(f => new Evidence(blow.T, FormattableString.Invariant($"{f.Who.Name} was {f.Gap:F0}y from their TLB3 spot."))),
                        .. group.Select(l => new Evidence(l.Blow!.T, $"{l.Who.Name} was hit {(Blows(pull, l) is > 1 and var n ? $"by {n} of them" : "once")} for up to {Facts.Thousands(l.Blow.Damage)}."))],
        }, group, []);
    }

    public static Cause Shockwave(List<Loss> group) => new(new(group[0].Blow!.T, "Implosion", $"{Facts.Names(group)} stood in the half that Implosion hit")
    {
        Detail = "Chaos hits front and back, then both sides, or the other way round. Dodge the first pair, then move into it.",
        AtFault = group.Select(l => l.Who).ToList(),
        Confidence = Confidence.Certain,
        Evidence = group.Select(l => new Evidence(l.Blow!.T, $"{l.Who.Name} took {Facts.Thousands(l.Blow.Damage)} at {Facts.Thousands(l.Blow.HpBefore)} HP.")).ToList(),
    }, group, []);

    // Everyone carries a wind until Vacuum Wave. Losing one early, death included, sets off a Cyclone on the nearest players.
    public static Cause Cyclone(Pull pull, List<Loss> losses, List<Loss> group)
    {
        var t = group[0].Blow!.T;
        if (pull.HitsOf(UmadConstants.ActionId.VacuumWave, t - 8, t).Any()) return UndersharedCyclone(pull, losses, group);
        var released = losses.Where(l => l.T < t && l.T > t - 2.6 && pull.Statuses.Any(s => s.Target == l.Who.Id && s.Status is StatusId.Headwind or StatusId.Tailwind && s.Lost is { } lost && Math.Abs(lost - l.T) < 0.7)).ToList();
        return new(new(t, "Cyclone", released.Count > 0
            ? $"{Facts.Names(released)} died while still carrying a wind, and the Cyclones that set off killed {Facts.Names(group)}"
            : $"{Facts.Names(group)} died to a Cyclone with too few players in it")
        {
            Detail = "Any wind lost before Vacuum Wave sets off a Cyclone on the nearest players.",
            Evidence = group.Select(l => new Evidence(l.Blow!.T, $"{l.Who.Name} was hit by a Cyclone shared by {Shared(pull, l.Blow)} for {Facts.Thousands(l.Blow.Damage)}.")).ToList(),
        }, group, released);
    }

    private static Cause UndersharedCyclone(Pull pull, List<Loss> losses, List<Loss> group)
    {
        var blow = group.MaxBy(l => l.Blow!.Damage)!.Blow!;
        var inside = pull.Hits.Where(h => h.Seq == blow.Seq && h.Source == blow.Source && h.Action == blow.Action).OrderBy(h => h.TargetIndex).ToList();
        var dead = Facts.StillDead(pull, losses, blow.T, _ => true);
        var standing = pull.Party.Where(m => dead.All(l => l.Who != m)).Select(m => Facts.Where(pull, m, blow.T)).OfType<Vector2>().ToList();
        var stack = new Vector2(Median(standing.Select(p => p.X)), Median(standing.Select(p => p.Y)));
        // One Cyclone lands on each player, so a small one was brought by whoever it landed on.
        var astray = inside.Count < 6 && pull.Get(inside[0].Target) is { } aimed && !Facts.JustRaised(losses, aimed, blow.T)
                     && Facts.Where(pull, aimed, blow.T) is { } at && Vector2.Distance(at, stack) > 4 ? aimed : null;
        return new(new(blow.T, "Cyclone", astray != null
            ? $"{astray.Name} was away from the Cyclone stack after Vacuum Wave, and {(group.Any(l => l.Who != astray) ? $"{Facts.Names(group)} died to the Cyclone on them" : "died to their own Cyclone")}"
            : $"{Facts.Names(group)} died to the Cyclones after Vacuum Wave")
        {
            Detail = "Everyone stacks for all eight Cyclones right after the knockback.",
            AtFault = astray != null ? [astray] : [],
            Evidence = [new(blow.T, $"The Cyclone that killed was shared by {inside.Count}{(dead.Count > 0 ? $"; {Facts.Names(dead)} {(dead.Count > 1 ? "were" : "was")} dead" : "")}.")],
        }, group, dead);
    }

    private static float Median(IEnumerable<float> values) => values.Order().ToList() is { Count: > 0 } v ? v[v.Count / 2] : 0;

    // Which of a pair is which doesn't matter: tanks, healers and melee stand a step apart, and groups
    // differ on which ranged player takes which side.
    private static PartyRole[] Seats(Member m) => m.IsTank ? [PartyRole.MainTank] : m.IsHealer ? [PartyRole.RegenHealer] : m.IsMelee ? [PartyRole.MeleeDpsA] : [PartyRole.PhysRangedDps, PartyRole.CasterDps];

    private static float Gap(Member member, Vector2 at, (Vector2 Wind, Vector2 Water) layout)
        => Seats(member).Min(seat => Vector2.Distance(at, DmuElementsAi.Tlb3Spot(seat, layout.Wind, layout.Water)));

    // How far each player is from their spot. The log doesn't say where the crystals are, so take the
    // layout most of the party is standing for; empty when there isn't one.
    private static Dictionary<Member, float> Gaps(Pull pull, double t)
    {
        var standing = pull.Party.Select(m => (Who: m, At: Facts.Where(pull, m, t))).Where(x => x.At != null).ToList();
        var best = Enumerable.Range(0, DmuElementsCorners.Count)
            .SelectMany(wind => new[] { 1, 3 }.Select(side => (DmuElementsCorners.Direction(wind), DmuElementsCorners.Direction((wind + side) % DmuElementsCorners.Count))))
            .Select(layout => standing.ToDictionary(x => x.Who, x => Gap(x.Who, x.At!.Value, layout)))
            .OrderByDescending(gaps => gaps.Count(g => g.Value < OffSpot)).ThenBy(gaps => gaps.Values.Sum()).First();
        return best.Count(g => g.Value < OffSpot) >= 4 ? best : [];
    }
}
