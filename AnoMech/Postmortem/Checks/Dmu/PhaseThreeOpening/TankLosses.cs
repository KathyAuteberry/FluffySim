using System;
using System.Collections.Generic;
using System.Linq;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu.PhaseThreeOpening;

internal static class TankLosses
{
    public static Cause Buster(Pull pull, List<Loss> group)
    {
        var blow = group[0].Blow!;
        var hits = pull.HitsOf(ActionId.ThunderIIIBuster, blow.T - 0.3, blow.T + 0.3).ToList();
        var dead = DeadTanks(pull, blow.T);
        var others = group.Where(l => !l.Who.IsTank).ToList();
        if (others.Count > 0)
        {
            var tank = hits.Select(h => pull.Get(h.Target)).FirstOrDefault(m => m is { IsTank: true });
            var summary = dead.Count > 0 ? $"with {Facts.Names(dead)} dead, a Thunder III meant for a tank killed {Facts.Names(group)}"
                : tank != null && group.FirstOrDefault(l => l.Who == tank) is { } fallen ? $"the Thunder III buster killed {tank.Name} at {Facts.Thousands(fallen.Blow!.HpBefore)} HP, and {Facts.Names(others)} who stood too close"
                : tank != null ? $"{Facts.Names(others)} stood too close to {tank.Name} and died to the Thunder III buster"
                : $"no tank was closest to Exdeath, so Thunder III killed {Facts.Names(group)}";
            return new(new(blow.T, "Thunder III", char.ToUpperInvariant(summary[0]) + summary[1..])
            {
                Detail = "Thunder III goes to whoever is closest to Exdeath and hits everyone around them, twice; each tank takes one.",
                // The tank dying as well means the hit was lost either way.
                AtFault = dead.Count == 0 && tank != null && group.All(l => l.Who != tank) ? others.Select(l => l.Who).ToList() : [],
                Evidence = group.Select(l => Took(pull, l)).ToList(),
            }, group, dead);
        }

        var victim = group[0].Who;
        var again = pull.HitsOf(ActionId.ThunderIIIBuster, blow.T - 4.5, blow.T - 1).Any(h => h.Target == victim.Id);
        var beside = again && hits.Any(h => h.Target != victim.Id && pull.Get(h.Target) is { IsTank: true });
        var low = blow.HpBefore < blow.MaxHp * 0.7;
        var own = Facts.MitigationOn(pull, victim.Id, blow.T);
        var reason = again && dead.Count > 0 ? $"{Facts.Names(group)} had to take both Thunder III busters because {Facts.Names(dead)} was dead"
            : beside ? $"{Facts.Names(group)} stayed too close to the other tank and got hit by both Thunder III busters"
            : again ? $"{Facts.Names(group)} got hit by both Thunder III busters"
            : low ? $"{Facts.Names(group)} went into the Thunder III buster at only {Facts.Thousands(blow.HpBefore)} HP and died"
            : own.Count == 0 ? $"{Facts.Names(group)} took the Thunder III buster with no mitigation and died"
            : $"{Facts.Names(group)} died to the Thunder III buster despite using mitigation";
        return new(new(blow.T, "Thunder III", reason)
        {
            Detail = again ? "The first buster leaves Lightning Resistance Down, so the second must go to the other tank."
                : "This buster needs full HP and strong mitigation, or an invulnerability.",
            AtFault = (beside && group.Count == 1) || (own.Count == 0 && !low && !again) ? group.Select(l => l.Who).ToList() : [],
            Evidence = group.Select(l => Took(pull, l)).ToList(),
        }, group, again ? dead : []);
    }

    public static Cause Worn(Pull pull, List<Loss> group)
    {
        var blow = group[0].Blow!;
        var dead = DeadTanks(pull, blow.T);
        var bowels = blow.Action == ActionId.BowelsOfAgony;
        var auto = blow.Action == ActionId.ExdeathAutoAttack ? "Exdeath's auto-attacks" : "Chaos's auto-attacks";
        var alone = !bowels && !group[0].Who.IsTank && dead.Count > 0;
        var summary = bowels ? $"{Facts.Names(group)} had too little HP left for Bowels of Agony"
            : alone ? $"with {Facts.Names(dead)} dead, {auto} killed {Facts.Names(group)}"
            : $"{Facts.Names(group)} died to {auto} because they weren't healed up";
        return new(new(blow.T, bowels ? "Bowels of Agony" : "Auto-attacks", char.ToUpperInvariant(summary[0]) + summary[1..])
        {
            Evidence = group.Select(l => Took(pull, l)).ToList(),
        }, group, alone ? dead : []);
    }

    private static Evidence Took(Pull pull, Loss l) => new(l.Blow!.T, $"{l.Who.Name} took {Facts.Thousands(l.Blow.Damage)} at {Facts.Thousands(l.Blow.HpBefore)} HP {Facts.MitigationText(pull, l.Who.Id, l.Blow.T)}.");

    private static List<Loss> DeadTanks(Pull pull, double t)
        => Facts.StillDead(pull, pull.Deaths.Where(d => pull.Get(d.Victim) is { IsTank: true }).Select(d => Loss.Of(pull, d)), t, _ => true);
}
