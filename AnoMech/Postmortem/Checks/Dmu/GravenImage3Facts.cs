using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.DmuNative.GravenImage3;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

// One Tele-portent as it was dropped. Spot is where the strategy wants it.
internal sealed record ArrowDrop(Member Who, Arrow Direction, double T, Vector2 At, Vector2 Spot, EventObject? Placed)
{
    public float Off => Vector2.Distance(At, Spot);
    // When someone rode it. Rider is null if several could have.
    public double? RiddenAt { get; init; }
    public Member? Rider { get; init; }
    // Vanished against another arrow instead of being ridden or timing out.
    public bool Cancelled { get; init; }
}

// What the log says about the third Graven Image: the counterpart of DmuGravenImage3State.
internal sealed class GravenImage3Facts
{
    // Hearing of the drop to the arrow standing on the floor.
    private const double ArrowAppears = 1.8;
    // An unridden arrow leaves the same way as a ridden one, only later.
    private const double ArrowLasts = 18.4;
    private const uint RiddenState = 256;
    // P1 is over, one way or the other, this long after the Tele-trouncing cast.
    private const double PhaseSeconds = 75;

    public Pull Pull { get; }
    // The spots, corners and groups below are Mana's; without it only what the log shows by itself counts.
    public bool Mana { get; }
    public double Start { get; }
    public IReadOnlyList<ArrowDrop> Arrows { get; }
    public double? TrapAt { get; }
    public double? WillsAt { get; }
    public bool WipedHere { get; }

    private GravenImage3Facts(Pull pull, double start, bool mana)
    {
        Mana = mana;
        Pull = pull;
        Start = start;
        WipedHere = pull.Outcome == Outcome.Wipe && pull.WipeAt is { } wipe && wipe < start + PhaseSeconds;
        TrapAt = pull.HitsOf(ActionId.DoubleTroubleTrapBurst, start, start + 30).FirstOrDefault()?.T;
        WillsAt = pull.Hits.FirstOrDefault(h => h.Action is ActionId.IndulgentWill or ActionId.IdyllicWill && h.T > start && h.T < start + 40)?.T;
        Arrows = ReadArrows();
    }

    public static GravenImage3Facts? Read(Pull pull, bool mana = false)
        => pull.Casts.FirstOrDefault(c => c.Action == ActionId.TeleTrouncing) is { } cast ? new(pull, cast.T, mana) : null;

    public bool Confused(Member member) => WillsAt is { } t && Pull.StatusesOf(member.Id, StatusId.Confused).Any(s => s.Gained > t && s.Gained < t + 2);
    public Vector2? At(Member member, double t) => Pull.At(member.Id, t) is { Age: < 1.5 } s ? s.At : null;
    public bool Alive(Member member, double t) => !Pull.IsDead(member.Id, t);
    public bool DiedWithin(uint member, double t, double seconds) => Pull.Deaths.Any(d => d.Victim == member && d.T >= t && d.T <= t + seconds);

    // Running into the arena's edge is how a party gives a pull up: nobody is credited with those deaths.
    public bool GaveUpAfter(double t)
    {
        var after = Pull.Deaths.Where(d => d.T > t && Pull.Get(d.Victim) != null).OrderBy(d => d.T).ToList();
        return after.Any(d => d.T < after[0].T + 5 && WalkedOut(d));
    }

    // Whether people were already leaving when the trap went off.
    public bool LeavingByTrap => Pull.Deaths.Any(d => d.T > Start && d.T < (TrapAt ?? Start + 21) + 1 && WalkedOut(d))
        || TrapAt is { } t && Pull.Party.Any(m => Alive(m, t) && At(m, t) is { } at && at.Length() > 13f);

    public bool WalkedOutBefore(double t) => Pull.Deaths.Any(d => d.T > Start && d.T < t && WalkedOut(d));

    public bool WalkedOut(Death d) => d.KillerName == "" && Pull.TrackOf(d.Victim, d.T - 3, d.T + 0.5).Any(p => p.At.Length() > 18f);

    // The four arrows of a corner of the box, as the strategy arranges them.
    public IReadOnlyList<ArrowDrop> Corner(Vector2 near) => Arrows.Where(a => SameCorner(a.Spot, near)).ToList();
    public static readonly Vector2[] Corners = [new(-1, -1), new(1, -1), new(1, 1), new(-1, 1)];
    public static bool SameCorner(Vector2 a, Vector2 b) => MathF.Sign(a.X) == MathF.Sign(b.X) && MathF.Sign(a.Y) == MathF.Sign(b.Y);

    // How many of a corner's arrows one confused player rides when each lands them on the next.
    public static int ChainLength(IReadOnlyCollection<(Vector2 At, Arrow Direction)> arrows, Vector2 entrance)
    {
        var left = arrows.ToList();
        var at = entrance;
        var reach = DmuGravenImage3Scenario.ArrowTrigger + 1.8f;
        var ridden = 0;
        while (left.Count > 0)
        {
            var next = left.MinBy(a => Vector2.Distance(a.At, at));
            if (Vector2.Distance(next.At, at) > reach) break;
            left.Remove(next);
            ridden++;
            at = next.At + DmuGravenImage3State.Direction(next.Direction) * DmuGravenImage3Scenario.ArrowTeleport;
            reach = DmuGravenImage3Scenario.ArrowTrigger + 0.2f;
        }
        return ridden;
    }

    private List<ArrowDrop> ReadArrows()
    {
        var hits = Pull.HitsOf(ActionId.TeleTrouncingDrop, Start, Start + 25).ToList();
        var placed = Pull.Objects.Where(o => o.BaseId == EObjId.TelePortent && o.T > Start && o.T < Start + 30).ToList();
        var drops = new List<ArrowDrop>();
        // Close matches first, so a cancelled arrow doesn't claim someone else's.
        foreach (var near in new[] { 4f, 7f })
        foreach (var member in Pull.Party.Where(m => near < 5f || drops.Any(d => d.Who == m && d.Placed == null)))
        {
            var portents = Pull.Statuses.Where(s => s.Target == member.Id && s.Gained > Start && s.Gained < Start + 15 && ArrowOf(s.Status) != null).OrderBy(s => s.Duration).ToList();
            var own = hits.Where(h => h.Target == member.Id).OrderBy(h => h.T).ToList();
            if (portents.Count != 2 || portents[0].Duration == portents[1].Duration) continue;
            var (early, late) = (ArrowOf(portents[0].Status)!.Value, ArrowOf(portents[1].Status)!.Value);
            var pair = early.Turned ? new ArrowPair(late.Arrow, early.Arrow, false) : new ArrowPair(early.Arrow, late.Arrow, true);
            var spots = DmuGravenImage3State.DropSpots(pair);
            // Runners' samples lag, so the arrow itself is the better position.
            var here = new List<(bool Early, Arrow Direction, double T, Vector2 At, EventObject? Placed)>();
            foreach (var (portent, direction) in new[] { (portents[0], early.Arrow), (portents[1], late.Arrow) })
            {
                var due = portent.Gained + portent.Duration;
                if (own.FirstOrDefault(h => Math.Abs(h.T - due) < 1.2) is not { } drop || Pull.At(member.Id, drop.T) is not { } stood) continue;
                var arrow = placed.Where(o => o.T >= drop.T - 0.2 && o.T < drop.T + ArrowAppears && Facing(o.Heading, direction) && Vector2.Distance(o.At, stood.At) < near)
                    .MinBy(o => Vector2.Distance(o.At, stood.At));
                if (arrow != null) placed.Remove(arrow);
                here.Add((portent == portents[0], direction, drop.T, arrow?.At ?? stood.At, arrow));
            }
            // Which of two identical arrows went to which spot makes no difference.
            if (pair.Identical && here.Count == 2 && Vector2.Distance(here[0].At, spots.Late) + Vector2.Distance(here[1].At, spots.Early)
                < Vector2.Distance(here[0].At, spots.Early) + Vector2.Distance(here[1].At, spots.Late)) spots = (spots.Late, spots.Early);
            var kept = drops.Where(d => d.Who == member && d.Placed != null).ToList();
            drops.RemoveAll(d => d.Who == member);
            drops.AddRange(kept);
            drops.AddRange(here.Where(h => kept.All(k => k.T != h.T)).Select(h => new ArrowDrop(member, h.Direction, h.T, h.At, h.Early ? spots.Early : spots.Late, h.Placed)));
        }

        var binds = Pull.Statuses.Where(s => s.Status == StatusId.Bind && s.Gained > Start && s.Gained < Start + 45).OrderBy(s => s.Gained).ToList();
        var logged = Pull.Objects.Any(o => o.BaseId == EObjId.TelePortent);
        // A wipe clears them all at once.
        var reset = Pull.Objects.Where(o => o.BaseId == EObjId.TelePortent).SelectMany(o => o.States.Where(s => s.State == RiddenState && s.T - o.T < ArrowLasts)).GroupBy(s => s.T).Where(g => g.Count() > 4).Select(g => g.Key).ToHashSet();
        for (var i = 0; i < drops.Count; i++)
        {
            var arrow = drops[i];
            if (arrow.Placed is not { } on)
            {
                drops[i] = arrow with { Cancelled = logged };
                continue;
            }
            var spent = on.States.FirstOrDefault(s => s.State == RiddenState);
            if (spent == default) drops[i] = arrow with { Cancelled = on.Removed < arrow.T + 5 };
            else if (spent.T - on.T < ArrowLasts && !reset.Contains(spent.T)) drops[i] = arrow with { RiddenAt = spent.T, Rider = RiderOf(on, spent.T, binds) };
        }
        return drops;
    }

    // Being carried binds the rider for a second.
    private Member? RiderOf(EventObject arrow, double t, List<StatusSpan> binds)
    {
        return Pull.Party.Where(m => Pull.TrackOf(m.Id, t - 1.6, t + 1.2).Any(p => Vector2.Distance(p.At, arrow.At) < 3.2f) && binds.Any(b => b.Target == m.Id && b.Gained < t + 1.5 && (b.Lost ?? 1e9) > t - 1.5))
            .MinBy(m => Pull.TrackOf(m.Id, t - 1.6, t + 0.3).Select(p => Vector2.Distance(p.At, arrow.At)).DefaultIfEmpty(99f).Min());
    }

    private static bool Facing(float heading, Arrow arrow) => MathF.Cos(heading - DmuGravenImage3State.Facing(arrow)) > 0.9f;

    private static (Arrow Arrow, bool Turned)? ArrowOf(uint status)
    {
        for (var i = 0; i < 4; i++)
        {
            if (status == StatusId.TelePortent[i]) return ((Arrow)i, false);
            if (status == StatusId.TelePortentTurned[i]) return ((Arrow)i, true);
        }
        return null;
    }
}
