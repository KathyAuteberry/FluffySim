using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Somebody dying to a hit that was taken exactly as intended, or to the bleed after it: a healing or
// mitigation gap, and the log can't say whose. When a hit they should have avoided left them that
// low, that one is what killed them.
public sealed class FruRaidDamageCheck : IMechanicCheck
{
    private const double Weakened = 10;
    private const uint BoundOfFaith = 40167, BurnMark = 4165, FailedTower = 40132, FailedTowerToo = 40136, Quietus = 40281;

    // How many players each one hits when it is done right; 0 when that differs.
    internal static readonly Dictionary<uint, (string Name, int Targets)> Expected = new()
    {
        [40145] = ("the Cyclonic Break cones", 1), [40147] = ("the Cyclonic Break pairs", 2), [40149] = ("the Cyclonic Break circles", 1),
        [40159] = ("the Utopian Sky stack", 4), [40160] = ("the Utopian Sky circles", 1),
        [40167] = ("the Bound of Faith stack", 4), [40170] = ("Burnished Glory", 8),
        [40142] = ("Fall of Faith", 1), [40143] = ("Fall of Faith", 1), [40156] = ("Fall of Faith", 4),
        [40131] = ("the towers", 1), [40135] = ("the towers", 1), [40122] = ("the towers", 2), [40125] = ("the towers", 2),
        [40123] = ("the towers", 3), [40126] = ("the towers", 3), [40124] = ("the towers", 4), [40127] = ("the towers", 4),
        [40197] = ("Diamond Dust", 8), [40206] = ("the House of Light cones", 1), [40199] = ("the Frigid Stone circles", 1), [40209] = ("the Sinbound Holy stack", 4),
        [40211] = ("Hallowed Ray", 8), [40222] = ("the Banish pairs", 2), [40223] = ("the Banish circles", 1),
        [40212] = ("Light Rampant", 8), [40218] = ("the Luminous Hammer puddles", 1), [40213] = ("the towers", 0), [40217] = ("the Powerful Light stack", 4),
        [40188] = ("the House of Light cones", 1), [40333] = ("Absolute Zero", 8), [40257] = ("Hiemal Ray", 1), [40226] = ("Junction", 8),
        [40266] = ("Ultimate Relativity", 8), [40276] = ("Dark Fire III", 1), [40277] = ("the Unholy Darkness stack", 0), [40235] = ("the hourglass lasers", 1),
        [40274] = ("Dark Eruption", 1), [40271] = ("the Dark Water III stack", 4), [40287] = ("the Shell Crusher stack", 8), [40282] = ("Shockwave Pulsar", 8),
        [40290] = ("the Black Halo tank buster", 2), [40289] = ("Spirit Taker", 1), [40335] = ("Memory's End", 8),
        [40174] = ("Edge of Oblivion", 8), [40239] = ("Darklit Dragonsong", 8), [40190] = ("the Path of Light cones", 1), [40284] = ("the Somber Dance tank buster", 1), [40285] = ("the Somber Dance tank buster", 1),
        [40298] = ("Crystallize Time", 8), [40241] = ("a dragon head", 1), [40280] = ("Dark Aero III", 0), [Quietus] = ("Quietus", 8), [40332] = ("Hallowed Wings", 8),
        [40303] = ("Akh Morn", 0), [40248] = ("Akh Morn", 0), [40250] = ("Morn Afah", 8),
        [40306] = ("Fulgent Blade", 8), [40311] = ("the Akh Morn stacks", 4), [40312] = ("the Akh Morn stacks", 4), [40320] = ("the towers", 2), [40317] = ("the Polarizing Strikes lines", 4), [40318] = ("the Polarizing Strikes lines", 4),
        [40314] = ("Pandora's cleave", 1), [40315] = ("Pandora's cleave", 1), [39879] = ("the light tank buster", 1), [39880] = ("the dark tank buster", 1), [40326] = ("Pandora's Box", 8),
    };

    // Hits nobody is supposed to take.
    internal static readonly Dictionary<uint, (string Name, string Mechanic)> Avoidable = new()
    {
        [40146] = ("a turning cone", "Cyclonic Break"), [40157] = ("Blasting Zone", "Utopian Sky"),
        [40161] = ("Burnt Strike", "Turn of the Heavens"), [40163] = ("Burnt Strike", "Turn of the Heavens"), [40164] = ("Burnout", "Turn of the Heavens"),
        [40152] = ("an exploding ring", "Turn of the Heavens"), [40153] = ("an exploding ring", "Turn of the Heavens"),
        [40129] = ("Burnt Strike", "P1 towers"), [40133] = ("Burnt Strike", "P1 towers"), [40134] = ("Burnout", "P1 towers"),
        [40202] = ("Axe Kick", "Diamond Dust"), [40203] = ("Scythe Kick", "Scythe Kick"), [40198] = ("Icicle Impact", "Diamond Dust"),
        [40200] = ("a Frigid Needle", "Diamond Dust"), [40201] = ("a Frigid Needle", "Diamond Dust"),
        [40204] = ("the blue mirror's kick", "Mirror, Mirror"), [40205] = ("a red mirror's kick", "Mirror, Mirror"), [40219] = ("a bursting orb", "Light Rampant"),
        [40256] = ("Hiemal Storm", "Ice crystals"), [40262] = ("Sinbound Blizzard", "Ice crystals"),
        [40297] = ("one of the lights", "Apocalypse"),
        [40227] = ("Hallowed Wings", "Darklit Dragonsong"), [40228] = ("Hallowed Wings", "Darklit Dragonsong"),
        [40299] = ("an hourglass", "Crystallize Time"), [40252] = ("Tidal Light", "Crystallize Time"), [40253] = ("Tidal Light", "Crystallize Time"),
        [40307] = ("one of the lines", "Fulgent Blade"), [40308] = ("one of the lines", "Fulgent Blade"), [40118] = ("one of the lines", "Fulgent Blade"), [40309] = ("one of the lines", "Fulgent Blade"),
    };

    // Hits that leave a bleed on everyone.
    private static readonly Dictionary<uint, string> Bleeds = new() { [40170] = "Burnished Glory" };

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (Judge.Collapse(pull) is not { } collapse) yield break;
        var died = pull.Deaths.Where(d => d.T >= collapse.T - 0.05 && pull.Get(d.Victim) != null).Select(d => (Death: d, Cause: DeathCause.Fatal(pull, d)))
            .Where(x => x.Cause.Hit is { } hit ? !Pull.IsPlayer(hit.Source) && P1Log.StillOpen(pull, hit.T) : x.Cause.Tick is { } tick && P1Log.StillOpen(pull, tick.T)).ToList();

        var explained = new HashSet<Death>();
        foreach (var (death, cause) in died)
        {
            var (t, hp, damage, max) = cause.Hit is { } h ? (h.T, h.HpBefore, P1Log.AtOnce(pull, h), h.MaxHp) : (cause.Tick!.T, cause.Tick.HpBefore, cause.Tick.Damage, cause.Tick.MaxHp);
            if (cause.Hit is { } last && Avoidable.ContainsKey(last.Action) || damage > max) continue;
            var earlier = pull.Hits.Where(x => x.Target == death.Victim && Avoidable.ContainsKey(x.Action) && x.T > t - Weakened && x.T < t - 0.2 && x.Damage > 0).ToList();
            if (earlier.Count == 0 || hp + earlier.Sum(x => x.Damage) <= damage) continue;
            var tethered = cause.Hit is { Action: BoundOfFaith } && pull.Statuses.Any(x => x.Target == death.Victim && x.Status == BurnMark && x.Gained < t && x.Gained > t - 16);
            // When the same moment went wrong for others too, their mistake caused the wipe.
            if (cause.Hit is { } hit && !tethered && !Clean(pull, hit)) continue;
            var (what, mechanic) = Avoidable[earlier[0].Action];
            var who = pull.Get(death.Victim)!;
            explained.Add(death);
            yield return new(earlier[0].T, mechanic, $"{who.Name} was hit by {what}, and had too little health left for {(cause.Hit == null ? "the bleed" : Expected.TryGetValue(cause.Hit.Action, out var known) ? known.Name : "the next hit")}")
            {
                Detail = $"It took {P1Log.Thousands(earlier.Sum(x => x.Damage))}. {Math.Round(t - earlier[^1].T):F0} seconds later they had {P1Log.Thousands(hp)} of {P1Log.Thousands(max)} health.{(tethered ? " They were tethered, and when a tethered player dies their mark explodes on everyone." : "")}",
                AtFault = [who], Victims = [death.Victim], Confidence = Confidence.Likely, Until = death.T + 0.1,
            };
        }

        foreach (var group in died.Where(x => !explained.Contains(x.Death) && x.Cause.Hit is { } h && Expected.ContainsKey(h.Action) && P1Log.AtOnce(pull, h) <= h.MaxHp * 1.5).GroupBy(x => Expected[x.Cause.Hit!.Action].Name))
        {
            var hits = group.Select(x => x.Cause.Hit!).ToList();
            var first = hits.MinBy(h => h.T)!;
            if (!P1Log.FullParty(pull, first.T - 0.1)) continue;
            if (!Clean(pull, first)) continue;
            yield return Unhealed(pull, first.T, group.Key, group.Select(x => x.Death).ToList(), "", Mitigation.Gap(pull, hits, h => P1Log.AtOnce(pull, h)),
                hits.Select(h => new Evidence(h.T, $"{pull.NameOf(h.Target)} had {P1Log.Thousands(h.HpBefore)} of {P1Log.Thousands(h.MaxHp)} health and took {P1Log.Thousands(P1Log.AtOnce(pull, h))}.{Mitigation.Before(pull, h.Target, h.T)} {Mitigation.Describe(pull, h)}")));
        }

        var bled = died.Where(x => !explained.Contains(x.Death) && x.Cause.Tick != null).ToList();
        if (bled.Count > 0 && pull.Hits.LastOrDefault(h => Bleeds.ContainsKey(h.Action) && h.T < bled[0].Cause.Tick!.T && h.T > bled[0].Cause.Tick!.T - 16) is { } source)
            yield return Unhealed(pull, source.T, Bleeds[source.Action], bled.Select(x => x.Death).ToList(), "the bleed after ", "It needed more healing, shields or mitigation.",
                bled.Select(x => new Evidence(x.Cause.Tick!.T, $"{pull.NameOf(x.Death.Victim)} had {P1Log.Thousands(x.Cause.Tick!.HpBefore)} of {P1Log.Thousands(x.Cause.Tick!.MaxHp)} health and the bleed took {P1Log.Thousands(x.Cause.Tick!.Damage)}.")));
    }

    // Everyone took their own share of it and only that.
    private static bool Clean(Pull pull, Hit hit)
    {
        if (!Expected.ContainsKey(hit.Action) || pull.Hits.Any(h => h.Action is FailedTower or FailedTowerToo && h.T > hit.T && h.T < hit.T + 4)) return false;
        var together = pull.Hits.Where(h => Expected.ContainsKey(h.Action) && h.T > hit.T - 1 && h.T < hit.T + 1 && Pull.IsPlayer(h.Target)).ToList();
        // Somebody else taking far more than anyone has at that moment is a mistake, and the pull ended over that.
        if (together.Any(h => P1Log.AtOnce(pull, h) > h.MaxHp * 1.5 && P1Log.Killed(pull, h))) return false;
        return together.GroupBy(h => (h.Seq, h.Source, h.Action)).All(r => Expected[r.Key.Action].Targets is var needed && (needed == 0 || r.Count() == needed))
               && together.GroupBy(h => (h.Target, h.Action)).All(g => g.Count() == 1 || g.Key.Action == Quietus);
    }

    private static Finding Unhealed(Pull pull, double t, string name, List<Death> deaths, string part, string gap, IEnumerable<Evidence> evidence)
        => new(t, name.StartsWith("the ") ? char.ToUpperInvariant(name[4]) + name[5..] : name, $"{P1Log.Names(pull, deaths.Select(d => d.Victim))} died to {part}{name}, which {(part == "" && name.EndsWith('s') ? "were" : "was")} handled correctly")
        {
            Detail = $"{gap} Nobody is named, because the log doesn't show whose was missing.", Victims = deaths.Select(d => d.Victim).ToList(), Confidence = Confidence.Likely,
            Until = deaths.Max(d => d.T) + 0.1, Evidence = evidence.ToList(),
        };
}
