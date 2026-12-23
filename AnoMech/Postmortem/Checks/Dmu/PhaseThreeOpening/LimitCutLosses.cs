using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Scenarios.DmuNative.LimitCut;
using AnoMech.Scenarios.Umad;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu.PhaseThreeOpening;

internal static class LimitCutLosses
{
    private const float OnSpot = 5f;
    private const float SafeRadius = 18.8f;
    private const float UmbraSafe = 24f;
    // The knockback direction is settled when the wave's effect lands, a moment after the client hears of it.
    private const double WaveLands = 0.9;

    public static Cause Umbra(Pull pull, List<Loss> group)
    {
        var hit = pull.HitsOf(UmadConstants.ActionId.UmbraSmash, group[0].T - 5, group[0].T + 0.5).First();
        var cast = pull.Casts.LastOrDefault(c => c.Action == UmadConstants.ActionId.UmbraSmash && c.T < hit.T);
        var bait = cast == null ? default : pull.Party.Where(m => !pull.IsDead(m.Id, cast.T) && cast.At != null)
            .Select(m => (Who: m, Gap: Facts.Where(pull, m, cast.T) is { } at ? Vector2.Distance(at, cast.At!.Value) : 0)).OrderByDescending(x => x.Gap).FirstOrDefault();
        var close = bait.Who != null && bait.Gap < UmbraSafe;
        return new(new(hit.T, "Umbra Smash", close ? $"{bait.Who!.Name} baited Umbra Smash too close to the party, and it killed {Facts.Names(group)}" : $"{Facts.Names(group)} died to Umbra Smash")
        {
            Detail = "Chaos jumps to whoever is farthest from him when the cast starts, and the damage falls off with distance.",
            AtFault = close ? [bait.Who!] : [],
            Evidence = close ? [new(cast!.T, FormattableString.Invariant($"{bait.Who!.Name} was the farthest player, but only {bait.Gap:F0}y from Chaos."))] : [],
        }, group, []);
    }

    private sealed record Facing(Member Who, bool Headwind, float Degrees)
    {
        public bool Wrong => Headwind ? Degrees < 135 : Degrees > 45;
        public string Text => Headwind ? $"{Who.Name} had Headwind and needed their back to Exdeath" : $"{Who.Name} had Tailwind and needed to face Exdeath";
    }

    private static Facing? FacingOf(Pull pull, Member who, Hit wave)
    {
        if (pull.Statuses.LastOrDefault(s => s.Target == who.Id && s.Status is StatusId.Headwind or StatusId.Tailwind && s.ActiveAt(wave.T)) is not { } wind) return null;
        if (pull.At(who.Id, wave.T + WaveLands) is not { Age: < 0.6 } pose || (wave.SourceAt ?? pull.At(wave.Source, wave.T)?.At) is not { } exdeath) return null;
        // Turning is what counts; by now the push may already have moved them.
        var from = pull.At(who.Id, wave.T)?.At ?? pose.At;
        var toward = exdeath - from;
        var turn = MathF.Abs(MathF.IEEERemainder(pose.Heading - MathF.Atan2(toward.X, toward.Y), MathF.Tau));
        return new(who, wind.Status == StatusId.Headwind, turn * 180 / MathF.PI);
    }

    private static Hit? WaveBefore(Pull pull, double t) => pull.HitsOf(UmadConstants.ActionId.VacuumWave, t - 6, t).FirstOrDefault();

    public static Cause? Gusts(Pull pull, List<Loss> group)
    {
        var blow = group[0].Blow!;
        var wrong = WaveBefore(pull, blow.T) is { } wave ? group.Select(l => FacingOf(pull, l.Who, wave)).OfType<Facing>().Where(f => f.Wrong).ToList() : [];
        return new(new(blow.T, "Vacuum Wave", $"{Facts.Names(group)} still had a wind after Vacuum Wave, and it killed them when it ran out")
        {
            Detail = wrong.Count > 0 ? Facts.Join(wrong.Select(f => f.Text)) + "." : "Vacuum Wave normally blows every wind away.",
            AtFault = wrong.Select(f => f.Who).ToList(),
            Evidence = wrong.Select(f => Turned(f, blow.T)).ToList(),
        }, group, []);
    }

    private static Evidence Turned(Facing f, double t) => new(t, FormattableString.Invariant($"{f.Who.Name} was turned {f.Degrees:F0}° away from Exdeath."));

    public static Cause? Fall(PullContext ctx, List<Loss> losses, List<Loss> group)
    {
        var pull = ctx.Pull;
        var t = group[0].T;
        if (WaveBefore(pull, t) is not { } wave) return Knocked(ctx, group);
        var facings = group.Select(l => FacingOf(pull, l.Who, wave)).OfType<Facing>().Where(f => f.Wrong).ToList();
        // Half the party can't all have turned the wrong way: Exdeath wasn't where they expected him.
        if (group.Count >= 4)
        {
            var tanks = losses.Where(l => l.Who.IsTank && l.T < wave.T && l.T > wave.T - 25).ToList();
            return new(new(wave.T, "Vacuum Wave", $"Exdeath was out of position{(tanks.Count > 0 ? $" after {Facts.Names(tanks)} died" : "")}, and Vacuum Wave threw {Facts.Names(group)} off the platform")
            {
                Detail = "Vacuum Wave pushes away from Exdeath, so he has to be held beside Chaos.",
            }, group, tanks);
        }
        var names = Facts.Names(group);
        if (facings.Count == 0)
            return new(new(wave.T, "Vacuum Wave", $"{names} got thrown off the platform by Vacuum Wave") { Detail = "They stood too close to the edge for the push." }, group, []);
        var all = facings.Count == group.Count;
        return new(new(wave.T, "Vacuum Wave", all ? $"{names} faced the wrong way for Vacuum Wave and got thrown off the platform"
            : $"{names} got thrown off the platform by Vacuum Wave, and {Facts.Names(facings.Select(f => f.Who))} faced the wrong way")
        {
            Detail = Facts.Join(facings.Select(f => f.Text)) + ".",
            AtFault = facings.Select(f => f.Who).ToList(),
            Confidence = Confidence.Certain,
            Evidence = facings.Select(f => Turned(f, wave.T)).ToList(),
        }, group, []);
    }

    private static Cause? Knocked(PullContext ctx, List<Loss> group)
    {
        var pull = ctx.Pull;
        var t = group[0].T;
        var ring = pull.Hits.LastOrDefault(h => h.Target == group[0].Who.Id && h.T < t && h.T > t - 3 && h.Action is ActionId.Inferno or ActionId.StraySpray);
        if (ring == null) return null;
        return new(new(ring.T, "Inferno", $"{group[0].Who.Name} was caught by a ring in the elements and fell off the platform")
        {
            Detail = !ctx.Mana ? "Stay right on a ring's target or well away from it." : "The two ring targets stay close together far out by the wind crystal, so neither ring reaches the other.",
            Evidence = [new(ring.T, $"{group[0].Who.Name} took {Facts.Thousands(ring.Damage)} from it.")],
        }, group, []);
    }

    private sealed record Runner(int Number, Member Who, double T, bool Dead, Vector2? At, int Spot, float Gap)
    {
        public bool Off => At != null && Gap > OnSpot;
    }

    public static Cause? Charge(Pull pull, List<Loss> losses, List<Loss> group)
    {
        var charges = pull.Resolves(UmadConstants.ActionId.UltimaBlasterCharge, group[0].T - 5, group[^1].T + 3).OrderBy(g => g.First().T).ToList();
        if (Runners(pull, charges, losses) is not { } runners) return null;
        var killers = group.SelectMany(l => charges.Select((c, i) => (i, Hit: c.FirstOrDefault(h => h.Target == l.Who.Id)))
            .Where(x => x.Hit != null && x.Hit.Damage > x.Hit.MaxHp * 0.5).Select(x => (Loss: l, Number: x.i + 1))).ToList();
        var absent = runners.Where(r => r.Dead && killers.Any(k => k.Number == r.Number)).ToList();
        var deaths = losses.Where(l => l.T < group[0].Blow!.T - 0.5).ToList();
        var because = deaths.Where(l => absent.Any(r => r.Who == l.Who)).ToList();

        var involved = runners.Where(r => killers.Any(k => k.Number == r.Number) || group.Any(l => l.Who == r.Who)).ToList();
        var raised = involved.Where(r => r.Off && Facts.JustRaised(deaths, r.Who, r.T)).ToList();
        because.AddRange(deaths.Where(l => raised.Any(r => r.Who == l.Who)));
        var thieves = runners.Where(r => r.Off && r.Spot > 0 && r.Spot != r.Number && involved.Any(i => i == r || i.Number == r.Spot)).ToList();
        // Someone whose own spot was taken had nowhere right to go.
        var lost = involved.Where(r => r.Off && !thieves.Contains(r) && runners.All(o => !thieves.Contains(o) || o.Spot != r.Number)).ToList();
        // A killing charge whose owner was dead explains its victims without anyone being misplaced.
        var fault = thieves.Concat(lost).Except(raised).Distinct().OrderBy(r => r.Number).ToList();
        var unexplained = killers.Where(k => !absent.Any(a => a.Number == k.Number)).Select(k => k.Loss).Distinct().Count() > 0;

        var names = Facts.Names(group);
        var gone = Facts.Names(absent.Select(r => r.Who));
        if (absent.Count > 0 && (fault.Count == 0 || !unexplained))
        {
            return new(new(group[0].Blow!.T, "Limit Cut", $"{names} died to a Limit Cut charge meant for {gone}, who had already died")
            {
                Detail = "A charge with no living target picks a random player.",
            }, group, because);
        }
        if (fault.Count == 0) return new(new(group[0].Blow!.T, "Limit Cut", $"{names} died to a Limit Cut charge"), group, because);

        return new(new(group[0].Blow!.T, "Limit Cut", $"{Facts.Names(fault.Select(r => r.Who))} stood on the wrong Limit Cut spot, and the charges killed {names}")
        {
            Detail = "Every number has its own spot across from its clone; anywhere else, a charge arrives too close or two charges cross.",
            AtFault = fault.Select(r => r.Who).ToList(),
            Evidence = [.. fault.Select(r => new Evidence(r.T, $"{r.Who.Name} had number {r.Number} but stood {(r.Spot > 0 && r.Spot != r.Number ? $"on number {r.Spot}'s spot" : FormattableString.Invariant($"{r.Gap:F0}y from their spot"))}.")),
                        .. absent.Select(r => r.Number).Distinct().Select(n => new Evidence(group[0].Blow!.T, $"Number {n}'s charge had no living target, so it picked someone else."))],
        }, group, because);
    }

    // Each clone's place in the arrival order gives the walk, and the walk gives every number's spot.
    private static List<Runner>? Runners(Pull pull, List<IGrouping<(uint Seq, uint Source), Hit>> charges, List<Loss> losses)
    {
        if (charges.Count != 8) return null;
        var placed = charges.Select(c => pull.TrackOf(c.Key.Source, c.First().T - 25, c.First().T - 5).Where(p => p.At.Length() > 15).Select(p => (int?)SpotOf(p.At)).FirstOrDefault()).ToList();
        var walk = (from start in Enumerable.Range(0, 8) from step in new[] { 1, -1 } select (start, step, Fits: placed.Where((s, k) => s == Mod8(start + k * step)).Count())).MaxBy(w => w.Fits);
        if (walk.Fits < 5) return null;
        var spots = Enumerable.Range(0, 8).Select(k => DmuLimitCutState.OnCircle(DmuLimitCutState.SafeHeading(Mod8(walk.start - k * walk.step), walk.step), SafeRadius)).Select(p => new Vector2(p.X, p.Z)).ToList();

        var first = charges[0].First().T;
        var numbered = pull.Markers.Where(m => UmadConstants.LockonId.LimitCutNumbers.Contains(m.Id) && m.T > first - 25 && m.T < first).Select(m => m.Target).ToHashSet();
        var unmarked = pull.Party.Where(m => !numbered.Contains(m.Id)).ToList();
        var runners = new List<Runner>();
        for (var k = 0; k < 8; k++)
        {
            var t = charges[k].First().T;
            var marker = pull.Markers.LastOrDefault(m => m.Id == UmadConstants.LockonId.LimitCutNumbers[k] && m.T < t && m.T > t - 25);
            // Whoever is dead when the numbers go out gets none, and their clone picks someone at random.
            if (marker == null)
            {
                runners.AddRange(unmarked.Select(m => new Runner(k + 1, m, t, true, null, 0, 0)));
                continue;
            }
            if (pull.Get(marker.Target) is not { } who) continue;
            var fell = losses.LastOrDefault(l => l.Who == who && l.T < t && Facts.Down(pull, l, t));
            // Killed by an earlier charge: where they stood for that one is where they meant to be.
            var at = fell == null ? Facts.Where(pull, who, t - 0.1) : fell.T > charges[0].First().T - 0.5 ? Facts.Where(pull, who, fell.T - 0.5) : null;
            var near = at is { } p ? spots.Select((s, i) => (i, Gap: Vector2.Distance(s, p))).MinBy(s => s.Gap) : default;
            runners.Add(new(k + 1, who, t, fell != null, at, at != null && near.Gap <= OnSpot ? near.i + 1 : 0, at is { } q ? Vector2.Distance(spots[k], q) : 0));
        }
        return runners;
    }

    private static int SpotOf(Vector2 at) => Mod8((int)MathF.Round(MathF.Atan2(at.X, at.Y) / (MathF.PI / 4)));
    private static int Mod8(int v) => ((v % 8) + 8) % 8;
}
