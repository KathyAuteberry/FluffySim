using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game.Ai;

public enum BotDifficulty { Easy, Hard }

public sealed class BotMovement(SimWorld world)
{
    private readonly Dictionary<SimCharacter, int> versions = [];
    private readonly Dictionary<SimCharacter, float> reactingUntil = [];
    public int DelayedMoves { get; private set; }
    public IReadOnlyList<BotDeparture> Departures => departures;
    private readonly List<BotDeparture> departures = [];
    public static float DepartureDelay(float distance, float speed, float available)
        => MathF.Max(0, available - distance / speed - .45f);

    public void Move(SimCharacter? member, Vector3 destination, float? arriveBy = null, float speed = 6, float? facing = null, float? leaveBy = null, BotReaction reaction = default)
    {
        if (member == null) return;
        var version = versions.GetValueOrDefault(member) + 1;
        versions[member] = version;
        var delay = world.BotDifficulty == BotDifficulty.Hard && arriveBy is { } deadline && world.Party.IsBotDriven(member) && world.Obstacles.All.Count == 0
            ? DepartureDelay(Vector3.Distance(member.Position, destination), speed, deadline - world.Events.Elapsed) : 0;
        if (reaction != BotReaction.None)
        {
            var wait = RollReaction(member, reaction);
            if (arriveBy is { } due) wait = MathF.Min(wait, MathF.Max(0, due - world.Events.Elapsed - Vector3.Distance(member.Position, destination) / speed - .25f));
            delay = MathF.Max(delay, StillReacting(member, wait));
        }
        if (member.MoveDestination is not null || member.ActionsLocked) delay = 0;
        if (leaveBy is { } latest) delay = MathF.Min(delay, MathF.Max(0, latest - world.Events.Elapsed));
        if (Vector3.Distance(member.Position, destination) < .01f) delay = 0;
        if (reaction != BotReaction.None) reactingUntil[member] = world.Events.Elapsed + delay;
        departures.Add(new(world.Events.Elapsed, world.Events.Elapsed + delay, Vector3.Distance(member.Position, destination), speed, arriveBy, member, member.Position, destination) { WasStanding = member.MoveDestination is null });
        if (delay <= 0) { member.MoveTo(destination, speed, facing); return; }
        ++DelayedMoves;
        if (member is SimPlayer) world.Guidance?.Moved(destination);
        Later(delay, () =>
        {
            if (member.IsActive && member.IsAlive() && versions.GetValueOrDefault(member) == version) member.MoveTo(destination, speed, facing);
        });
    }

    // Learn Mode names a step after the order it was given in, so a walk that starts later has to carry that order along.
    public void Later(float delay, Action walk)
    {
        var order = world.Guidance?.CurrentOrder;
        world.Events.Add(delay, () =>
        {
            using var learn = order is { } given ? world.Guidance?.Order(given.Label, given.Deadline) : null;
            walk();
        });
    }

    // Rolled for every seat, so the same seed gives the bots the same rolls whoever the human plays.
    public float RollReaction(SimCharacter? member, BotReaction reaction)
    {
        var roll = world.Stream("ai-reaction").NextSingle();
        return member is not null && world.Party.IsBotDriven(member) ? reaction.At(world.BotDifficulty, roll) : 0f;
    }

    // For a strat that walks its own route: how long the bot waits before the first step, nothing if it is already moving.
    public float React(SimCharacter member, BotReaction reaction)
    {
        var wait = RollReaction(member, reaction);
        if (member.MoveDestination is not null) wait = 0f;
        var now = world.Events.Elapsed;
        if (world.Party.IsBotDriven(member))
            departures.Add(new(now, now + wait, 0f, 0f, null, member, member.Position, member.Position) { WasStanding = member.MoveDestination is null });
        return wait;
    }

    // `slack` is how long the bot can wait and still arrive: it leaves a little before that, but not before it has reacted.
    public float LeaveInTime(SimCharacter member, float slack, BotReaction reaction)
    {
        var reacted = MathF.Min(slack, RollReaction(member, reaction));
        var leave = MathF.Max(reacted, slack - RollReaction(member, BotReaction.EarlyDeparture));
        if (!world.Party.IsBotDriven(member)) return slack;
        var now = world.Events.Elapsed;
        departures.Add(new(now, now + leave, 0f, 0f, now + slack, member, member.Position, member.Position) { WasStanding = member.MoveDestination is null });
        return leave;
    }

    private float StillReacting(SimCharacter member, float wait) =>
        reactingUntil.TryGetValue(member, out var until) && until > world.Events.Elapsed ? MathF.Min(wait, until - world.Events.Elapsed) : wait;

    // A newer order replaces one the bot is still reacting to without starting its reaction over; a bot on the move turns at once.
    internal void Depart(SimCharacter member, Vector3 destination, float delay, float speed, float? deadline, Action walk)
    {
        var now = world.Events.Elapsed;
        var version = versions.GetValueOrDefault(member) + 1;
        versions[member] = version;
        delay = member.MoveDestination is not null ? 0f : StillReacting(member, delay);
        reactingUntil[member] = now + delay;
        departures.Add(new(now, now + delay, Vector3.Distance(member.Position, destination), speed, deadline, member, member.Position, destination) { WasStanding = member.MoveDestination is null });
        if (delay <= 0f) { walk(); return; }
        world.Events.Add(delay, () =>
        {
            if (member.IsActive && member.IsAlive() && versions.GetValueOrDefault(member) == version) walk();
        });
    }

    public void Clear() { versions.Clear(); reactingUntil.Clear(); departures.Clear(); DelayedMoves = 0; }
}

public readonly record struct BotDeparture(float RequestedAt, float DepartAt, float Distance, float Speed, float? Deadline, SimCharacter Member, Vector3 From, Vector3 Destination)
{
    public bool WasStanding { get; init; }
}
