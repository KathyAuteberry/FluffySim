using System;
using System.Collections.Generic;
using System.Linq;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Postmortem.Checks.Dmu.BlackHole;

// Primordial Crust survives one lethal hit, meant for the third Nothingness. Losing it (or Accretion) sets off
// an Earthquake about a second later, which is survivable once but lethal to everyone still vulnerable from
// another Earthquake or from Slap Happy's finish.
public sealed class PrimordialCrustCheck : IMechanicCheck
{
    private const string Mechanic = "Primordial Crust";
    private const double VulnerableFor = 2.2, QuakeDelay = 1.4;
    private const int LethalQuake = 400_000;

    public uint Territory => 1363;

    private sealed record Loss(double T, Member Who, bool Accretion, Hit? By)
    {
        public bool OnTurn { get; set; }
    }

    // Why a loss happened. No names when nobody in particular could have prevented it.
    private sealed record Reason(double T, string Mechanic, string Summary, string Detail, IReadOnlyList<Member> AtFault, Confidence Confidence, IReadOnlyList<Evidence> Evidence)
    {
        // Set when the reason is standing in something, so two people in the same thing read as one mistake.
        public bool Stood { get; init; }
    }

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        var tethers = new BlackHoleTethers(pull);
        var losses = Losses(pull, tethers);
        if (losses.Count == 0) yield break;
        var quakes = pull.Resolves(ActionId.Earthquake_Cleanse).Select(g => (g.First().T, Hits: g.ToList())).OrderBy(q => q.T).ToList();
        var lethal = quakes.FirstOrDefault(q => q.Hits.Count(h => h.Damage >= LethalQuake) >= 2);
        if (lethal.Hits != null)
            foreach (var finding in LethalEarthquake(pull, tethers, losses, quakes, lethal.T)) yield return finding;
        foreach (var finding in MissedLater(pull, tethers, losses.Where(l => lethal.Hits == null || l.T < lethal.T - VulnerableFor - QuakeDelay || l.T > lethal.T))) yield return finding;
    }

    private static List<Loss> Losses(Pull pull, BlackHoleTethers tethers)
    {
        var losses = new List<Loss>();
        foreach (var span in pull.Statuses.Where(s => s.Status is StatusId.PrimordialCrust or StatusId.Accretion && s.Lost != null).OrderBy(s => s.Lost))
        {
            if (pull.Get(span.Target) is not { } who || pull.WipeAt < span.Lost) continue;
            var lost = span.Lost!.Value;
            if (span.Status == StatusId.Accretion)
            {
                losses.Add(new(lost, who, true, pull.HitsOf(ActionId.StrayEarth, lost - 0.5, lost + 0.8).FirstOrDefault(h => h.Target == who.Id)));
                continue;
            }
            var recent = pull.Hits.Where(h => h.Target == who.Id && h.T > lost - 1.7 && h.T < lost + 0.1 && BlackHoleHits.FromEnemy(h)).ToList();
            if ((recent.LastOrDefault(h => h.Damage >= h.HpBefore) ?? recent.MaxBy(h => h.Damage)) is not { } by) continue;
            var loss = new Loss(lost, who, false, by);
            if (by.Action == ActionId.Nothingness)
                loss.OnTurn = tethers.Shots.Where(s => s.T <= by.T + 0.2 && s.Beams.Any(b => b.Hits.Any(h => h.Target == who.Id))).All(s => tethers.SlotOf(who.Id) == null || tethers.Planned(s.Index, who.Id));
            losses.Add(loss);
        }
        return losses;
    }

    private static IEnumerable<Finding> LethalEarthquake(Pull pull, BlackHoleTethers tethers, List<Loss> losses, List<(double T, List<Hit> Hits)> quakes, double lethal)
    {
        // With two down already the pull was lost to something earlier.
        if (BlackHoleHits.Dead(pull, lethal) >= 2) yield break;
        var from = lethal - QuakeDelay;
        foreach (var q in quakes.Where(q => q.T < lethal - 0.05 && q.T > lethal - VulnerableFor)) from = Math.Min(from, q.T - QuakeDelay);
        var spent = losses.Where(l => l.T >= from && l.T <= lethal - 0.3).ToList();
        if (spent.Count == 0) yield break;

        Finding Build(IReadOnlyList<Reason> reasons, Confidence confidence, IEnumerable<Evidence> extra) => new(reasons.Min(r => r.T), reasons[0].Mechanic, Join(Summaries(reasons)))
        {
            Detail = Join(reasons.Select(r => r.Detail).Distinct()),
            AtFault = reasons.SelectMany(r => r.AtFault).Distinct().ToList(),
            Victims = pull.Party.Select(m => m.Id).ToList(),
            Confidence = confidence,
            Impact = Impact.Wipes,
            Until = lethal + 10,
            Evidence = reasons.SelectMany(r => r.Evidence).Concat(extra).Append(new(lethal, "The Earthquake it set off hit a party that was still vulnerable, and spent or killed everyone.")).OrderBy(e => e.T).ToList(),
            Key = "lethal-earthquake",
        };

        var off = spent.Where(l => !l.OnTurn && !(l.Accretion && l.By == null)).ToList();
        if (off.Count == 0)
        {
            var healed = spent.Where(l => l.Accretion).ToList();
            if (healed.Count < 2) yield break;
            yield return Build([new(healed[0].T, "Accretion", $"{healed[0].Who.Name} and {healed[1].Who.Name} were healed off Accretion {healed[1].T - healed[0].T:F1}s apart",
                "The second Accretion has to be healed to full only once the first Earthquake's vulnerability is gone, two seconds later.", [], Confidence.Certain, [])], Confidence.Certain, []);
            yield break;
        }

        // Stray Earth takes the same player's crust along with the Accretion.
        var expired = off.FirstOrDefault(l => l.By?.Action == ActionId.StrayEarth);
        if (expired != null)
        {
            var by = expired.By!;
            yield return Build([new(expired.T, "Accretion", $"{pull.NameOf(by.Target)}'s Accretion ran out before they were healed to full",
                "Accretion only goes away at full HP. When it runs out it hits for a lethal amount, spends the crust and sets off a second Earthquake on top of its own.", [], Confidence.Certain,
                [new(by.T, FormattableString.Invariant($"{pull.NameOf(by.Target)} was at {by.HpBefore:N0} of {by.MaxHp:N0} HP when it ran out."))])], Confidence.Certain, []);
            yield break;
        }

        var reasons = off.Select(l => (Loss: l, Own: OwnMistake(pull, tethers, l))).ToList();
        var known = reasons.Where(r => r.Own != null).Select(r => r.Own!).ToList();
        if (known.Count == reasons.Count)
        {
            yield return Build(known, known.Min(r => r.Confidence), []);
            yield break;
        }

        // One crust spent by a mistake is enough for this Earthquake, whoever else ran out of HP.
        var low = reasons.Where(r => r.Own == null).Select(r => r.Loss).ToList();
        var hit = low[0].By!;
        if (known.Count > 0)
        {
            yield return Build(known, known.Max(r => r.Confidence), low.Select(l => new Evidence(l.By!.T, FormattableString.Invariant($"{l.Who.Name} took {l.By.Damage:N0} at {l.By.HpBefore:N0} HP and lost the crust as well."))));
            yield break;
        }
        yield return Build(known.Append(new(hit.T, hit.Action is ActionId.ShockingImpact or ActionId.ShockwaveCone ? BlackHoleHits.Slap : Mechanic, low.Count == 1
                    ? FormattableString.Invariant($"{low[0].Who.Name} had only {hit.HpBefore:N0} HP when {NameOf(hit)} hit for {hit.Damage:N0}")
                    : $"{Capital(NameOf(hit))} hit harder than {BlackHoleHits.Names(low.Select(l => l.Who.Name))} could take",
                "Primordial Crust saved them, but losing it sets off an Earthquake.", [], Confidence.Likely,
                low.Count == 1 ? [] : low.Where(l => l.By!.Damage >= l.By.HpBefore).Select(l => new Evidence(l.By!.T, FormattableString.Invariant($"{l.Who.Name} took {l.By.Damage:N0} at {l.By.HpBefore:N0} HP."))).ToList())).ToList(),
            Confidence.Likely, []);

        // An Earthquake a moment earlier, set off by someone's mistake, may be what left them short.
        foreach (var quake in quakes.Where(q => q.T < hit.T && q.T > hit.T - 3))
        {
            if (!low.Any(l => quake.Hits.Any(h => h.Target == l.Who.Id && l.By!.HpBefore + h.Damage > l.By.Damage))) continue;
            foreach (var trigger in losses.Where(l => l is { OnTurn: false, Accretion: false } && l.T < quake.T && l.T > quake.T - QuakeDelay))
                if (OwnMistake(pull, tethers, trigger) is { } own) yield return Build([own], Confidence.Possible, []);
        }
    }

    // A crust spent early costs its owner nothing until the third Nothingness they were meant to survive.
    private static IEnumerable<Finding> MissedLater(Pull pull, BlackHoleTethers tethers, IEnumerable<Loss> losses)
    {
        foreach (var loss in losses.Where(l => l is { OnTurn: false, Accretion: false }))
        {
            var fatal = pull.HitsOf(ActionId.Nothingness, loss.T).FirstOrDefault(h => h.Target == loss.Who.Id && h.Damage >= h.HpBefore);
            if (fatal == null || tethers.Shots.FirstOrDefault(s => Math.Abs(s.T - fatal.T) < 0.3) is not { } shot || !tethers.Planned(shot.Index, loss.Who.Id)) continue;
            if (pull.Deaths.FirstOrDefault(d => d.Victim == loss.Who.Id && d.T >= fatal.T && d.T < fatal.T + 5) is not { } death) continue;
            if (OwnMistake(pull, tethers, loss) is not { } why) continue;
            // Someone already down by then means the pull was going wrong for another reason.
            var first = BlackHoleHits.Dead(pull, death.T - 0.1) == 0;
            yield return new(why.T, why.Mechanic, $"{why.Summary}, which cost the Primordial Crust and later killed them")
            {
                Detail = why.Detail,
                AtFault = why.AtFault,
                Victims = [loss.Who.Id],
                Confidence = why.Confidence,
                Impact = first ? Impact.Kills : Impact.Hurts,
                Until = death.T,
                Evidence = [.. why.Evidence, new(fatal.T, $"{loss.Who.Name} had no crust left for the third Nothingness.")],
            };
        }
    }

    private static Reason? OwnMistake(Pull pull, BlackHoleTethers tethers, Loss loss)
    {
        if (loss.By is not { } by) return null;
        if (by.Action == ActionId.Nothingness)
        {
            var extra = tethers.Shots.Where(s => s.T <= by.T + 0.2).Select(s => tethers.WhyHit(s, loss.Who.Id)).FirstOrDefault(b => b != null);
            return extra == null ? null : new(extra.T, "Black Hole tethers", extra.Summary, extra.Detail, extra.AtFault, extra.Confidence, extra.Evidence);
        }
        if (BlackHoleHits.Dodgeable(pull, by) is { } direct) return Dodge(pull, by, direct, Confidence.Certain, null);
        var earlier = pull.Hits.Where(h => h.Target == loss.Who.Id && h.T < by.T && h.T > by.T - 10 && by.HpBefore + h.Damage > by.Damage && BlackHoleHits.FromEnemy(h)
                                           && BlackHoleHits.Dodgeable(pull, h) != null).MaxBy(h => h.Damage);
        // Slap Happy's own finish follows at once, so nothing else comes into it.
        return earlier == null ? null : Dodge(pull, earlier, BlackHoleHits.Dodgeable(pull, earlier)!, by.Action is ActionId.ShockingImpact && BlackHoleHits.Dodgeable(pull, earlier) == BlackHoleHits.Slap ? Confidence.Certain : Confidence.Likely, by);
    }

    private static Reason Dodge(Pull pull, Hit hit, string mechanic, Confidence confidence, Hit? finisher)
    {
        var who = pull.Get(hit.Target)!;
        var evidence = new List<Evidence> { new(hit.T, FormattableString.Invariant($"It hit {who.Name} for {hit.Damage:N0} of {hit.HpBefore:N0} HP.")) };
        if (finisher != null) evidence.Add(new(finisher.T, FormattableString.Invariant($"{Capital(NameOf(finisher))} then took more than the {finisher.HpBefore:N0} HP {who.Name} had left and spent the crust.")));
        return new(hit.T, mechanic, BlackHoleHits.What(mechanic, who.Name), BlackHoleHits.Should(mechanic), [who], confidence, evidence) { Stood = true };
    }

    private static string NameOf(Hit hit) => hit.Action switch
    {
        ActionId.ShockingImpact or ActionId.ShockwaveCone => "Slap Happy's finish",
        ActionId.Earthquake_Cleanse => "the Earthquake",
        ActionId.AutoAttack1 or ActionId.AutoAttack2 => "an auto-attack",
        _ => hit.Name,
    };

    private static string Capital(string s) => char.ToUpperInvariant(s[0]) + s[1..];

    private static string Join(IEnumerable<string> parts) => string.Join("; ", parts);

    private static IEnumerable<string> Summaries(IEnumerable<Reason> reasons)
        => reasons.GroupBy(r => r.Stood ? r.Mechanic : r.Summary)
            .Select(g => g.First().Stood ? BlackHoleHits.What(g.Key, BlackHoleHits.Names(g.SelectMany(r => r.AtFault).Select(m => m.Name))) : g.Key);
}
