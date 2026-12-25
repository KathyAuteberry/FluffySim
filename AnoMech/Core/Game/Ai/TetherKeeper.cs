using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game.Ai;

// Whose job a set of passable tethers is, from when they may be stolen until they resolve.
public sealed record TetherDuty(ushort TetherId, float From, float ResolvesAt)
{
    // Read while the duty runs; empty until the strat knows.
    public required Func<IReadOnlyList<PartyRole>> Holders { get; init; }

    // Where a holder belongs right now, tether in hand.
    public required Func<PartyRole, SimTether, Vector2> Spot { get; init; }

    // From here on a tether nobody responsible has picked up counts as lost too; before, the strat's own grab is still under way.
    public required float GrabbedBy { get; init; }

    // Whether the tether can still go off at a spot a step beside the holder's own.
    public Func<SimTether, Vector2, bool> StillWorksAt { get; init; } = (_, _) => true;
}

// Bots take back a tether somebody else walked into: they notice it after a human reaction, step
// between its source and whoever has it, and carry it to their own spot. They only try when they
// can be back before it resolves, and never against a player whose job the tether is.
public sealed class TetherKeeper(SimWorld world, TetherDuty duty)
{
    private const float PollSeconds = 0.1f;
    private const float StepInFrontOf = 1.5f;
    private const float ClosestToSource = 2f;
    private const float PassingRoom = 1f;
    private const float LongestSidestep = 4.5f;
    private const float TimeToSpare = 0.4f;
    private const float AtSpot = 0.3f;
    private const float AlongTheSameLine = 0.2f;

    private enum Phase { Idle, Noticing, TakingBack, Returning, GivenUp, MakingRoom }

    private sealed class Seat
    {
        public Phase Phase;
        public float ActsAt;
        public SimTether? Own;
        public bool Sprints;
    }

    private readonly Dictionary<PartyRole, Seat> seats = [];

    internal void Start(string file, int line) => world.Events.Add(duty.From - world.Events.Elapsed, () => Poll(file, line), file, line);

    // While true the strat's own orders for this bot wait; the keeper walks it to its current spot afterwards.
    public bool Handles(PartyRole role)
        => world.Events.Elapsed < duty.ResolvesAt && seats.TryGetValue(role, out var seat)
           && (seat.Phase != Phase.Idle || world.Party.Get(role) is { } bot && world.Party.IsBotDriven(bot) && seat.Own is { } own && StolenByAPlayer(own));

    private IReadOnlyList<SimTether> Tethers() => world.Children.OfType<SimTether>()
        .Where(t => t.IsActive && t.TetherId == duty.TetherId && t is { Holder: not null, Anchor: not null }).ToList();

    private bool InWrongHands(SimTether tether)
        => tether is { IsActive: true, Holder: ISimPartyMember holder } && tether.Holder.IsAlive() && !duty.Holders().Contains(holder.Role);

    private bool StolenByAPlayer(SimTether tether) => InWrongHands(tether) && !world.Party.IsBotDriven(tether.Holder!);

    private void Poll(string file, int line)
    {
        var now = world.Events.Elapsed;
        if (now >= duty.ResolvesAt) return;
        var tethers = Tethers();
        foreach (var role in duty.Holders())
            if (world.Party.Get(role) is { } bot && bot.IsAlive() && world.Party.IsBotDriven(bot))
                Watch(role, bot, tethers, now);
            else
                seats.Remove(role);
        world.Events.Add(PollSeconds, () => Poll(file, line), file, line);
    }

    private void Watch(PartyRole role, SimCharacter bot, IReadOnlyList<SimTether> tethers, float now)
    {
        if (!seats.TryGetValue(role, out var seat)) seats[role] = seat = new Seat();
        if (tethers.FirstOrDefault(t => ReferenceEquals(t.Holder, bot)) is { } held)
        {
            seat.Own = held;
            if (seat.Phase == Phase.TakingBack) DiagnosticLog.Info($"[TetherKeeper] {role} took the tether back.");
            if (seat.Phase == Phase.Idle && MayLoseItNext(bot, held, tethers))
            {
                seat.ActsAt = now + world.BotMovement.RollReaction(bot, BotReaction.Read);
                seat.Phase = Phase.MakingRoom;
            }
            if (seat.Phase != Phase.Idle && (seat.Phase != Phase.MakingRoom || now >= seat.ActsAt)) Return(role, seat, bot, held, now);
            return;
        }

        if (LostTether(role, seat, bot, tethers, now) is not { } lost)
        {
            if (seat.Phase != Phase.Idle && seat.Own is { } last) Walk(seat, bot, duty.Spot(role, last));
            seat.Phase = Phase.Idle;
            return;
        }
        if (seat.Phase is Phase.Idle or Phase.Returning or Phase.MakingRoom)
        {
            seat.ActsAt = now + world.BotMovement.RollReaction(bot, BotReaction.Read);
            seat.Phase = Phase.Noticing;
            DiagnosticLog.Info($"[TetherKeeper] {role} lost the tether to {(lost.Holder as ISimPartyMember)?.Role}, reacting in {seat.ActsAt - now:F2}s.");
        }
        seat.Own ??= lost;
        if (seat.Phase == Phase.Noticing && now < seat.ActsAt) return;
        if (seat.Phase == Phase.GivenUp || !CanBeBackInTime(role, seat, bot, lost, tethers, now))
        {
            if (seat.Phase != Phase.GivenUp) DiagnosticLog.Info($"[TetherKeeper] {role} leaves the tether: too late to take it back with {duty.ResolvesAt - now:F1}s left.");
            seat.Phase = Phase.GivenUp;
            Walk(seat, bot, duty.Spot(role, lost));
            return;
        }
        seat.Phase = Phase.TakingBack;
        Walk(seat, bot, InFrontOf(lost, Flat(bot.Position)));
    }

    // While somebody else's is stolen and the thief stands on this one's line too: they'd get it the moment they lose the first.
    private bool MayLoseItNext(SimCharacter bot, SimTether held, IReadOnlyList<SimTether> tethers)
        => tethers.Any(t => !ReferenceEquals(t, held) && StolenByAPlayer(t) && !LeavesRoom(Flat(held.Anchor!.Position), Flat(bot.Position), Flat(t.Holder!.Position)));

    // Its own one first; two bots never go for the same tether.
    private SimTether? LostTether(PartyRole role, Seat seat, SimCharacter bot, IReadOnlyList<SimTether> tethers, float now)
    {
        var late = now >= duty.GrabbedBy;
        bool Claimed(SimTether t) => seats.Any(s => s.Key != role && s.Value.Phase is Phase.Noticing or Phase.TakingBack or Phase.GivenUp && ReferenceEquals(s.Value.Own, t));
        if (seat.Own is { } own && tethers.Contains(own) && (late ? InWrongHands(own) : StolenByAPlayer(own)) && !Claimed(own)) return own;
        var other = tethers.Where(t => (late ? InWrongHands(t) : seat.Own is not null && StolenByAPlayer(t)) && !Claimed(t))
            .OrderBy(t => Vector2.Distance(Flat(bot.Position), Flat(t.Holder!.Position))).FirstOrDefault();
        if (other is not null) seat.Own = other;
        return other;
    }

    private bool CanBeBackInTime(PartyRole role, Seat seat, SimCharacter bot, SimTether lost, IReadOnlyList<SimTether> tethers, float now)
    {
        var from = Flat(bot.Position);
        var grab = InFrontOf(lost, from);
        if (tethers.Any(t => !ReferenceEquals(t, lost) && Crosses(from, grab, Flat(t.Anchor!.Position), Flat(t.Holder!.Position)))) return false;
        var walk = Vector2.Distance(from, grab) + Vector2.Distance(grab, duty.Spot(role, lost));
        var left = duty.ResolvesAt - now - TimeToSpare;
        MakeHaste(seat, bot, walk, left);
        return walk <= left * Speed(seat);
    }

    private static void MakeHaste(Seat seat, SimCharacter bot, float walk, float left)
    {
        if (seat.Sprints || walk <= left * AiManager.RunSpeed || walk > left * AiManager.SprintSpeed) return;
        seat.Sprints = true;
        (bot as ISimPartyMember)?.UseSprint(walk / AiManager.SprintSpeed + 1f);
    }

    private static Vector2 InFrontOf(SimTether tether, Vector2 from)
    {
        var anchor = Flat(tether.Anchor!.Position);
        var line = Flat(tether.Holder!.Position) - anchor;
        var length = line.Length();
        if (length < 0.01f) return anchor;
        var along = line / length;
        var farthest = MathF.Max(length - StepInFrontOf, length / 2f);
        return anchor + along * Math.Clamp(Vector2.Dot(from - anchor, along), MathF.Min(ClosestToSource, farthest), farthest);
    }

    // A crossing right at the grab is the same line, not another tether in the way.
    private static bool Crosses(Vector2 from, Vector2 to, Vector2 a, Vector2 b)
    {
        static float Cross(Vector2 u, Vector2 v) => u.X * v.Y - u.Y * v.X;
        var (walk, beam) = (to - from, b - a);
        var denominator = Cross(walk, beam);
        if (MathF.Abs(denominator) < AlongTheSameLine * walk.Length() * beam.Length() + 1e-4f) return false;
        var (s, t) = (Cross(a - from, beam) / denominator, Cross(a - from, walk) / denominator);
        return s is >= 0f and <= 1f && t is >= 0f and <= 1f && (1f - s) * walk.Length() > PassingRoom;
    }

    // Back past the player without handing them the tether again: sideways first while they are still
    // on its line, then out, a step beside the usual spot if they stay on that one's line.
    private void Return(PartyRole role, Seat seat, SimCharacter bot, SimTether held, float now)
    {
        seat.Phase = Phase.Returning;
        var anchor = Flat(held.Anchor!.Position);
        var me = Flat(bot.Position);
        var own = duty.Spot(role, held);
        var players = world.Party.ActiveMembers().Where(m => !ReferenceEquals(m, bot) && !world.Party.IsBotDriven(m)).Select(m => Flat(m.Position)).ToList();
        var clear = Sidesteps(anchor, own, me).Where(s => s == own || duty.StillWorksAt(held, s))
            .Where(s => players.All(p => LeavesRoom(anchor, s, p))).Cast<Vector2?>().FirstOrDefault();
        if (clear is not { } spot || WayPast(players, anchor, me, spot) is not { } next)
        {
            var lastMoment = now + Vector2.Distance(me, own) / Speed(seat) + TimeToSpare >= duty.ResolvesAt;
            Walk(seat, bot, lastMoment ? own : InFrontOfPlayers(players, anchor, me));
            return;
        }
        MakeHaste(seat, bot, Vector2.Distance(me, next) + Vector2.Distance(next, spot), duty.ResolvesAt - now - TimeToSpare);
        Walk(seat, bot, next);
        if (spot == own && Vector2.Distance(me, own) < AtSpot) seat.Phase = Phase.Idle;
    }

    private static Vector2 InFrontOfPlayers(IReadOnlyList<Vector2> players, Vector2 anchor, Vector2 me)
    {
        var outward = Outward(anchor, me);
        var reach = players.Where(p => !LeavesRoom(anchor, anchor + outward * 100f, p)).Select(p => Vector2.Distance(p, anchor) - StepInFrontOf)
            .Append(Vector2.Distance(me, anchor)).Min();
        return anchor + outward * MathF.Max(MathF.Min(ClosestToSource, Vector2.Distance(me, anchor)), reach);
    }

    // The first leg of the shortest way there on which the tether, coming along, sweeps over no player:
    // it can pass them on the source's side, where it ends short of them, or the other way round.
    private static Vector2? WayPast(IReadOnlyList<Vector2> players, Vector2 anchor, Vector2 me, Vector2 spot)
    {
        if (SweepsClear(players, anchor, me, spot)) return spot;
        var bearings = Enumerable.Range(0, 8).Select(i => MathF.SinCos(i * MathF.PI / 4f)).Select(d => new Vector2(d.Sin, d.Cos)).Append(Outward(anchor, me)).Append(Outward(anchor, spot));
        return bearings.SelectMany(b => new[] { ClosestToSource, 4f, 7f, 10f, 14f, Vector2.Distance(me, anchor) }.Select(r => anchor + b * r))
            .Where(via => Vector2.Distance(me, via) > AtSpot && SweepsClear(players, anchor, me, via) && SweepsClear(players, anchor, via, spot))
            .OrderBy(via => Vector2.Distance(me, via) + Vector2.Distance(via, spot)).Cast<Vector2?>().FirstOrDefault();
    }

    // Starting on a player's line can't be helped, so the first steps only have to lead off it.
    private static bool SweepsClear(IReadOnlyList<Vector2> players, Vector2 anchor, Vector2 from, Vector2 to)
    {
        var steps = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(from, to) / 0.4f));
        return players.All(p => Enumerable.Range(1, steps).Select(i => Vector2.Lerp(from, to, (float)i / steps))
            .All(at => LeavesRoom(anchor, at, p, MathF.Min(PassingRoom * 0.8f, 0.4f + Vector2.Distance(from, at)))));
    }

    private static IEnumerable<Vector2> Sidesteps(Vector2 anchor, Vector2 own, Vector2 me)
    {
        yield return own;
        var line = own - anchor;
        if (line.Length() < 0.01f) yield break;
        var nearSide = line.X * (me - anchor).Y - line.Y * (me - anchor).X < 0f ? -1f : 1f;
        for (var step = 0.5f; step <= LongestSidestep; step += 0.5f)
        foreach (var side in new[] { nearSide, -nearSide })
        {
            var (sin, cos) = MathF.SinCos(side * step / line.Length());
            yield return anchor + new Vector2(line.X * cos - line.Y * sin, line.X * sin + line.Y * cos);
        }
    }

    private static bool LeavesRoom(Vector2 anchor, Vector2 end, Vector2 player, float room = PassingRoom)
    {
        var line = end - anchor;
        var share = line.LengthSquared() < 0.01f ? 0f : Math.Clamp(Vector2.Dot(player - anchor, line) / line.LengthSquared(), 0f, 1f);
        return Vector2.Distance(player, anchor + line * share) >= room;
    }

    private static Vector2 Outward(Vector2 anchor, Vector2 to)
        => Vector2.Distance(anchor, to) < 0.01f ? Vector2.UnitY : Vector2.Normalize(to - anchor);

    private static float Speed(Seat seat) => seat.Sprints ? AiManager.SprintSpeed : AiManager.RunSpeed;

    private void Walk(Seat seat, SimCharacter bot, Vector2 to) => world.BotMovement.Move(bot, new Vector3(to.X, 0f, to.Y), speed: Speed(seat));

    private static Vector2 Flat(Vector3 p) => new(p.X, p.Z);
}
