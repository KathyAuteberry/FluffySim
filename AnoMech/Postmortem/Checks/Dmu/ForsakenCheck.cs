using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.DmuNative.Forsaken;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

// Only deaths and exploding towers are looked into. A set of towers everyone lived through says
// nothing, however loosely it was played.
public sealed class ForsakenCheck : IMechanicCheck
{
    private const string Mechanic = "Forsaken";
    private const float SpellRadius = 5f;
    // Closer than this to their own spot, a player did their part; the others' drift decides.
    private const float OnSpot = 0.8f;
    // Up to here is how loosely the spots are played when everything goes well.
    private static float Usual(ForsakenJob job) => job switch { ForsakenJob.StackHelp => 2f, ForsakenJob.StackSoak or ForsakenJob.CircleSoak => 1.5f, _ => 1.3f };
    // From the hit that kills to the client's death line.
    private const double DeathLag = 4.5;
    private const float BarelyInside = 0.5f;
    private const float AimTolerance = 1.5f * MathF.PI / 180;

    private static readonly uint[] EndHits = [ActionId.FuturesEndResolve, ActionId.PastsEndResolve, ActionId.FuturesEndCloneResolve, ActionId.PastsEndCloneResolve];
    private static readonly uint[] SpellHits = [ActionId.Spelldriver, ActionId.Spellscatter, ActionId.Spellwave];

    public uint Territory => 1363;

    // The party stands in its columns as Forsaken lands.
    internal static IEnumerable<SeatHint> Lineups(Pull pull)
        => pull.HitsOf(ActionId.Forsaken).Select(h => h.T).Distinct().Select(t => new SeatHint(t, role => DmuForsakenAi.LineupSpots[(int)role]));

    public IEnumerable<SeatHint> SeatHints(PullContext ctx) => ctx.Mana ? Lineups(ctx.Pull).Concat(Towers(ctx.Pull)) : [];

    private static IEnumerable<SeatHint> Towers(Pull pull)
    {
        // Columns also share their towers: the first melee with the physical ranged, the main tank with the regen healer.
        foreach (var wave in ForsakenWaves.Read(pull))
        {
            var soakers = wave.Soakers.Select(pull.Get).OfType<Member>().ToList();
            if (soakers.Count != 4) continue;
            var melee = Pair(soakers, m => m.IsMelee, m => m.IsPhysRanged, m => m.IsCaster);
            var tank = Pair(soakers, m => m.IsTank, m => m.Job is 6 or 24 or 33, m => m.Job is 28 or 40);
            yield return new SeatHint(wave.T, role => role switch
            {
                PartyRole.MeleeDpsA => Standing(melee, true),
                PartyRole.MeleeDpsB => Standing(melee, false),
                PartyRole.MainTank => Standing(tank, true),
                PartyRole.OffTank => Standing(tank, false),
                _ => null,
            });

            Vector2? Standing((Member First, Member Second)? pair, bool first)
                => pair is { } p ? pull.At((first ? p.First : p.Second).Id, wave.T)?.At : null;
        }

        (Member, Member)? Pair(List<Member> soakers, Func<Member, bool> kind, Func<Member, bool> firstPartner, Func<Member, bool> secondPartner)
        {
            var both = pull.Party.Where(kind).ToList();
            var soaking = soakers.Where(kind).ToList();
            if (both.Count != 2 || soaking.Count != 1 || soakers.Any(firstPartner) == soakers.Any(secondPartner)) return null;
            var other = both.First(m => m != soaking[0]);
            return soakers.Any(firstPartner) ? (soaking[0], other) : (other, soaking[0]);
        }
    }

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        var explained = false;
        foreach (var wave in ForsakenWaves.Read(pull, ctx.Mana))
        {
            var scene = new Scene(pull, wave) { Mana = ctx.Mana };
            // One set explodes or overlaps once; what happens to the survivors in it follows from that.
            if ((CaughtByCleave(scene) ?? Exploded(scene) ?? Overlap(scene) ?? ShortStack(scene)) is not { } finding) continue;
            var consequence = finding.Key != "";
            if (consequence && !explained || explained && finding.Confidence == Confidence.Possible) continue;
            yield return finding;
            explained |= finding.Confidence >= Confidence.Likely;
            // Past an exploded tower or a set lost to an earlier death there is nothing left to learn but what it left behind.
            if (consequence || finding.Impact == Impact.Wipes) break;
        }
        if (explained && LeftoverSpells(pull) is { } leftover) yield return leftover;
    }

    private static string ShortKey(int wave) => $"forsaken-short-{wave}";
    private const string LeftoverKey = "forsaken-leftover";
    private static string[] LaterSets(int wave) => [.. Enumerable.Range(wave + 1, 8).Select(ShortKey), LeftoverKey];
    private static string Set(ForsakenWave wave) => $"tower set {wave.Index + 1}";

    // ---- a tower not taken by two ----

    private static Finding? Exploded(Scene s)
    {
        var (pull, wave) = (s.Pull, s.Wave);
        var blasts = pull.HitsOf(ActionId.TheRiverOfLight, wave.T, wave.T + 2).ToList();
        if (blasts.Count == 0) return null;
        var bad = wave.Towers.Where(t => t.Soakers.Count != 2).OrderBy(t => t.Soakers.Count).ToList();
        if (bad.Count == 0) return null;
        var victims = s.DeathsBy(wave.T + 5).Select(d => d.Victim).ToList();
        if (victims.Count == 0) return null;
        var tower = bad[0];
        var where = wave.Side(tower.At);
        var got = tower.Soakers.Count == 0 ? "nobody" : $"only {Names(pull, tower.Soakers)}";
        var evidence = new List<Evidence> { new(wave.T, $"The {where} tower had {(tower.Soakers.Count > 2 ? $"{tower.Soakers.Count} players" : got)} in it.") };

        if (s.Gone.Count > 0)
            return Consequence(s, $"the {where} tower was short because {Names(pull, s.Gone)} {(s.Gone.Count == 1 ? "was" : "were")} dead", victims, evidence);

        var absent = wave.Jobs.Keys.Where(id => wave.Soaks(id) && !wave.Soakers.Contains(id)).ToList();
        var extra = wave.Soakers.Where(id => wave.Jobs.Count == 8 && !wave.Soaks(id)).ToList();
        // Everybody due was in a tower, so two of them chose the same one, even if somebody ran to fill the other.
        var crowd = wave.Towers.FirstOrDefault(t => t.Soakers.Count > 2 && !t.Soakers.Any(extra.Contains));
        if (wave.Jobs.Count < 8 || absent.Count == 0 && (extra.Count == 0 || crowd != null))
        {
            if (crowd != null && tower == crowd) where = wave.Side(wave.Towers.First(t => t != crowd).At);
            var strays = crowd == null ? [] : crowd.Soakers.Where(id => wave.BySeat.TryGetValue(id, out var spot) && Vector2.Distance(spot, crowd.At) > ForsakenTower.Radius + 1).ToList();
            if (crowd != null && strays.Count == 1)
                return new Finding(wave.T, Mechanic, $"{Set(wave)}: {Names(pull, strays)} went to the {wave.Side(crowd.At)} tower instead of the {where} one, so the {where} tower exploded")
                {
                    Detail = $"{Names(pull, strays)} had {ShapeName(wave.Shapes[strays[0]])}, and by seat the {where} tower was theirs.{(extra.Count > 0 ? $" {Names(pull, extra)} tried to fill it." : "")}",
                    AtFault = [pull.Get(strays[0])!], Victims = victims, Confidence = Confidence.Likely, Impact = Impact.Wipes, Until = wave.T + 8,
                    Evidence = [new(wave.T, $"{Names(pull, crowd.Soakers)} were all in the {wave.Side(crowd.At)} tower.")], LeadsTo = LaterSets(wave.Index),
                };
            return new Finding(wave.T, Mechanic, crowd != null
                ? $"{Set(wave)}: {Names(pull, crowd.Soakers)} all took the {wave.Side(crowd.At)} tower, so the other one exploded"
                : $"{Set(wave)}: the {where} tower had {got} in it and exploded")
            {
                Detail = "Each tower needs exactly two players.",
                Victims = victims, Confidence = Confidence.Likely, Impact = Impact.Wipes, Until = wave.T + 8, Evidence = evidence, LeadsTo = LaterSets(wave.Index),
            };
        }
        var atFault = (absent.Count > 0 ? absent : extra).Select(id => pull.Get(id)!).ToList();
        string summary, detail;
        if (absent.Count > 0)
        {
            foreach (var id in absent)
                if (pull.At(id, wave.T) is { } at)
                    evidence.Add(new(wave.T, FormattableString.Invariant($"{pull.NameOf(id)} was {Vector2.Distance(at.At, tower.At):F1}y from its centre; the tower reaches {ForsakenTower.Radius:F0}y.")));
            var late = absent.Count == 1 && pull.TrackOf(absent[0], wave.T, wave.T + 1.5).Any(p => Vector2.Distance(p.At, tower.At) <= ForsakenTower.Radius);
            summary = late ? $"{Names(pull, absent)} reached the {where} tower too late, so it exploded"
                : $"{Names(pull, absent)} did not take the {where} tower, so it exploded";
            detail = $"In {Set(wave)} {Names(pull, absent)} had {string.Join(" and ", absent.Select(id => ShapeName(wave.Shapes[id])))} and should have soaked{(tower.Soakers.Count > 0 ? $" with {Names(pull, tower.Soakers)}" : "")}.";
        }
        else
        {
            summary = $"{Names(pull, extra)} stood in a tower that was not theirs, so it exploded";
            detail = $"In {Set(wave)} the towers belonged to {Names(pull, wave.Jobs.Keys.Where(wave.Soaks))}.";
        }
        return new Finding(wave.T, Mechanic, summary)
        {
            Detail = detail, AtFault = atFault, Victims = victims, Confidence = Confidence.Certain, Impact = Impact.Wipes, Until = wave.T + 8,
            Evidence = evidence, LeadsTo = LaterSets(wave.Index),
        };
    }

    // ---- two hits on one player ----

    // Ends and spells leave a vulnerability that makes the next one lethal, so everyone may take only one.
    private static Finding? Overlap(Scene s)
    {
        var (pull, wave) = (s.Pull, s.Wave);
        var victims = s.DeathsBy(wave.SpellT + DeathLag).Where(d => s.HitsOn(d.Victim).Count >= 2).Select(d => d.Victim).ToList();
        if (victims.Count == 0) return null;
        var evidence = victims.Select(v => new Evidence(wave.SpellT, $"{pull.NameOf(v)} took {string.Join(" and ", s.HitsOn(v).Select(h => AttackName(h.Action)))}.")).ToList();
        if (s.Gone.Count > 0 && victims.All(v => s.Count(v, s.WithEveryoneBack()) <= 1))
            return Consequence(s, $"{Names(pull, victims)} took two hits while the party was missing {Names(pull, s.Gone)}", victims, evidence);

        // Whoever could have prevented it just by standing on their own spot.
        var withEnd = victims.Any(v => s.HitsOn(v).Any(h => EndHits.Contains(h.Action)));
        float Off(uint id) => s.Off(id, withEnd);
        bool Astray(uint id) => !wave.Jobs.TryGetValue(id, out var job) || Off(id) > Usual(job);
        var swap = victims.Select(v => (Victim: v, Other: s.SwappedWith(v))).FirstOrDefault(p => p.Other is { } o && s.Count(p.Victim, s.OnOwnSpot(p.Victim, o)) <= 1);
        List<uint> off;
        if (swap.Other is { } partner) off = [swap.Victim, partner];
        else
        {
            off = victims.SelectMany(v => pull.Party.Select(m => m.Id)
                    .Where(id => Off(id) >= OnSpot && s.Count(v, s.Plain) >= 2 && s.Count(v, s.OnOwnSpot(id)) <= 1))
                .Distinct().OrderByDescending(Off).ToList();
            off = off.Where(id => Off(id) * 2 >= Off(off[0])).ToList();
            if (off.Where(Astray).ToList() is { Count: > 0 } astray) off = astray;
        }
        // Others who took two hits for a reason of their own.
        var also = swap.Other == null ? [] : pull.Party.Select(m => m.Id).Where(id => !off.Contains(id) && Off(id) >= 3
            && victims.Any(v => s.Count(v, s.OnOwnSpot([.. off])) >= 2 && s.Count(v, s.OnOwnSpot([.. off, id])) <= 1)).ToList();
        // Both near enough to their spots, yet too near each other: the gap was theirs to keep.
        var close = off.Count == 0 ? victims.Select(s.TooCloseTo).FirstOrDefault(p => p != null) : null;
        if (close is { } gap) off = [gap.Victim, gap.Owner];

        var victim = off.Count > 0 ? victims.OrderByDescending(v => s.Count(v, s.OnOwnSpot(off[0])) <= 1).First() : victims[0];
        if (close is { } near)
            evidence.Add(new(wave.SpellT, FormattableString.Invariant($"{pull.NameOf(near.Owner)} and {pull.NameOf(near.Victim)} were {near.Gap:F1}y apart; {near.Attack} reaches {SpellRadius:F0}y.")));
        else foreach (var id in off)
            evidence.Add(new(wave.SpellT, FormattableString.Invariant($"{pull.NameOf(id)} was {Off(id):F1}y from their spot.")));
        if (swap.Other is { } second && s.SettledFirst(swap.Victim, second) is { } first)
            evidence.Add(new(first.T, $"{pull.NameOf(first.Id)} was in {pull.NameOf(first.Id == second ? swap.Victim : second)}'s place first."));
        foreach (var id in also) evidence.Add(new(wave.SpellT, FormattableString.Invariant($"{pull.NameOf(id)} was {Off(id):F1}y from their spot.")));
        var clean = s.Gone.Count == 0;
        // Nobody stood worse than people do when it works, so naming someone would be picking at random.
        var hair = swap.Other == null && close == null && off.Count > 0 && !off.Any(Astray);
        return new Finding(wave.SpellT, Mechanic, $"{Set(wave)}: {(close is { } c ? $"{pull.NameOf(c.Owner)} and {pull.NameOf(c.Victim)} stood too close together, so {(victims.Count == 2 && victims.Contains(c.Owner) ? "both" : Names(pull, victims))} took two hits" : Explain(s, victims, victim, hair ? [] : off, hair))}{(also.Count > 0 ? $"; {Names(pull, also)} {(also.Count == 1 ? "was" : "were")} in the wrong place too" : "")}")
        {
            Detail = hair ? "Everyone was about where they usually stand, so it was a close call and nobody is named." : off.Count > 0 ? string.Join(" ", off.Concat(also).Where(wave.Jobs.ContainsKey).Select(id => Should(s, id))) : s.Mana ? "Nobody was clearly off their spot." : "An End or a spell makes the next one lethal, so everyone may take only one.",
            AtFault = hair ? [] : off.Concat(also).Select(id => pull.Get(id)!).ToList(),
            Victims = victims,
            Confidence = clean && off.Count is 1 or 2 ? Confidence.Likely : Confidence.Possible,
            Impact = Impact.Kills,
            Until = wave.SpellT + 6,
            Evidence = evidence,
            LeadsTo = LaterSets(wave.Index),
        };
    }

    private static string Explain(Scene s, List<uint> victims, uint victim, List<uint> off, bool hair)
    {
        var (pull, wave) = (s.Pull, s.Wave);
        if (!s.Mana) return $"{Names(pull, victims)} took two hits";
        string N(uint id) => pull.NameOf(id);
        if (off.Count > 0 && s.SwappedWith(off[0]) is { } other)
            return $"{N(off[0])} ({ShapeName(wave.Shapes[off[0]])}) and {N(other)} ({ShapeName(wave.Shapes[other])}) stood in each other's places, and {Names(pull, victims)} took two hits";
        if (off.Count > 0 && wave.Soaks(off[0]) && wave.Spots.TryGetValue(off[0], out var due)
            && wave.Towers.FirstOrDefault(t => t.Soakers.Contains(off[0])) is { } taken && Vector2.Distance(due, taken.At) > ForsakenTower.Radius + 1)
            return $"{N(off[0])} took the {wave.Side(taken.At)} tower instead of the {wave.Side(wave.Towers.First(t => t != taken).At)} one, and {Names(pull, victims)} took two hits";
        var spots = s.Plain;
        var job = wave.Jobs.TryGetValue(victim, out var j) ? j : (ForsakenJob?)null;
        // The victim did their part, so the sentence is about whoever didn't.
        var others = off.Count > 0 && !off.Contains(victim);
        var astray = $"{Names(pull, off)} {(off.Count == 1 ? "was" : "were")} out of place";
        string Theirs(uint owner) => off.Count == 1 && off[0] == owner ? "their" : $"{N(owner)}'s";
        var logged = s.HitsOn(victim).Select(h => h.Action).ToHashSet();
        foreach (var attack in s.Attacks(spots).Where(a => a.IsEnd ? logged.Overlaps(EndHits) : logged.Contains(SpellOf(a.Shape))).Where(a => a.Hits(spots.Spell[victim]) || a.IsEnd && a.Hits(spots.End[victim])))
        {
            if (attack.IsEnd && job is not (ForsakenJob.EndBait or ForsakenJob.ConeSoak))
                return others ? $"{astray}, and the End aimed at {(off.Count == 1 && off[0] == attack.Owner ? "them" : N(attack.Owner))} hit {N(victim)} as well"
                    : hair && attack.Owner != victim ? $"the End aimed at {N(attack.Owner)} just reached {N(victim)} as well"
                    : attack.Owner == victim ? $"{N(victim)} stood too close to Kefka and drew an End on top of the spell"
                    : $"{N(victim)} stood too close to {N(attack.Owner)} and was hit by the End aimed at them";
            if (attack.Shape == ForsakenShape.Cone && job != ForsakenJob.ConeBait)
                return others ? $"{astray}, so {Theirs(attack.Owner)} cone {(attack.Aim == victim ? "went into" : "also hit")} {N(victim)}"
                    : off.Count > 0 && attack.Aim == victim && attack.Owner != victim ? $"{N(victim)} was out of place and took {N(attack.Owner)}'s cone, which was meant for someone else"
                    : off.Count > 0 && attack.Aim != victim ? $"{N(victim)} stood in {N(attack.Owner)}'s cone, which went towards {N(attack.Aim!.Value)}"
                    : attack.Aim is { } aim && aim != victim ? $"{N(attack.Owner)}'s cone went towards {N(aim)} and also hit {N(victim)}"
                    : $"{N(attack.Owner)}'s cone went into {N(victim)}, who was nearer than the player meant to take it";
            if (attack.Shape == ForsakenShape.Circle && attack.Owner != victim) return $"{(others ? $"{astray}, and {Theirs(attack.Owner)}" : $"{N(attack.Owner)}'s")} circle also hit {N(victim)}";
            if (attack.Shape == ForsakenShape.Stack && attack.Owner != victim && job is ForsakenJob.StackSoak or ForsakenJob.CircleSoak or ForsakenJob.ConeBait)
                return $"{(others ? $"{astray}, and {Theirs(attack.Owner)}" : $"{N(attack.Owner)}'s")} stack also hit {N(victim)}";
        }
        if (job == ForsakenJob.StackHelp && s.Attacks(spots).Count(a => a.Shape == ForsakenShape.Stack && a.Hits(spots.Spell[victim])) > 1)
            return others ? $"{astray}, so both stacks reached {N(victim)}" : $"{N(victim)} stood inside both stacks";
        return $"{Names(pull, victims)} took two hits";
    }

    // ---- All Things Ending ----

    private static Finding? CaughtByCleave(Scene s)
    {
        var (pull, wave) = (s.Pull, s.Wave);
        foreach (var hit in pull.Hits.Where(h => h.Action is ActionId.AllThingsEndingFuture or ActionId.AllThingsEndingPast && h.T > wave.T - 3 && h.T < wave.T + 3 && Pull.IsPlayer(h.Target)))
        {
            if (!pull.Deaths.Any(d => d.Victim == hit.Target && d.T > hit.T && d.T < hit.T + DeathLag) || pull.Get(hit.Target) is not { } victim) continue;
            if (hit.SourceAt is not { } clone || pull.Casts.LastOrDefault(c => c.Source == hit.Source && c.Action == hit.Action && c.T < hit.T) is not { } cast) continue;
            var facing = new Vector2(MathF.Sin(hit.SourceHeading), MathF.Cos(hit.SourceHeading));
            var cleaved = hit.Action == ActionId.AllThingsEndingPast ? -facing : facing;
            var spotSafe = !wave.Spots.TryGetValue(victim.Id, out var spot) || Vector2.Dot(spot - clone, cleaved) < 0;
            var side = hit.Action == ActionId.AllThingsEndingPast ? "behind" : "in front of";
            var depth = hit.TargetAt is { } at ? Vector2.Dot(at - clone, cleaved) : (float?)null;
            return new Finding(hit.T, Mechanic, $"{victim.Name} was still {side} {(clone.Length() < 0.5f ? "Kefka" : "a clone")} when All Things Ending went off before {Set(wave)}")
            {
                Detail = spotSafe ? $"The other side was safe.{(s.Mana && depth is < BarelyInside ? BarelyCaught(pull, cast, clone, victim, cleaved) : "")}" : "The usual tower spot was inside this one as well, so an off-target bait may have turned the clone.",
                AtFault = spotSafe ? [victim] : [],
                Victims = [victim.Id],
                Confidence = spotSafe ? Confidence.Certain : Confidence.Possible,
                Impact = Impact.Kills,
                Until = hit.T + 6,
                Evidence = [new(hit.T, depth is { } y and >= 0.5f ? FormattableString.Invariant($"{victim.Name} was {y:F1}y inside the cleave.") : depth != null ? $"{victim.Name} was just inside the edge of the cleave." : $"{victim.Name} was hit by the cleave.")],
                LeadsTo = [ShortKey(wave.Index), .. LaterSets(wave.Index)],
            };
        }
        return null;
    }

    // Each cleave aims at a random member as its cast starts and never turns again. The nearer that
    // member stands to an off-centre clone, the further it turns from where the stack should send it.
    private static string BarelyCaught(Pull pull, Cast cast, Vector2 clone, Member victim, Vector2 cleaved)
    {
        var text = $" One step {Compass(-cleaved)} was enough.";
        var party = pull.Party.Where(m => !pull.IsDead(m.Id, cast.T)).Select(m => (Member: m, At: pull.At(m.Id, cast.T))).Where(x => x.At is { Age: < 1.5 })
            .Select(x => (x.Member, At: x.At!.Value.At)).ToList();
        if (party.Count == 0 || pull.At(victim.Id, cast.T + cast.Duration) is not { } caught) return text;
        var middle = party.Aggregate(Vector2.Zero, (sum, x) => sum + x.At) / party.Count;
        if (middle.Length() < 1) return text;
        var stack = Vector2.Normalize(middle) * (cast.Action == ActionId.AllThingsEndingPast ? DmuForsakenAi.PastMeleeFromCenter : DmuForsakenAi.FutureMeleeFromCenter);
        var forward = cast.Action == ActionId.AllThingsEndingPast ? -cleaved : cleaved;
        var intended = Vector2.Normalize(stack - clone) * (cast.Action == ActionId.AllThingsEndingPast ? -1 : 1);
        if (Vector2.Dot(caught.At - clone, intended) > 0) return text;
        var near = party.Where(x => Vector2.Distance(x.At, clone) < Vector2.Distance(stack, clone) - 1
            && Vector2.Dot(Vector2.Normalize(x.At - clone), forward) > MathF.Cos(AimTolerance)).OrderBy(x => Vector2.Distance(x.At, clone)).ToList();
        return near.Count == 0 ? text : $"{text} {near[0].Member.Name} stood nearest to the clone as it picked a random target, and may have turned it further than planned.";
    }

    // ---- a stack without three ----

    private static Finding? ShortStack(Scene s)
    {
        var (pull, wave) = (s.Pull, s.Wave);
        foreach (var stack in pull.Resolves(ActionId.Spelldriver, wave.T, wave.T + 1.5).Where(g => g.Count() < 3))
        {
            var victims = stack.Select(h => h.Target).Where(id => pull.Deaths.Any(d => d.Victim == id && d.T > wave.SpellT && d.T < wave.SpellT + DeathLag)).ToList();
            if (victims.Count == 0) continue;
            var evidence = new List<Evidence> { new(wave.SpellT, $"The stack hit {stack.Count()} instead of three.") };
            if (s.Gone.Count > 0) return Consequence(s, $"{Names(pull, victims)} died in a stack that was short while {Names(pull, s.Gone)} {(s.Gone.Count == 1 ? "was" : "were")} dead", victims, evidence);
            var stacked = pull.HitsOf(ActionId.Spelldriver, wave.T, wave.T + 1.5).Select(h => h.Target).ToHashSet();
            var missing = wave.Jobs.Where(j => (j.Value is ForsakenJob.StackHelp || j.Value is ForsakenJob.ConeSoak && wave.Index % 2 == 0) && !stacked.Contains(j.Key)).Select(j => j.Key).ToList();
            if (missing.Count == 0) continue;
            var alone = P1Log.Alone(pull, stack.ToList(), P1Log.Members(pull, missing), 3);
            var holder = stack.MinBy(h => h.TargetIndex)!.Target;
            if (alone == null && missing.Count == 1 && s.OffAround(holder) <= Usual(wave.Jobs.GetValueOrDefault(holder)) && s.OffAround(missing[0]) <= Usual(wave.Jobs[missing[0]]))
                return new Finding(wave.SpellT, Mechanic, $"{Set(wave)}: {pull.NameOf(missing[0])} was just out of reach of {pull.NameOf(holder)}'s stack, so only {stack.Count()} shared it")
                {
                    Detail = "Each stack needs three players. Both were about where people usually stand, so nobody is named.", Victims = victims,
                    Confidence = Confidence.Likely, Impact = Impact.Kills, Until = wave.SpellT + 6, Evidence = evidence, LeadsTo = LaterSets(wave.Index),
                };
            if (alone == null && missing.Count == 1 && s.OffAround(holder) is var strayed && strayed > s.OffAround(missing[0]) + 0.3f)
            {
                evidence.Add(new(wave.SpellT, FormattableString.Invariant($"{pull.NameOf(holder)} was {strayed:F1}y from their spot, {pull.NameOf(missing[0])} {s.OffAround(missing[0]):F1}y.")));
                return new Finding(wave.SpellT, Mechanic, $"{Set(wave)}: {pull.NameOf(holder)} had the stack and was too far from {pull.NameOf(missing[0])}, so only {stack.Count()} shared it")
                {
                    Detail = $"Each stack needs three players. {Should(s, holder)}", AtFault = [pull.Get(holder)!], Victims = victims,
                    Confidence = Confidence.Likely, Impact = Impact.Kills, Until = wave.SpellT + 6, Evidence = evidence, LeadsTo = LaterSets(wave.Index),
                };
            }
            return new Finding(wave.SpellT, Mechanic, alone != null ? $"{Set(wave)}: {alone.Name} had a stack and wasn't with {Names(pull, missing)}, who share it" : $"{Set(wave)}: {Names(pull, missing)} missed the stack, and {Names(pull, victims)} died in it")
            {
                Detail = "Each stack needs three players.", AtFault = alone != null ? [alone] : missing.Select(id => pull.Get(id)!).ToList(), Victims = victims,
                Confidence = missing.Count == 1 ? Confidence.Certain : Confidence.Likely, Impact = Impact.Kills, Until = wave.SpellT + 6, Evidence = evidence, LeadsTo = LaterSets(wave.Index),
            };
        }
        return null;
    }

    // Trouble that an earlier death explains. It names nobody and only links that death to the wipe.
    private static Finding Consequence(Scene s, string what, List<uint> victims, List<Evidence> evidence) => new(s.Wave.T, Mechanic, $"{Set(s.Wave)}: {what}")
    {
        Victims = victims, Confidence = Confidence.Likely, Impact = Impact.Kills, Until = s.Wave.T + 8, Evidence = evidence,
        Key = ShortKey(s.Wave.Index), LeadsTo = LaterSets(s.Wave.Index),
    };

    // Kefka kills whoever still holds a spell when the towers are over. With every tower taken as
    // planned nobody does, so this only follows from an earlier death.
    private static Finding? LeftoverSpells(Pull pull)
    {
        var hits = pull.HitsOf(ActionId.ForsakenLeftoverSpell).Where(h => pull.Deaths.Any(d => d.Victim == h.Target && d.T > h.T && d.T < h.T + DeathLag)).ToList();
        if (hits.Count == 0) return null;
        var victims = hits.Select(h => h.Target).Distinct().ToList();
        return new(hits[0].T, Mechanic, $"{Names(pull, victims)} still held spells when Forsaken ended and died to them")
        {
            Detail = "Every tower uses up a spell. After the earlier mistake some went unused, and Kefka kills whoever still has one at the end.",
            Victims = victims, Confidence = Confidence.Likely, Impact = Impact.Kills, Until = hits[0].T + 6, Key = LeftoverKey,
        };
    }

    private static string Should(Scene s, uint id)
    {
        var name = s.Pull.NameOf(id);
        var shape = ShapeName(s.Wave.Shapes[id]);
        var tower = s.Wave.Spots.TryGetValue(id, out var spot) ? s.Wave.Towers.MinBy(t => Vector2.Distance(t.At, spot))!.At : default;
        return s.Wave.Jobs[id] switch
        {
            ForsakenJob.StackSoak => $"{name} had {shape} and belonged on the inner edge of the {s.Wave.Side(tower)} tower.",
            ForsakenJob.ConeSoak when s.Wave.Index % 2 == 0 => $"{name} had {shape} and belonged on the outer edge of the {s.Wave.Side(tower)} tower.",
            ForsakenJob.ConeSoak => $"{name} had {shape} and belonged on the inner edge of the {s.Wave.Side(tower)} tower.",
            ForsakenJob.CircleSoak => $"{name} had {shape} and belonged on the outer edge of the {s.Wave.Side(tower)} tower, away from everyone.",
            ForsakenJob.ConeBait => $"{name} should have stood outside the {s.Wave.Side(tower)} tower, nearest to the cone holder in it.",
            ForsakenJob.StackHelp => $"{name} should have stood by Kefka, inside the stack.",
            _ => $"{name} should have baited an End behind Kefka, away from the towers.",
        };
    }

    private static string ShapeName(ForsakenShape shape) => shape switch
    {
        ForsakenShape.Stack => "the stack", ForsakenShape.Circle => "the circle", ForsakenShape.Cone => "the cone", _ => "no spell",
    };

    private static uint SpellOf(ForsakenShape shape) => shape switch
    {
        ForsakenShape.Stack => ActionId.Spelldriver, ForsakenShape.Circle => ActionId.Spellscatter, _ => ActionId.Spellwave,
    };

    private static string AttackName(uint action) => action switch
    {
        ActionId.Spelldriver => "a stack", ActionId.Spellscatter => "a circle", ActionId.Spellwave => "a cone", _ => "an End",
    };

    private static string Compass(Vector2 at)
    {
        string[] names = ["north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west"];
        return names[(int)MathF.Round((MathF.Atan2(at.X, -at.Y) / MathF.Tau + 1) * 8) % 8];
    }

    private static string Names(Pull pull, IEnumerable<uint> ids)
    {
        var names = ids.Select(pull.NameOf).ToList();
        return names.Count < 2 ? string.Concat(names) : $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}";
    }

    private sealed record Spots(Dictionary<uint, Vector2> End, Dictionary<uint, Vector2> Spell, List<uint> Soakers);

    private sealed record Attack(uint Owner, bool IsEnd, ForsakenShape Shape, uint? Aim, Func<Vector2, bool> Hits);

    // Replays one set of towers from where people stood, so moving one player to their own spot shows
    // whether that alone would have saved the victim.
    private sealed class Scene
    {
        public Pull Pull { get; }
        public ForsakenWave Wave { get; }
        public bool Mana { get; init; }
        // Dead, or back up too recently to have been in place.
        public List<uint> Gone { get; }
        public Spots Plain { get; }
        private readonly double endT;
        private readonly bool hasEnds;
        // Logged positions lag, so where the log shows a cone going for someone who looks a little farther
        // away than another, that player gets this much head start.
        private readonly Dictionary<(uint Owner, uint Aim), float> headStart = [];

        public Scene(Pull pull, ForsakenWave wave)
        {
            (Pull, Wave) = (pull, wave);
            Gone = pull.Party.Select(m => m.Id).Where(id => pull.IsDead(id, wave.T) || pull.Deaths.Any(d => d.Victim == id && d.T < wave.T && d.T > wave.T - 12)).ToList();
            var ends = pull.Hits.Where(h => EndHits.Contains(h.Action) && h.T > wave.T - 2 && h.T <= wave.T + 0.5).ToList();
            hasEnds = ends.Count > 0;
            endT = hasEnds ? ends[0].T : wave.T;
            Plain = new(At(endT), At(wave.SpellT), wave.Soakers.ToList());
            AimAsLogged();
        }

        private void AimAsLogged()
        {
            var aims = Pull.Resolves(ActionId.Spellwave, Wave.T, Wave.T + 1.5).Select(g => g.MinBy(h => h.TargetIndex)!.Target).Where(Plain.Spell.ContainsKey).ToList();
            var owners = Plain.Soakers.Where(id => Wave.Shapes[id] == ForsakenShape.Cone && Plain.Spell.ContainsKey(id)).ToList();
            float Gap(uint a, uint b) => a == b ? 1000 : Vector2.Distance(Plain.Spell[a], Plain.Spell[b]);
            if (aims.Count != owners.Count || aims.Count is 0 or > 2) return;
            if (aims.Count == 2 && Gap(owners[0], aims[0]) + Gap(owners[1], aims[1]) > Gap(owners[0], aims[1]) + Gap(owners[1], aims[0])) aims.Reverse();
            foreach (var (owner, aim) in owners.Zip(aims))
            {
                var nearest = Plain.Spell.Keys.Where(id => id != owner).Min(id => Gap(owner, id));
                if (Gap(owner, aim) > nearest) headStart[(owner, aim)] = Gap(owner, aim) - nearest + 0.01f;
            }
        }

        // The circle or End that caught a player near its owner, if that is what made it two.
        public (uint Victim, uint Owner, float Gap, string Attack)? TooCloseTo(uint victim)
        {
            foreach (var attack in Attacks(Plain))
            {
                if (attack.Owner == victim || !attack.IsEnd && attack.Shape != ForsakenShape.Circle) continue;
                var spots = attack.IsEnd ? Plain.End : Plain.Spell;
                if (spots.TryGetValue(victim, out var at) && attack.Hits(at)) return (victim, attack.Owner, Vector2.Distance(at, spots[attack.Owner]), attack.IsEnd ? "the End" : "the circle");
            }
            return null;
        }

        private Dictionary<uint, Vector2> At(double t) => Pull.Party.Where(m => !Pull.IsDead(m.Id, t))
            .Select(m => (m.Id, Sample: Pull.At(m.Id, t))).Where(p => p.Sample != null).ToDictionary(p => p.Id, p => p.Sample!.Value.At);

        public IEnumerable<Death> DeathsBy(double until) => Pull.Deaths.Where(d => d.T > Wave.T && d.T <= until && Pull.Get(d.Victim) != null);

        public List<Hit> HitsOn(uint victim) => Pull.Hits.Where(h => h.Target == victim
            && (SpellHits.Contains(h.Action) && h.T >= Wave.T && h.T < Wave.T + 1.5 || EndHits.Contains(h.Action) && h.T > Wave.T - 2 && h.T <= Wave.T + 0.5)).ToList();

        public float Off(uint id, bool withEnd)
        {
            if (!Wave.Spots.TryGetValue(id, out var spot)) return 0;
            float Gap(Dictionary<uint, Vector2> at) => at.TryGetValue(id, out var p) ? Vector2.Distance(p, spot) : 0;
            return withEnd ? MathF.Max(Gap(Plain.End), Gap(Plain.Spell)) : Gap(Plain.Spell);
        }

        // Logged positions trail behind someone who is still running, so just before the hit counts as well.
        public float OffAround(uint id) => Wave.Spots.TryGetValue(id, out var spot)
            ? new[] { Wave.SpellT, Wave.SpellT - 0.6 }.Max(t => Pull.At(id, t) is { } at ? Vector2.Distance(at.At, spot) : 0) : 0;

        public Spots OnOwnSpot(params uint[] ids)
        {
            var moved = new Spots(new(Plain.End), new(Plain.Spell), [.. Plain.Soakers]);
            foreach (var id in ids)
            {
                if (!Wave.Spots.TryGetValue(id, out var spot)) continue;
                moved.End[id] = moved.Spell[id] = spot;
                moved.Soakers.Remove(id);
                if (Wave.Soaks(id)) moved.Soakers.Add(id);
            }
            return moved;
        }

        // The missing back on their spots, and whoever covered a tower for them back on their own.
        public Spots WithEveryoneBack() => OnOwnSpot([.. Gone, .. Wave.Soakers.Where(id => !Wave.Soaks(id))]);

        private bool Stood(uint id, out Vector2 at) => Plain.End.TryGetValue(id, out at);

        public uint? SwappedWith(uint id)
        {
            if (!Wave.Soaks(id) || !Wave.Spots.TryGetValue(id, out var mine) || !Stood(id, out var at)) return null;
            foreach (var (other, theirs) in Wave.Spots)
                if (other != id && Wave.Soaks(other) && Stood(other, out var otherAt)
                    && Vector2.Distance(at, theirs) < Vector2.Distance(at, mine) / 2 && Vector2.Distance(otherAt, mine) < Vector2.Distance(otherAt, theirs) / 2) return other;
            return null;
        }

        // Of two players in each other's places, the one who has stood there longest.
        public (uint Id, double T)? SettledFirst(uint a, uint b)
        {
            double Since(uint id, uint other)
            {
                var away = Pull.TrackOf(id, Wave.T - 10, Wave.T).LastOrDefault(p => Vector2.Distance(p.At, Wave.Spots[other]) > 4);
                return away == default ? Wave.T - 10 : away.T;
            }
            var (first, second) = (Since(a, b), Since(b, a));
            return Math.Abs(first - second) < 1.5 ? null : first < second ? (a, first) : (b, second);
        }

        public int Count(uint victim, Spots spots) => Attacks(spots).Count(a => (a.IsEnd ? spots.End : spots.Spell).TryGetValue(victim, out var at) && a.Hits(at));

        public IEnumerable<Attack> Attacks(Spots spots)
        {
            if (hasEnds)
                foreach (var (id, at) in spots.End.OrderBy(p => p.Value.LengthSquared()).Take(4))
                    yield return new(id, true, ForsakenShape.None, null, p => Vector2.Distance(p, at) <= SpellRadius);
            foreach (var id in spots.Soakers)
            {
                if (!spots.Spell.TryGetValue(id, out var from)) continue;
                var shape = Wave.Shapes[id];
                if (shape is ForsakenShape.Stack or ForsakenShape.Circle) yield return new(id, false, shape, null, p => Vector2.Distance(p, from) <= SpellRadius);
                if (shape != ForsakenShape.Cone || spots.Spell.Count < 2) continue;
                var aim = spots.Spell.Where(p => p.Key != id).MinBy(p => Vector2.Distance(p.Value, from) - headStart.GetValueOrDefault((id, p.Key)));
                var direction = Vector2.Normalize(aim.Value - from);
                yield return new(id, false, shape, aim.Key, p => p != from && Vector2.Dot(Vector2.Normalize(p - from), direction) >= MathF.Cos(DmuForsakenActions.SpellwaveHalfCone));
            }
        }
    }
}
