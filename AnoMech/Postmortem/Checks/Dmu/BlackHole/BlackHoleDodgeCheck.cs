using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Postmortem.Checks.Dmu.BlackHole;

// Deaths to something avoidable without a Primordial Crust to absorb it, and Stomp-a-Mole towers left short.
public sealed class BlackHoleDodgeCheck : IMechanicCheck
{
    private const float TowerRadius = 5f;
    private const double Again = 6;

    public uint Territory => 1363;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (pull.Casts.FirstOrDefault(c => c.Action == ActionId.BlackHole)?.T is not { } start) return [];
        return Killed(pull, start).Concat(Towers(ctx, start));
    }

    private static IEnumerable<Finding> Killed(Pull pull, double start)
    {
        foreach (var death in pull.Deaths.Where(d => d.T > start && pull.Get(d.Victim) != null))
        {
            if (BlackHoleHits.Dead(pull, death.T - 0.1) >= 2) continue;
            var last = pull.Hits.LastOrDefault(h => h.Target == death.Victim && h.T > death.T - 4 && h.T <= death.T && BlackHoleHits.FromEnemy(h) && h.Damage >= h.HpBefore);
            if (last == null || BlackHoleTetherCheck.HadCrust(pull, last) || BlackHoleHits.Dodgeable(pull, last) is not { } mechanic) continue;
            var who = pull.Get(death.Victim)!;
            // The crust can hide a first mistake for a moment.
            var saved = pull.Hits.FirstOrDefault(h => h.Target == who.Id && h.T > last.T - Again && h.T < last.T - 0.5 && h.Damage >= h.HpBefore && BlackHoleHits.FromEnemy(h)
                                                      && BlackHoleTetherCheck.HadCrust(pull, h) && BlackHoleHits.Dodgeable(pull, h) == mechanic);
            yield return new(saved?.T ?? last.T, mechanic, BlackHoleHits.What(mechanic, who.Name) + (saved == null ? "" : ", twice"))
            {
                Detail = (saved == null ? "" : "The first hit used up the Primordial Crust, which is there for the Black Hole beams, and the second one killed them. ") + BlackHoleHits.Should(mechanic),
                AtFault = [who],
                Victims = [who.Id],
                Confidence = Confidence.Certain,
                Until = death.T,
                Evidence = [new(last.T, FormattableString.Invariant($"It hit {who.Name} for {last.Damage:N0} of {last.HpBefore:N0} HP."))],
            };
        }
    }

    // Each of the four towers takes two; one that gets fewer kills its soaker, one that gets nobody kills everyone.
    private static IEnumerable<Finding> Towers(PullContext ctx, double start)
    {
        var pull = ctx.Pull;
        var order = 0;
        foreach (var stomp in pull.Casts.Where(c => c.Action == ActionId.StompAMole && c.T > start).OrderBy(c => c.T).ToList())
        {
            var wave = order++;
            var t = stomp.T + 1.45;
            var soak = pull.Resolves(ActionId.StompAMole, stomp.T, stomp.T + 2.2).FirstOrDefault(g => g.Key.Source == stomp.Source);
            var soakers = soak?.Select(h => h.Target).Where(id => pull.Get(id) != null).ToList() ?? [];
            if (soakers.Count >= 2 || BlackHoleHits.Dead(pull, t) > 0) continue;
            var missed = pull.HitsOf(ActionId.UnmitigatedImpact, stomp.T, stomp.T + 3).Where(h => h.Source == stomp.Source).ToList();
            var victims = pull.Deaths.Where(d => d.T >= t - 0.3 && d.T < t + 5 && (missed.Any(h => h.Target == d.Victim) || soakers.Contains(d.Victim))).Select(d => d.Victim).ToList();
            if (victims.Count == 0) continue;
            var absent = (ctx.Mana ? Due(pull, wave) : []).Where(m => !soakers.Contains(m.Id) && (pull.At(m.Id, t) is not { } at || stomp.At is not { } tower || Vector2.Distance(at.At, tower) > TowerRadius)).ToList();
            yield return new(t, "Stomp-a-Mole", absent.Count > 0 ? $"{string.Join(" and ", absent.Select(m => m.Name))} missed the {BlackHoleTethers.Side(stomp.At)}tower" : $"The {BlackHoleTethers.Side(stomp.At)}tower had {soakers.Count} of 2 players")
            {
                Detail = "Every Stomp-a-Mole tower needs two players.",
                AtFault = absent,
                Victims = victims,
                Impact = missed.Count > 0 ? Impact.Wipes : Impact.Kills,
                Evidence = [new(t, $"{soakers.Count} of 2 players stood in it.")],
            };
        }
    }

    // The group whose marker comes second takes the first two towers, then the groups trade. West falls before
    // east, and which of a group goes where follows the roles.
    private static IEnumerable<Member> Due(Pull pull, int wave)
    {
        if (pull.HitsOf(ActionId.KnockDown).FirstOrDefault() is not { } stack || pull.Get(stack.Target) is not { } first) return [];
        var supports = first.IsSupport ? wave >= 2 : wave < 2;
        PartyRole[] pair = (supports, wave % 2) switch
        {
            (true, 0) => [PartyRole.MainTank, PartyRole.RegenHealer],
            (true, _) => [PartyRole.OffTank, PartyRole.ShieldHealer],
            (false, 0) => [PartyRole.MeleeDpsA, PartyRole.PhysRangedDps],
            _ => [PartyRole.MeleeDpsB, PartyRole.CasterDps],
        };
        return pair.Select(pull.Get).OfType<Member>();
    }
}
