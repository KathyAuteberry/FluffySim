using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

// Ultimate Embrace, Trine with its wing busters, and Kefka's enrage. As with Forsaken, only deaths
// are looked into; where people stood decides who among those involved was out of place.
public sealed class TrineCheck : IMechanicCheck
{
    private const string EmbraceKey = "embrace-after-trine", EnrageKey = "p2-enrage";
    private const double DeathLag = 4.5;


    public uint Territory => 1363;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        var enrage = Enrage(pull);
        var trine = TrineWaves.Read(pull) is { } waves ? TrineDeaths(ctx, waves).ToList() : [];
        foreach (var finding in Embraces(pull, trine).Concat(trine))
            yield return enrage != null && finding.T > enrage.T - 60 && !Decided(pull, finding, enrage.T) ? finding with { Impact = Impact.Hurts } : finding;
        if (enrage == null) yield break;
        if (pull.Casts.First(c => c.Action == ActionId.KefkaEnrage) is var cast && HpLeft(pull, cast) is { } left
            && MarkedDamage.Decisive(pull, PhaseStart(pull), cast.T, left.Hp, EnrageKey) is { } decisive) yield return decisive;
        yield return enrage;
    }

    // ---- Trine and the wing busters ----

    private static IEnumerable<Finding> TrineDeaths(PullContext ctx, TrineWaves trine)
    {
        var pull = ctx.Pull;
        List<Hit> Fatal(Death d) => pull.Hits.Where(h => h.Target == d.Victim && h.T > d.T - 3.6 && h.T < d.T && h.Damage > 0
            && h.Action is ActionId.TrineBurst or ActionId.WingsOfDestructionLeft or ActionId.WingsOfDestructionRight or ActionId.WingsOfDestructionBuster).ToList();
        foreach (var death in pull.Deaths.Where(d => d.T > trine.Start && d.T < trine.Start + 28 && pull.Get(d.Victim) != null))
        {
            // Too many gone to something else already: whatever kills the rest says nothing.
            if (pull.Party.Count(m => pull.IsDead(m.Id, death.T - 0.05) && Fatal(pull.Deaths.Last(d => d.Victim == m.Id && d.T < death.T)).Count == 0) >= 3) yield break;
            var fatal = Fatal(death);
            if (fatal.Count == 0 || fatal.Any(h => h.Action == ActionId.WingsOfDestructionBuster)) continue;
            var name = pull.NameOf(death.Victim);
            var hit = fatal[^1];
            if (Leaving(pull, death.Victim, hit.T)) continue;
            var burst = hit.Action == ActionId.TrineBurst;
            yield return new(hit.T, "Trine", burst ? $"{name} was standing in a Trine burst" : $"{name} was on the side Wings of Destruction cleaved")
            {
                Detail = burst ? "Every triangle bursts at its corners; the ones shown first are safe once they have gone off." : "The half Kefka's raised wing points at is hit; the other one is safe.",
                AtFault = [pull.Get(death.Victim)!], Victims = [death.Victim], Confidence = Confidence.Certain, Until = hit.T + 6, LeadsTo = [EmbraceKey],
                Evidence = [new(hit.T, $"It hit for {Thousands(hit.Damage)} with {Thousands(hit.HpBefore)} HP left.")],
            };
        }

        var busters = pull.Resolves(ActionId.WingsOfDestructionBuster, trine.Start, trine.Start + 26).ToList();
        if (busters.Count == 0) yield break;
        var t = busters.Min(g => g.Min(h => h.T));
        if (pull.Party.Count(m => pull.IsDead(m.Id, t)) >= 3) yield break;
        var died = busters.SelectMany(g => g).Where(h => pull.Deaths.Any(d => d.Victim == h.Target && d.T > h.T && d.T < h.T + DeathLag)).ToList();
        if (died.Count == 0) yield break;
        var victims = died.Select(h => h.Target).Distinct().ToList();

        var others = victims.Where(id => pull.Get(id) is { IsTank: false }).ToList();
        if (others.Count == 0)
        {
            foreach (var hit in died.DistinctBy(h => h.Target)) yield return TankDied(pull, hit, "Wings of Destruction");
            yield break;
        }

        var spots = TrineSpots.Of(ctx, trine, t);
        float Excess(uint id) => pull.Get(id) is { Role: { } role } && spots != null && pull.At(id, t) is { } at
            ? Vector2.Distance(at.At, spots(role)) - TrineSpots.Spread(role) : 0;
        var involved = new HashSet<uint>(others);
        foreach (var buster in busters.Where(g => g.Any(h => others.Contains(h.Target))))
        {
            var target = buster.MinBy(h => h.TargetIndex)!.Target;
            involved.Add(target);
            // One buster takes the nearest player and one the farthest; a tank was meant to be each.
            if (pull.Get(target) is { IsTank: false } && pull.At(target, t) is { } at)
            {
                var nearest = pull.Party.Where(m => !pull.IsDead(m.Id, t)).Average(m => pull.At(m.Id, t)?.At.Length() ?? 0) > at.At.Length();
                if (pull.Get(nearest ? PartyRole.MainTank : PartyRole.OffTank) is { } due) involved.Add(due.Id);
            }
        }
        var gone = involved.Where(id => pull.IsDead(id, t)).ToList();
        var off = involved.Except(gone).Where(id => Excess(id) > 0).OrderByDescending(Excess).ToList();
        off = off.Where(id => Excess(id) * 3 >= Excess(off[0])).ToList();
        var fault = gone.Count == 0 && off.Count is 1 or 2 ? off.Select(id => pull.Get(id)!).ToList() : [];
        // A tank only just off their spot whom no buster picked isn't why somebody else drew it.
        var passed = fault.Count > 0 && fault.All(m => m.IsTank && Excess(m.Id) < 1 && busters.All(g => g.MinBy(h => h.TargetIndex)!.Target != m.Id));
        if ((fault.Count == 0 || passed) && spots != null && busters.Select(g => Lured(pull, g.OrderBy(h => h.TargetIndex).ToList(), spots, t)).FirstOrDefault(f => f != null) is { } lured)
        {
            yield return lured with { Victims = victims, Until = t + 6, LeadsTo = [EmbraceKey] };
            yield break;
        }
        yield return new(t, "Wings of Destruction", fault.Count == 0 ? $"{Names(pull, others)} died to a wing buster meant for a tank"
            : fault.All(m => m.IsTank) ? $"{Names(pull, off)} took a wing buster in the wrong place, and {Names(pull, others)} died to it"
            : $"{Names(pull, off)} {(off.Count == 1 ? "was" : "were")} away from the party and {(off.Any(others.Contains) ? "died to" : "drew")} a wing buster{(others.Except(off).Any() ? $", as did {Names(pull, others.Except(off))}" : "")}")
        {
            Detail = fault.Count > 0 ? string.Join(" ", fault.Select(m => $"{m.Name} belonged {Place(m.Role!.Value, spots!(m.Role.Value))}."))
                : gone.Count > 0 ? $"{Names(pull, gone)} was dead, so the buster went to someone else." : "The nearest and the farthest player each take one; both should be tanks, clear of everyone.",
            AtFault = fault, Victims = victims, Confidence = fault.Count > 0 ? Confidence.Likely : Confidence.Possible, Until = t + 6, LeadsTo = [EmbraceKey],
            Evidence = [.. off.Select(id => new Evidence(t, FormattableString.Invariant($"{pull.NameOf(id)} was {Vector2.Distance(pull.At(id, t)!.Value.At, spots!(pull.Get(id)!.Role!.Value)):F0}y from there.")))],
        };
    }

    // A buster picks its player by distance alone. Someone out-ranging the tank meant to take it brings it to
    // whoever stands with them, even from a spot that is safe otherwise.
    private static Finding? Lured(Pull pull, List<Hit> buster, Func<PartyRole, Vector2> spots, double t)
    {
        if (pull.Get(buster[0].Target) is not { IsTank: false, Role: { } role } target || pull.At(target.Id, t) is not { Age: < 1 } stood) return null;
        var far = pull.Party.Where(m => !pull.IsDead(m.Id, t)).Average(m => pull.At(m.Id, t)?.At.Length() ?? 0) < stood.At.Length();
        if (pull.Get(far ? PartyRole.OffTank : PartyRole.MainTank) is not { Role: { } dueRole } due || pull.IsDead(due.Id, t) || pull.At(due.Id, t) is not { Age: < 1 } tank) return null;
        var sign = far ? 1f : -1f;
        var atFault = Blame.Culprits(Blame.Split([(target, stood.At, spots(role)), (due, tank.At, spots(dueRole))], at => sign * (at[0].Length() - at[1].Length())));
        if (atFault.Count == 0) return null;
        var into = buster.Count > 1 ? " and brought it into the party" : "";
        var (ahead, most) = far ? ("farther out", "farthest") : ("closer to Kefka", "closest");
        return new(t, "Wings of Destruction", $"{target.Name} was {ahead} than {due.Name}, so {target.Name} drew the {(far ? "far" : "near")} wing buster{into}")
        {
            Detail = FormattableString.Invariant($"This buster goes to whoever is {most} {(far ? "from" : "to")} Kefka, which has to be {due.Name}. {target.Name} was {stood.At.Length():F0}y out and {due.Name} {tank.At.Length():F0}y")
                     + (atFault.Contains(due) ? FormattableString.Invariant($" instead of about {spots(dueRole).Length():F0}y.") : "."),
            AtFault = atFault, Confidence = sign * (stood.At.Length() - tank.At.Length()) > 0 ? Confidence.Certain : Confidence.Likely,
        };
    }

    private static string Place(PartyRole role, Vector2 spot) => role switch
    {
        PartyRole.MainTank => $"{Compass(spot)} of Kefka, taking the near buster",
        PartyRole.OffTank => $"at the {Compass(spot)} edge, taking the far buster",
        _ => $"with the party in the {Compass(spot)} triangle",
    };

    // ---- Ultimate Embrace ----

    private static IEnumerable<Finding> Embraces(Pull pull, List<Finding> trine)
    {
        foreach (var resolve in pull.Resolves(ActionId.UltimateEmbrace))
        {
            var hits = resolve.OrderBy(h => h.TargetIndex).ToList();
            var died = hits.Where(h => pull.Deaths.Any(d => d.Victim == h.Target && d.T > h.T && d.T < h.T + DeathLag)).ToList();
            if (died.Count == 0 || pull.Get(hits[0].Target) is not { } target) continue;
            var t = hits[0].T;
            if (pull.Party.Count(m => pull.IsDead(m.Id, t)) >= 3) continue;
            var tanks = pull.Party.Where(m => m.IsTank).ToList();
            var dead = tanks.Where(m => pull.IsDead(m.Id, t)).ToList();
            var victims = died.Select(h => h.Target).ToList();
            var blank = new Finding(t, "Ultimate Embrace", "") { Victims = victims, Until = t + 6 };
            if (!target.IsTank)
                yield return blank with { Summary = $"Ultimate Embrace went to {target.Name}{(dead.Count > 0 ? $" while {Names(pull, dead.Select(m => m.Id))} was dead" : "")}", Key = EmbraceKey };
            else if (hits.Count == 1 && dead.Count > 0)
                yield return blank with { Summary = $"{target.Name} took Ultimate Embrace alone while {Names(pull, dead.Select(m => m.Id))} was dead", Key = EmbraceKey };
            else if (hits.Count == 1 && tanks.Where(m => m != target).ToList() is [var partner])
                yield return blank with
                {
                    Summary = $"{partner.Name} did not share Ultimate Embrace, and {target.Name} died to it", Detail = "Both tanks take it together.",
                    AtFault = [partner], Confidence = Confidence.Likely,
                    Evidence = pull.At(partner.Id, t) is { } far && pull.At(target.Id, t) is { } near
                        ? [new(t, FormattableString.Invariant($"{partner.Name} was {Vector2.Distance(far.At, near.At):F0}y away; it reaches 5y."))] : [],
                };
            else
                foreach (var hit in died) yield return TankDied(pull, hit, "a shared Ultimate Embrace");
        }
    }

    // Too little health, shields or mitigation. The log can't say whose job the missing part was.
    private static Finding TankDied(Pull pull, Hit hit, string attack)
    {
        var full = hit.HpBefore >= hit.MaxHp * 0.98;
        return new(hit.T, attack.Replace("a shared ", ""), $"{pull.NameOf(hit.Target)} died to {attack}: {Thousands(hit.Damage)} damage {(full ? "from full health" : $"with {Thousands(hit.HpBefore)} of {Thousands(hit.MaxHp)} HP")}")
        {
            Detail = Mitigation.Enough(pull, hit) ?? (hit.Damage < hit.MaxHp ? "At full health it would have been survived." : "It needed more mitigation or shields."),
            Victims = [hit.Target], Confidence = Confidence.Likely, Until = hit.T + 6, LeadsTo = [EmbraceKey],
            Evidence = [new(hit.T, Mitigation.DescribeForTank(pull, hit))],
        };
    }

    // ---- enrage ----

    private static Finding? Enrage(Pull pull)
    {
        if (pull.Casts.FirstOrDefault(c => c.Action == ActionId.KefkaEnrage) is not { } cast) return null;
        var victims = pull.Deaths.Where(d => d.T > cast.T && d.T < cast.T + 10 && pull.Get(d.Victim) != null).Select(d => d.Victim).Distinct().ToList();
        if (victims.Count == 0 || HpLeft(pull, cast) is not { } left) return null;
        var lost = pull.Party.Select(m => (m.Name, Seconds: DeadFor(pull, m.Id, PhaseStart(pull), cast.T), Damage: DamageLost(pull, m.Id, PhaseStart(pull), cast.T))).Where(l => l.Seconds >= 3).OrderByDescending(l => l.Damage).ToList();
        var share = lost.Sum(l => l.Damage) / left.Hp;
        return new(cast.T, "Enrage", FormattableString.Invariant($"Kefka reached his enrage with {100.0 * left.Hp / left.Max:F1}% HP left"))
        {
            Detail = lost.Count == 0 ? "Nobody was down for long during the phase, so it came down to damage."
                : FormattableString.Invariant($"Players being down this phase cost about {100 * lost.Sum(l => l.Damage) / left.Max:F1}%, not counting Weakness.") + (share >= 1.2 ? " That alone would have covered it." : ""),
            Victims = victims, Confidence = Confidence.Certain, Impact = Impact.Wipes, Until = cast.T + 10, Key = EnrageKey,
            Evidence = [.. lost.Select(l => new Evidence(cast.T, FormattableString.Invariant($"{l.Name} was down for {l.Seconds:F0} s, worth about {100 * l.Damage / left.Max:F1}%.")))],
        };
    }

    // Running for the edge while others go over it is a restart, whatever hits on the way.
    private static bool Leaving(Pull pull, uint member, double t)
        => P1Log.At(pull, member, t) is { } now && now.Length() > 13 && P1Log.At(pull, member, t - 2) is { } before && now.Length() > before.Length() + 3
           && pull.Deaths.Count(d => d.Victim != member && P1Log.Fell(d) && d.T > t - 3 && d.T < t + 4) >= 2;

    // Whether the damage lost to these deaths is what kept Kefka alive.
    private static bool Decided(Pull pull, Finding finding, double enrageAt)
    {
        if (finding.Victims.Count >= 3 || pull.Casts.First(c => c.Action == ActionId.KefkaEnrage) is var cast && HpLeft(pull, cast) is not { } left) return true;
        return finding.Victims.Sum(id => DamageLost(pull, id, finding.T, enrageAt)) >= left.Hp;
    }

    private static double PhaseStart(Pull pull) => pull.Casts.Where(c => c.Action == ActionId.UltimateEmbrace).Select(c => c.T).DefaultIfEmpty(0).Min();

    private static (int Hp, int Max)? HpLeft(Pull pull, Cast enrage)
        => pull.Hits.LastOrDefault(h => h.Target == enrage.Source && h.T < enrage.T + 5 && h.MaxHp > 0) is { } hit ? (hit.HpBefore, hit.MaxHp) : null;

    private static double DeadFor(Pull pull, uint id, double from, double to)
        => pull.Deaths.Any(d => d.Victim == id && d.T < to) ? Enumerable.Range(0, Math.Max(0, (int)(to - from))).Count(s => pull.IsDead(id, from + s)) : 0;

    // At the rate the player managed while alive.
    private static double DamageLost(Pull pull, uint id, double from, double to)
    {
        var start = PhaseStart(pull);
        var alive = to - start - DeadFor(pull, id, start, to);
        var dealt = pull.Hits.Where(h => h.Source == id && !Pull.IsPlayer(h.Target) && h.T > start && h.T < to).Sum(h => (double)h.Damage);
        return alive > 0 ? dealt / alive * DeadFor(pull, id, from, to) : 0;
    }

    private static string Thousands(int amount) => $"{Math.Round(amount / 1000.0)}k";

    private static string Names(Pull pull, IEnumerable<uint> ids)
    {
        var names = ids.Select(pull.NameOf).ToList();
        return names.Count < 2 ? string.Concat(names) : $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}";
    }

    private static string Compass(Vector2 at)
    {
        string[] names = ["north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west"];
        return names[(int)MathF.Round((MathF.Atan2(at.X, -at.Y) / MathF.Tau + 1) * 8) % 8];
    }
}
