using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Reading Futures Rewritten out of a pull, shared by its checks.
internal static class FruLog
{
    public const uint Territory = 1238;
    // A party restarts at most this long after the mistake it restarts over.
    private const double RestartAfter = 20;
    // A lethal hit's death line follows it by up to three seconds.
    private const double DeathDelay = 4;

    public const uint SpiritTaker = 40289, Doom = 2516, HallowedWings = 40332, MornAfah = 40250, MarkOfMortality = 4372;
    private const uint FirstCones = 40145;

    // Attacks that push whoever they hit.
    public static readonly HashSet<uint> Knockbacks = [40162, 40130, 40207, 40183, 40280, HallowedWings, SpiritTaker];

    // When the party began jumping off over something that went wrong at t.
    public static double? Restart(Pull pull, double t)
        => DeathCause.GaveUpAt(pull) is { } gaveUp && gaveUp > t - 0.5 && gaveUp < t + RestartAfter ? gaveUp : null;

    // Whether anything at t can still have caused the wipe and the strategy's head counts apply.
    public static bool Counts(Pull pull, double t) => P1Log.StillOpen(pull, t) && P1Log.FullParty(pull, t)
        && !pull.Hits.Any(h => h.T > t - DeathDelay && h.T < t - 0.3 && Pull.IsPlayer(h.Target) && !Pull.IsPlayer(h.Source) && P1Log.Killed(pull, h)
                               && pull.Hits.Where(x => x.Target == h.Target && !Pull.IsPlayer(x.Source) && x.T > h.T - 0.2 && x.T < t - 0.05).Sum(x => x.Damage) >= h.HpBefore);

    // Everyone these hits killed, including those whose death the log gives no killer for.
    public static List<uint> KilledBy(Pull pull, IReadOnlyCollection<Hit> hits)
        => P1Log.KilledBy(pull, hits).Union(Judge.Collapse(pull) is not { } collapse ? [] : pull.Deaths
            .Where(d => P1Log.Fell(d) && d.T >= collapse.T - 0.05 && pull.Get(d.Victim) != null && hits.Any(h => h.Target == d.Victim && h.T < d.T && h.T > d.T - DeathDelay)
                        && DeathCause.Fatal(pull, d).Hit is { } fatal && hits.Contains(fatal)).Select(d => d.Victim)).ToList();

    public static List<List<Hit>> Resolves(Pull pull, double from, double to, params uint[] actions)
        => pull.Hits.Where(h => h.T >= from && h.T <= to && actions.Contains(h.Action)).GroupBy(h => (h.Seq, h.Source, h.Action))
            .Select(g => g.Where(h => Pull.IsPlayer(h.Target)).ToList()).ToList();

    // Resolves that belong to one moment.
    public static List<List<List<Hit>>> Waves(Pull pull, double gap, double from, double to, params uint[] actions)
    {
        var waves = new List<List<List<Hit>>>();
        foreach (var resolve in Resolves(pull, from, to, actions).Where(r => r.Count > 0).OrderBy(r => r[0].T))
            if (waves.Count > 0 && resolve[0].T - waves[^1][0][0].T < gap) waves[^1].Add(resolve); else waves.Add([resolve]);
        return waves;
    }

    // A mistake that killed somebody, or that made the party restart when `failed` says the mechanic itself broke.
    // Null when it cost nothing.
    public static Finding? Report(Pull pull, double t, string mechanic, string summary, string detail, IEnumerable<Hit> hits,
        IReadOnlyList<Member> atFault, Confidence confidence, bool failed = false, IEnumerable<uint>? alsoKilled = null)
    {
        var killed = KilledBy(pull, hits.ToList()).Union(alsoKilled ?? []).ToList();
        var restart = failed && Restart(pull, t) != null;
        if (killed.Count == 0 && !restart) return null;
        return new(t, mechanic, summary)
        {
            Detail = detail, AtFault = atFault, Victims = killed, Confidence = confidence, Until = t + DeathDelay,
            MechanicFailed = restart, LeadsTo = restart ? [Judge.ResetKey] : [],
        };
    }

    // Damage Down and Mark of Mortality each take away nine tenths of a player's damage, one on top of the other.
    public static bool Weakens(StatusSpan status) => status.Status is P1Log.DamageDown or MarkOfMortality;

    public static string Weakening(Pull pull, IReadOnlyCollection<uint> who, double from, double to)
    {
        var kinds = pull.Statuses.Where(s => Weakens(s) && who.Contains(s.Target) && s.Gained > from && s.Gained < to).Select(s => s.Status).Distinct().ToList();
        return kinds.Count > 1 ? "Damage Down or Mark of Mortality" : kinds.Contains(MarkOfMortality) ? "Mark of Mortality" : "Damage Down";
    }

    // Limit breaks do full damage whatever the player carries.
    public static readonly HashSet<uint> LimitBreaks = [200, 201, 202, 203, 204, 205, 4238, 4239, 4242, 4243, 4244, 4245, 4246, 7861, 7862, 24858, 34866, 34867];

    // A stack that is a player short leaves Mark of Mortality on everyone in it, and a party with a few of those restarts.
    public static Finding? Costly(Pull pull, Finding? stack)
    {
        if (stack == null || stack.Victims.Count > 0) return stack;
        var marked = P1Log.Members(pull, pull.Statuses.Where(s => s.Status == MarkOfMortality && s.Gained > stack.T - 0.1 && s.Gained < stack.T + 1.5).Select(s => s.Target).Distinct());
        return !stack.MechanicFailed || marked.Count < 2 ? null
            : stack with { Detail = $"{stack.Detail} The stack was too small, which left Mark of Mortality on {P1Log.Names(marked)}. That takes away 90% of their damage, so the party restarted." };
    }

    // Damage Down is the doing of whoever has it, Mark of Mortality that of whoever was missing from the stack.
    public static List<Member> Earned(Pull pull, StatusSpan mark)
    {
        if (mark.Status != MarkOfMortality) return P1Log.Members(pull, [mark.Target]);
        var stack = pull.Hits.Where(h => h.Target == mark.Target && FruRaidDamageCheck.Expected.TryGetValue(h.Action, out var known) && (known.Name.EndsWith("stack") || h.Action == FruFallOfFaithCheck.FireCone) && h.T <= mark.Gained + 0.05 && h.T > mark.Gained - 1.6).LastOrDefault();
        if (stack == null) return [];
        if (stack.Action == FruFallOfFaithCheck.FireCone) return FruFallOfFaithCheck.OffFire(pull, stack.T);
        var hit = pull.HitsOf(stack.Action, stack.T - 0.5, stack.T + 0.5).Select(h => h.Target).ToHashSet();
        var missing = pull.Party.Where(m => !hit.Contains(m.Id) && (!pull.IsDead(m.Id, stack.T) || Lost(pull, m, stack.T) != null)).ToList();
        return missing.Count > 2 ? [] : missing.SelectMany(m => Lost(pull, m, stack.T) is { } death ? Blamed(pull, death) : [m]).Distinct().ToList();
    }

    private static Death? Lost(Pull pull, Member member, double t) => pull.Deaths.LastOrDefault(d => d.Victim == member.Id && !P1Log.Fell(d) && d.T > t - DeathDelay && d.T < t + 0.5 && DeathCause.Fatal(pull, d).Hit is { } hit && hit.T < t - 0.5);

    // Two circles meant for one player each, and somebody stood in more than their own.
    public static Finding? Overlap(Pull pull, List<List<Hit>> resolves, string mechanic, string each)
    {
        var shared = resolves.Where(r => r.Count > 1 && P1Log.KilledBy(pull, r).Count > 0).ToList();
        if (shared.Count == 0) return null;
        var close = P1Log.Members(pull, shared.SelectMany(r => r).Select(h => h.Target));
        return Report(pull, shared[0][0].T, mechanic, $"{P1Log.Names(close)} stood too close together and hit each other",
            each, shared.SelectMany(r => r), close.Count <= 3 ? close : [], close.Count == 2 ? Confidence.Certain : Confidence.Likely);
    }

    // Stacks that need a fixed number of players each.
    public static Finding? Uneven(Pull pull, List<List<Hit>> stacks, int needed, string mechanic, string rule, IReadOnlyCollection<uint>? alsoKilled = null)
    {
        if (stacks.Count == 0 || stacks.All(s => s.Count == needed)) return null;
        var t = stacks[0][0].T;
        var hit = stacks.SelectMany(s => s).Select(h => h.Target).ToList();
        var twice = P1Log.Members(pull, hit.GroupBy(id => id).Where(g => g.Count() > 1).Select(g => g.Key));
        var missing = pull.Party.Where(m => !hit.Contains(m.Id)).ToList();
        var counts = string.Join(" and ", stacks.Select(s => s.Count).OrderDescending());
        var all = stacks.SelectMany(s => s).ToList();
        // Dying shows a few seconds after the hit, so someone already lost can still seem to be standing in place.
        var lost = missing.Select(m => Lost(pull, m, t)).OfType<Death>().ToList();
        if (missing.Count is > 0 and <= 3 && lost.Count > 0)
        {
            var blamed = missing.Where(m => lost.All(d => d.Victim != m.Id)).Concat(lost.SelectMany(d => Blamed(pull, d))).Distinct().ToList();
            return Report(pull, t, mechanic, $"{P1Log.Names(missing)} {P1Log.Were(missing)} missing from a stack, {(lost.Count == missing.Count ? "" : $"{P1Log.Names(pull, lost.Select(d => d.Victim))} ")}already dying from an earlier hit",
                $"{rule} {string.Join(" ", lost.Select(d => Why(pull, d)))}", all, blamed, Confidence.Certain, failed: true, alsoKilled: alsoKilled);
        }
        if (stacks.Select(s => P1Log.Alone(pull, s, missing, needed)).FirstOrDefault(m => m != null) is { } loner)
            return Report(pull, t, mechanic, $"{loner.Name} had a stack and wasn't with the rest of the group", rule, all, [loner], Confidence.Likely, failed: true, alsoKilled: alsoKilled);
        // As many in the stack as are missing from it, each half in one place: either can be the one that went wrong.
        if (missing.Count == 2 && needed == 4 && stacks.Any(s => s.Count == 2) && P1Log.Together(pull, missing, t))
            return Report(pull, t, mechanic, $"{P1Log.Names(missing)} {P1Log.Were(missing)} not in a stack", $"{rule} Nobody is named, because the log doesn't show which two of the four were in the wrong place.", all, [], Confidence.Likely, failed: true, alsoKilled: alsoKilled);
        if (missing.Count is > 0 and <= 3)
            return Report(pull, t, mechanic, $"{P1Log.Names(missing)} {P1Log.Were(missing)} not in a stack", rule, all, missing, Confidence.Certain, failed: true, alsoKilled: alsoKilled);
        if (twice.Count is > 0 and <= 2)
            return Report(pull, t, mechanic, $"{P1Log.Names(twice)} {P1Log.Were(twice)} hit by both stacks", rule, all, twice, Confidence.Certain, failed: true, alsoKilled: alsoKilled);
        return Report(pull, t, mechanic, twice.Count > 0 ? $"The stacks were too close together, so {twice.Count} players were hit by both" : $"The stacks were uneven: {counts} players", rule, all, [], Confidence.Certain, failed: true, alsoKilled: alsoKilled);
    }

    // A stack that is a player short can also kill somebody in it exactly two seconds later, however little it took.
    public static List<uint> Drowned(Pull pull, List<List<Hit>> stacks)
        => Judge.Collapse(pull) is not { } collapse ? [] : pull.Deaths.Where(d => d.T >= collapse.T - 0.05 && P1Log.Fell(d)
            && stacks.Any(s => s.Count < 4 && d.T > s[0].T + 1.8 && d.T < s[0].T + 2.2 && s.Any(h => h.Target == d.Victim))).Select(d => d.Victim).Distinct().ToList();

    // Everyone who died from t on for as long as `within` says, once the pull had started to fall apart.
    public static List<uint> DiedAfter(Pull pull, double t, double within)
        => Judge.Collapse(pull) is not { } collapse ? [] : pull.Deaths.Where(d => pull.Get(d.Victim) != null && d.T >= collapse.T - 0.05 && d.T >= t && d.T <= t + within).Select(d => d.Victim).Distinct().ToList();

    // Whoever carries a status when it goes off at t.
    public static List<uint> Holders(Pull pull, uint status, double t)
        => pull.Statuses.Where(s => s.Status == status && Pull.IsPlayer(s.Target) && s.Gained < t - 1 && s.Gained + s.Duration > t - 1.5 && s.Gained + s.Duration < t + 3 && (s.Lost ?? t) > t - 0.6).Select(s => s.Target).Distinct().ToList();

    // Somebody in an attack nobody is supposed to be hit by.
    public static Finding? Struck(Pull pull, IEnumerable<Hit> hits, string mechanic, string where, string rule, bool certain = true)
    {
        var deadly = hits.Where(h => Pull.IsPlayer(h.Target) && (KilledBy(pull, [h]).Count > 0 || KilledWithNext(pull, h))).DistinctBy(h => h.Target).ToList();
        if (deadly.Count == 0) return null;
        // Whoever is caught by a later one is usually already recovering from this one.
        deadly = deadly.Where(h => h.T < deadly[0].T + 1).ToList();
        var members = P1Log.Members(pull, deadly.Select(h => h.Target));
        return Report(pull, deadly[0].T, mechanic, $"{P1Log.Names(members)} stood in {where}", rule, deadly, members, certain ? Confidence.Certain : Confidence.Likely, alsoKilled: deadly.Select(h => h.Target));
    }

    // The hit took so much that the unavoidable one right behind it finished its target.
    private static bool KilledWithNext(Pull pull, Hit hit)
        => hit.HpBefore > 0 && Judge.Collapse(pull) is { } collapse
           && pull.Hits.Where(h => h.Target == hit.Target && !Pull.IsPlayer(h.Source) && h.T > hit.T - 0.2 && h.T < hit.T + 1).Sum(h => h.Damage) >= hit.HpBefore
           && pull.Deaths.Any(d => d.Victim == hit.Target && !P1Log.Fell(d) && d.T >= collapse.T - 0.05 && d.T >= hit.T && d.T <= hit.T + DeathDelay);

    // One cone aimed at each player. Whoever is hit only by a shared one is the player it was aimed at.
    public static Finding? Crossed(Pull pull, List<List<Hit>> cones, string mechanic, string rule)
    {
        if (cones.FirstOrDefault(c => c.Count > 1 && P1Log.KilledBy(pull, c).Count > 0) is not { } shared) return null;
        var hits = cones.SelectMany(c => c).ToList();
        var inIt = P1Log.Members(pull, shared.Select(h => h.Target));
        var owner = inIt.Where(m => hits.Count(h => h.Target == m.Id) == 1).ToList();
        if (owner.Count != 1 || P1Log.At(pull, owner[0].Id, shared[0].T) is not { } from) return Overlap(pull, cones, mechanic, rule);
        var others = inIt.Where(m => m != owner[0]).ToList();
        if (others.Any(m => P1Log.At(pull, m.Id, shared[0].T) is not { } at || Vector2.Distance(at, from) < 8)) return Overlap(pull, cones, mechanic, rule);
        return Report(pull, shared[0].T, mechanic, $"{owner[0].Name}'s cone went through the other group and hit {P1Log.Names(others)}", rule, hits, owner, Confidence.Likely);
    }

    // Players a knockback carried over the edge.
    public static Finding? KnockedOff(Pull pull, Hit push, string mechanic, string rule)
    {
        if (Judge.Collapse(pull) is not { } collapse) return null;
        var off = pull.Deaths.Where(d => pull.Get(d.Victim) != null && d.T >= collapse.T - 0.05 && d.T > push.T && d.T < push.T + 5 && P1Log.Fell(d)
                                         && P1Log.LeftPlatform(pull, d) is var left && left >= push.T && (left < push.T + 2.5 || left >= d.T)).Select(d => d.Victim).Distinct().ToList();
        if (off.Count == 0) return null;
        var members = P1Log.Members(pull, off);
        return Report(pull, push.T, mechanic, $"{P1Log.Names(members)} {P1Log.Were(members)} knocked off the arena", rule, [], members, Confidence.Certain, alsoKilled: off) is { } found
            ? found with { Until = push.T + 5 } : null;
    }

    // Where everyone stands for the first Cyclonic Break, clockwise from north. Parties give out their spots by
    // role, so it also says where each player belongs later on. Null when two share a direction.
    public static Dictionary<int, Member>? Spots(Pull pull)
    {
        if (pull.HitsOf(FirstCones).FirstOrDefault() is not { } cone || pull.Party.Count != 8) return null;
        var spots = new Dictionary<int, Member>();
        foreach (var member in pull.Party)
            if (P1Log.At(pull, member.Id, cone.T) is not { } at || at.Length() < 1 || !spots.TryAdd(Octant(at), member)) return null;
        return spots;
    }

    // Mana opens with the tanks north and south and the healers between them, Elemental with the tanks north and
    // east. An opening that is neither is more likely somebody out of place than another strategy.
    public static bool OpensAsMana(Dictionary<int, Member> spots) => spots[0].IsTank && spots[4].IsTank && spots[2].IsHealer && spots[6].IsHealer;

    public static bool OpensAsElemental(Dictionary<int, Member> spots) => spots[0].IsTank && spots[2].IsTank && spots[4].IsHealer && spots[6].IsHealer;

    // The same spots, but only when they are the ones the party's strategy gives out.
    public static Dictionary<int, Member>? KnownSpots(PullContext ctx)
        => Spots(ctx.Pull) is { } spots && (ctx.Mana && OpensAsMana(spots) || ctx.Elemental && OpensAsElemental(spots)) ? spots : null;

    public static int Octant(Vector2 at) => ((int)MathF.Round(MathF.Atan2(at.X, -at.Y) / (MathF.PI / 4)) + 8) % 8;

    // Whose mistake an earlier death was, where the log shows it. Whoever died isn't at fault just for dying.
    public static List<Member> Blamed(Pull pull, Death death)
    {
        if (pull.Get(death.Victim) is not { } victim) return [];
        if (P1Log.Fell(death) && ThrownBy(pull, death) is { } jump)
            return P1Log.Members(pull, pull.HitsOf(SpiritTaker).Where(h => h.Seq == jump.Seq).Select(h => h.Target).Distinct());
        if (Pushed(pull, death)) return [victim];
        if (DeathCause.Fatal(pull, death).Hit is not { } hit) return [];
        if (FruRaidDamageCheck.Avoidable.ContainsKey(hit.Action) || InLine(pull, hit) != null) return [victim];
        if (hit.Action == MornAfah && pull.HitsOf(MornAfah, hit.T - 0.5, hit.T + 0.5).Where(h => Pull.IsPlayer(h.Target)).All(h => h.Target == victim.Id)) return [victim];
        return hit.Action is FruPandoraCheck.AkhMornLeft or FruPandoraCheck.AkhMornRight && FruPandoraCheck.Across(pull, hit.T) is { } across ? [across] : [];
    }

    // How an earlier death came about, and why nobody is named when the log doesn't show it.
    public static string Because(Pull pull, Death death)
        => $"{Why(pull, death)}{(Blamed(pull, death).Count == 0 ? " Nobody is named, because the log doesn't show whose mistake that death was." : "")}";

    // One of Fulgent Blade's lines makes the next hit take many times as much.
    private static Hit? InLine(Pull pull, Hit hit)
        => hit.Damage <= hit.MaxHp * 2 ? null : pull.Hits.LastOrDefault(h => h.Target == hit.Target && FruPandoraCheck.Paths.Contains(h.Action) && h.T < hit.T && h.T > hit.T - 5);

    private static Hit? ThrownBy(Pull pull, Death death) => pull.Hits.LastOrDefault(h => h.Target == death.Victim && h.Action == SpiritTaker && h.T < death.T && h.T > death.T - 5);

    private static bool Pushed(Pull pull, Death death) => P1Log.Fell(death) && pull.Hits.Any(h => h.Target == death.Victim && h.Action == HallowedWings && h.T < death.T && h.T > death.T - 6);

    // How somebody died, for a mistake that only follows from it.
    public static string Why(Pull pull, Death death)
        => P1Log.Fell(death) && ThrownBy(pull, death) is { } jump
            ? $"{pull.NameOf(death.Victim)} had been thrown off the arena by Spirit Taker at {ReportText.Clock(jump.T)}, standing too close to {P1Log.Names(pull, pull.Hits.Where(h => h.Action == SpiritTaker && h.Seq == jump.Seq && h.Target != death.Victim).Select(h => h.Target))}."
            : P1Log.Fell(death) && pull.Statuses.Any(s => s.Target == death.Victim && s.Status == Doom && s.Gained < death.T && s.Gained > death.T - 9)
                ? $"{pull.NameOf(death.Victim)} had looked at a Shadoweye and died to its Doom at {ReportText.Clock(death.T)}."
            : Pushed(pull, death)
                ? $"{pull.NameOf(death.Victim)} had been pushed off the arena by Hallowed Wings at {ReportText.Clock(death.T)}."
            : DeathCause.Fatal(pull, death).Hit is { } struck && FruRaidDamageCheck.Avoidable.TryGetValue(struck.Action, out var known)
                ? $"{pull.NameOf(death.Victim)} had been hit by {known.Name} at {ReportText.Clock(struck.T)} and died."
            : DeathCause.Fatal(pull, death).Hit is { Action: MornAfah } alone && Blamed(pull, death).Count > 0
                ? $"{pull.NameOf(death.Victim)} had taken Morn Afah alone at {ReportText.Clock(alone.T)}, away from the others."
            : DeathCause.Fatal(pull, death).Hit is { Action: FruPandoraCheck.AkhMornLeft or FruPandoraCheck.AkhMornRight } morn && FruPandoraCheck.Across(pull, morn.T) is { } across
                ? $"{across.Name} had stood on the other half's side of Pandora at {ReportText.Clock(morn.T)}, so both Akh Morns went to the same group and killed {pull.NameOf(death.Victim)}."
            : DeathCause.Fatal(pull, death).Hit is { } fatal && InLine(pull, fatal) is { } line
                ? $"{pull.NameOf(death.Victim)} had stood in one of Fulgent Blade's lines at {ReportText.Clock(line.T)}, and with the weakness it leaves the next hit killed them at {ReportText.Clock(death.T)}."
            : $"{DeathCause.Explain(pull, death, [], null).Text}.";

    public static float Degrees(Vector2 a, Vector2 b)
        => a.Length() < 0.01f || b.Length() < 0.01f ? 0 : MathF.Acos(Math.Clamp(Vector2.Dot(a, b) / (a.Length() * b.Length()), -1f, 1f)) * 180f / MathF.PI;
}
