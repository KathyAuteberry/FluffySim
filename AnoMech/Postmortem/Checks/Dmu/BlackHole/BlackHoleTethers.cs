using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Native.Interfaces;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Postmortem.Checks.Dmu.BlackHole;

// A place in the tether order: the three First in Line are Attack 1-3, Second Bind 1-3, Third Ignore 1-2.
internal enum Slot { Attack1, Attack2, Attack3, Bind1, Bind2, Bind3, Ignore1, Ignore2 }

// Who should hold which black hole at every Nothingness, and who did. The order is Mana's, so for any other party
// nobody has a place in it.
internal sealed class BlackHoleTethers
{
    // Seconds from the Black Hole cast. A slot either opens a set with a hole of its own, keeps its hole from
    // the shot before, or takes one over from the slot named beside it.
    private static readonly (double At, bool NewHoles, (Slot Slot, Slot From)[] Holders)[] Plan =
    [
        (10.1, true, [(Slot.Attack1, Slot.Attack1)]),
        (17.2, true, [(Slot.Attack1, Slot.Attack1), (Slot.Attack2, Slot.Attack2)]),
        (40.6, true, [(Slot.Attack1, Slot.Attack1), (Slot.Attack2, Slot.Attack2), (Slot.Attack3, Slot.Attack3)]),
        (45.7, false, [(Slot.Bind1, Slot.Attack1), (Slot.Attack2, Slot.Attack2), (Slot.Attack3, Slot.Attack3)]),
        (50.8, false, [(Slot.Bind1, Slot.Bind1), (Slot.Bind2, Slot.Attack2), (Slot.Attack3, Slot.Attack3)]),
        (74.9, true, [(Slot.Bind1, Slot.Bind1), (Slot.Bind2, Slot.Bind2), (Slot.Bind3, Slot.Bind3)]),
        (80.0, false, [(Slot.Ignore1, Slot.Bind1), (Slot.Bind2, Slot.Bind2), (Slot.Bind3, Slot.Bind3)]),
        (85.1, false, [(Slot.Ignore1, Slot.Ignore1), (Slot.Ignore2, Slot.Bind2), (Slot.Bind3, Slot.Bind3)]),
        (108.4, true, [(Slot.Ignore1, Slot.Ignore1), (Slot.Ignore2, Slot.Ignore2)]),
        (115.5, true, [(Slot.Ignore2, Slot.Ignore2)]),
    ];

    private const float StackRadius = 5f;
    // Players who hand over cleanly take the tether two to three seconds before the shot.
    private const double LateTake = 1.3;

    internal sealed record Shot(int Index, double T, IReadOnlyList<Beam> Beams);
    internal sealed record Beam(uint Hole, Vector2? At, uint? Holder, double HeldSince, IReadOnlyList<Hit> Hits)
    {
        public Slot? Owner { get; set; }
        public Slot? From { get; set; }
    }

    internal sealed record Blame(double T, string Summary, string Detail, IReadOnlyList<Member> AtFault, Confidence Confidence, IReadOnlyList<Evidence> Evidence);

    private readonly Pull pull;
    private readonly Dictionary<Slot, Member> players = [];
    private readonly Dictionary<Slot, Member> wrongSigns = [];
    private readonly HashSet<Slot> guessed = [];

    public double? Start { get; }
    public IReadOnlyList<Shot> Shots { get; }

    public BlackHoleTethers(PullContext ctx)
    {
        pull = ctx.Pull;
        Start = pull.Casts.FirstOrDefault(c => c.Action == ActionId.BlackHole)?.T;
        Shots = Start is { } start ? ReadShots(start) : [];
        if (!ctx.Mana) return;
        SeatSlots();
        AssignHoles();
    }

    public Member? Player(Slot slot) => players.GetValueOrDefault(slot);
    public Slot? SlotOf(uint member) => players.Where(p => p.Value.Id == member).Select(p => (Slot?)p.Key).FirstOrDefault();

    public static string Name(Slot slot) => slot switch
    {
        <= Slot.Attack3 => $"Attack {slot - Slot.Attack1 + 1}",
        <= Slot.Bind3 => $"Bind {slot - Slot.Bind1 + 1}",
        _ => $"Ignore {slot - Slot.Ignore1 + 1}",
    };

    public static string Side(Vector2? at) => at is not { } p ? "" : Math.Abs(p.X) > Math.Abs(p.Y) ? p.X > 0 ? "east " : "west " : p.Y > 0 ? "south " : "north ";

    public bool Planned(int shot, uint member) => SlotOf(member) is { } slot && Plan[shot].Holders.Any(h => h.Slot == slot);

    private IReadOnlyList<Shot> ReadShots(double start)
    {
        var shots = new List<Shot>();
        for (var i = 0; i < Plan.Length; i++)
        {
            var due = start + Plan[i].At;
            var beams = pull.Resolves(ActionId.Nothingness, due - 1, due + 1).ToList();
            if (beams.Count == 0) break;
            var t = beams.Min(b => b.First().T);
            shots.Add(new(i, t, beams.Select(b => Read(b.Key.Source, t, b.ToList())).ToList()));
        }
        return shots;
    }

    private Beam Read(uint hole, double t, List<Hit> hits)
    {
        // A tether that moves in the instant of the shot is already the next set's or the next player's.
        var last = pull.Tethers.LastOrDefault(x => x.Id == TetherId.GrabbyTether && x.Source == hole && x.T <= t - 0.02);
        return new(hole, pull.At(hole, t)?.At, last?.Target, last?.T ?? t, hits.Where(h => pull.Get(h.Target) != null).ToList());
    }

    private void SeatSlots()
    {
        if (Start is not { } start) return;
        foreach (var (line, first, sign, count) in new[]
                 {
                     (StatusId.FirstInLine, Slot.Attack1, Sign.Attack1, 3),
                     (StatusId.SecondInLine, Slot.Bind1, Sign.Bind1, 3),
                     (StatusId.ThirdInLine, Slot.Ignore1, Sign.Ignore1, 2),
                 })
        {
            var members = pull.Party.Where(m => pull.Statuses.Any(s => s.Target == m.Id && s.Status == line)).ToList();
            var open = new List<Slot>();
            for (var i = 0; i < count; i++)
            {
                // Signs keep going up until the set they matter for.
                var wearer = pull.SignHolder((uint)sign + (uint)i, start + 40) is { } id ? pull.Get(id) : null;
                if (wearer != null && members.Remove(wearer)) players[first + i] = wearer;
                else
                {
                    open.Add(first + i);
                    if (wearer != null) wrongSigns[first + i] = wearer;
                }
            }
            // Without signs, the order they took their first tethers in is the best guess.
            var firstHeld = members.Select(m => (Member: m, Shot: Shots.FirstOrDefault(s => s.Beams.Any(b => b.Holder == m.Id))?.Index ?? int.MaxValue)).OrderBy(x => x.Shot).ToList();
            if (firstHeld.Count != open.Count || firstHeld.DistinctBy(x => x.Shot).Count() != open.Count) continue;
            for (var i = 0; i < open.Count; i++)
            {
                players[open[i]] = firstHeld[i].Member;
                guessed.Add(open[i]);
            }
        }
    }

    private void AssignHoles()
    {
        foreach (var shot in Shots)
        {
            var (_, newHoles, holders) = Plan[shot.Index];
            if (!newHoles)
            {
                var before = Shots[shot.Index - 1].Beams;
                foreach (var beam in shot.Beams)
                    if (before.FirstOrDefault(b => b.Hole == beam.Hole)?.Owner is { } owner && holders.Where(h => h.From == owner).ToList() is [var next])
                        (beam.Owner, beam.From) = (next.Slot, next.From);
                continue;
            }
            // In a new set any split among the right players is fine, so whoever holds a hole owns it.
            var left = holders.Select(h => h.Slot).ToList();
            foreach (var beam in shot.Beams)
                if (beam.Holder is { } id && SlotOf(id) is { } slot && left.Remove(slot)) beam.Owner = beam.From = slot;
            if (shot.Beams.Where(b => b.Owner == null).ToList() is [var only] && left.Count == 1) only.Owner = only.From = left[0];
        }
    }

    // The clockwise-from-Kefka order the second set is read in. He faces the middle from the side that counts as north.
    private bool? InKefkaOrder(Shot opening)
    {
        if (opening.Index != 2 || Start is not { } start || opening.Beams.Any(b => b.Owner == null || b.At == null)) return null;
        if (pull.Casts.LastOrDefault(c => c.Action is ActionId.SlapHappy_Left or ActionId.SlapHappy_Right && c.T > start && c.T < opening.T) is not { } slap) return null;
        var north = slap.Heading + MathF.PI;
        float Clockwise(Vector2 p)
        {
            var angle = (north - MathF.Atan2(p.X, p.Y)) % MathF.Tau;
            if (angle < -0.1f) angle += MathF.Tau;
            return angle > MathF.Tau - 0.1f ? 0 : angle;
        }
        var order = opening.Beams.OrderBy(b => Clockwise(b.At!.Value)).Select(b => b.Owner!.Value).ToList();
        return order.SequenceEqual(order.OrderBy(s => s));
    }

    // Why a player took a Nothingness that wasn't theirs. Null when the log can't say.
    public Blame? WhyHit(Shot shot, uint victimId)
    {
        if (Planned(shot.Index, victimId) || pull.Get(victimId) is not { } victim) return null;
        if (shot.Beams.FirstOrDefault(b => b.Hits.Any(h => h.Target == victimId)) is not { Owner: { } owner } beam) return null;
        if (Player(owner) is not { } due || pull.IsDead(due.Id, shot.T)) return null;
        var side = Side(beam.At);
        var held = beam.Holder is { } h ? pull.Get(h) : null;

        if (held == due)
        {
            var lead = shot.T - beam.HeldSince;
            if (beam.From is { } from && from != owner && Player(from) == victim && lead < LateTake)
                return new(beam.HeldSince, $"{due.Name} took {victim.Name}'s tether too late for {victim.Name} to get out of the beam",
                    $"{due.Name} ({Name(owner)}) had to take over from {victim.Name} ({Name(from)}) with a couple of seconds to spare.", [due], Confidence.Likely,
                    [new(beam.HeldSince, FormattableString.Invariant($"{due.Name} got the {side}tether {lead:F1}s before Nothingness."))]);
            var stack = beam.Hits.Count(x => x.Target != due.Id && !Planned(shot.Index, x.Target) && InMiddle(x.Target, shot.T));
            if (stack >= 2 && InMiddle(victimId, shot.T))
                return new(shot.T, $"{due.Name} left the {side}black hole's beam running through the group in the middle",
                    $"{Name(owner)} has to pull the tether far enough round that Nothingness misses the middle.", [due], Confidence.Likely, [Struck(shot, beam)]);
            return new(shot.T, $"{victim.Name} stood in the beam {due.Name} was holding",
                $"Only {Name(owner)} should be hit by the {side}black hole.", [victim], Confidence.Likely, [Struck(shot, beam)]);
        }

        if (wrongSigns.TryGetValue(owner, out var wearer))
            return new(shot.T, $"{wearer.Name} was marked {Name(owner)} but wasn't in that line, so nobody took {due.Name}'s tether",
                $"{due.Name} should have been {Name(owner)} and held the {side}tether.", [wearer], Confidence.Likely, [Struck(shot, beam)]);

        // A missed hand-over: the player due either pulled another tether or none.
        var other = shot.Beams.FirstOrDefault(b => b.Hole != beam.Hole && b.Holder == due.Id);
        var evidence = new List<Evidence>();
        if (beam.From is { } giver && giver != owner && held == victim && Player(giver) == victim)
        {
            evidence.Add(new(shot.T - 1, $"{victim.Name} ({Name(giver)}) still held the {side}tether, waiting for {due.Name} ({Name(owner)})."));
            if (other?.Owner is { } wrong && Player(wrong) is { } robbed)
            {
                evidence.Add(new(other.HeldSince, $"{due.Name} took the {Side(other.At)}tether, which {robbed.Name} ({Name(wrong)}) was meant to keep."));
                AddLeftOver(evidence, shot, beam);
                // If the Attack players themselves stood in the wrong order, the hole the taker went to was the right one to read.
                if (Shots.LastOrDefault(s => s.Index < shot.Index && Plan[s.Index].NewHoles) is { } opening && InKefkaOrder(opening) == false)
                    return new(other.HeldSince, $"{due.Name} took over from {robbed.Name} instead of {victim.Name}, who stood in each other's order",
                        $"Counted clockwise from Kefka, the Attack players were not in order, so it wasn't clear which tether {Name(owner)} had to take.",
                        [due, victim, robbed], Confidence.Likely, evidence);
                return new(other.HeldSince, $"{due.Name} ({Name(owner)}) took {Name(wrong)}'s tether instead of {Name(giver)}'s",
                    $"{due.Name} had to take over the {side}tether from {victim.Name}, but took the {Side(other.At)}one from {robbed.Name}. {victim.Name} was left holding it for another Nothingness.",
                    [due], new[] { owner, giver, wrong }.Any(guessed.Contains) ? Confidence.Likely : Confidence.Certain, evidence);
            }
            AddLeftOver(evidence, shot, beam);
            return new(shot.T, $"{due.Name} ({Name(owner)}) never took over {victim.Name}'s tether",
                $"{victim.Name} ({Name(giver)}) was done with the {side}tether and had to be relieved before this Nothingness.", [due], Confidence.Likely, evidence);
        }

        return new(shot.T, other != null ? $"{due.Name} ({Name(owner)}) held the {Side(other.At)}tether, so nobody pulled the {side}one away" : $"{due.Name} ({Name(owner)}) didn't have the {side}tether, so its beam hit others",
            $"{Name(owner)} had to hold the {side}tether for this Nothingness.", [due], Confidence.Likely, [Struck(shot, beam)]);
    }

    private bool InMiddle(uint member, double t) => pull.At(member, t) is { } s && s.At.Length() < StackRadius;

    private Evidence Struck(Shot shot, Beam beam) => new(shot.T, $"The {Side(beam.At)}Nothingness hit {string.Join(", ", beam.Hits.Select(h => pull.NameOf(h.Target)))}.");

    // With the hand-over missed, the same hole usually has nobody at the next shot either.
    private void AddLeftOver(List<Evidence> evidence, Shot shot, Beam beam)
    {
        if (Shots.FirstOrDefault(s => s.Index == shot.Index + 1) is not { } next || Plan[next.Index].NewHoles) return;
        if (next.Beams.FirstOrDefault(b => b.Hole == beam.Hole) is { } again && again.Hits.Count >= 3) evidence.Add(Struck(next, again));
    }
}
