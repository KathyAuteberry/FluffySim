using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.UserActions;

namespace AnoMech.Core.Game.Ai;

// Drives slot-ordered party movement from a scenario's position functions.
// Owns jitter, run speed, and event scheduling. Position functions return an
// AiMove whose entries are scenario-local XZ coords — same space MoveTo
// consumes, so AiManager forwards them as-is. Eye-spawn flip and slot
// reordering are handled inside the AiMove before it reaches here.
public sealed class AiManager
{
    // Measured in-game.
    public const float RunSpeed = 6.5f;
    public const float SprintSpeed = 8.3f;
    private const float DefaultJitter = 0.3f;
    // Move's deadline math leaves zero margin, and a move needing speed within a hair of RunSpeed
    // arrives short. Only ever makes arrival earlier.
    private const float MoveDeadlineSafetyMargin = 0.25f;

    private readonly SimWorld world;
    private readonly BotReaction defaultReaction;
    private readonly List<TetherKeeper> keepers = [];

    public AiManager(SimWorld world, BotReaction reaction = default)
    {
        this.world = world;
        defaultReaction = reaction;
    }

    /// <summary>Schedule bots movement</summary> 
    /// <param name="arrivalTime">If not empty, this is expected arrival time for bots. They will sprint if there is not enough time to walk, and they will leave as late as possible otherwise</param>
    /// <param name="sprint">Ignored if arrivalTime is set. Sprint towards target instead of walking</param>
    /// <param name="deadline">When the player must be there, for Learn Mode; arrivalTime or hardArrivalTime stand in for it</param>
    /// <param name="previewAt">Learn Mode only: when to show the player this step ahead of its order. positions runs then too, so it must not depend on state that changes in between</param>
    /// <param name="facing">Rotation the bots turn to on arrival</param>
    /// <param name="reaction">How long the bots take to react, instead of the manager's own; cut short where deadline would be missed</param>
    public void Move(float time, Func<IAiMove> positions, float jitter = DefaultJitter, float? arrivalTime = null, bool sprint = false, float? hardArrivalTime = null,
        float? deadline = null, float? previewAt = null, float? facing = null, BotReaction? reaction = null, [CallerArgumentExpression(nameof(positions))] string order = "",
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        var label = GuidanceText.Label(order);
        var due = deadline ?? arrivalTime ?? hardArrivalTime;
        if (previewAt is { } preview && preview < time && world.Guidance is not null)
            world.Events.Add(preview, () =>
            {
                if (world.Guidance is not { } guidance) return;
                for (int i = 0; i < 8; i++)
                    if (world.Party.Get(i) is SimPlayer && positions()[i] is { } spot)
                        guidance.Plan(label, due, new Vector3(spot.X, 0f, spot.Y));
            }, file, line);
        world.Events.Add(time, () =>
        {
            using var learn = world.Guidance?.Order(label, due);
            var move = positions();
            for (int i = 0; i < 8; i++)
            {
                if (move[i] is not { } local) continue;
                var member = world.Party.Get(i);
                if (member == null || !member.IsAlive() || keepers.Any(k => k.Handles((PartyRole)i))) continue;
                var target = Jitter(new Vector3(local.X, 0f, local.Y), jitter);
                var partyMember = member as ISimPartyMember;
                var role = partyMember?.Role.ToString() ?? $"slot{i}";
                var dist = Vector2.Distance(new Vector2(member.Position.X, member.Position.Z), new Vector2(target.X, target.Z));
                var (sprinting, delay) = arrivalTime is { } arrival
                    ? PlanArrival(dist, arrival - time - MoveDeadlineSafetyMargin)
                    : (sprint, 0f);
                var speed = sprinting ? SprintSpeed : RunSpeed;

                if (world.BotDifficulty == BotDifficulty.Hard && hardArrivalTime is { } hardDeadline && arrivalTime is null && !sprinting)
                {
                    if (member is SimPlayer) world.Guidance?.Moved(target);
                    world.BotMovement.Move(member, target, hardDeadline, speed);
                    continue;
                }
                var reacts = reaction ?? defaultReaction;
                var waits = reacts != BotReaction.None && arrivalTime is null;
                if (waits)
                {
                    delay = world.BotMovement.RollReaction(member, reacts);
                    if (deadline is { } mustArrive) delay = Math.Clamp(mustArrive - time - MoveDeadlineSafetyMargin - dist / speed, 0f, delay);
                }
                else if (reacts != BotReaction.None && delay > 0f && world.Party.IsBotDriven(member))
                    delay = world.BotMovement.LeaveInTime(member, delay, reacts);
                // `for`: the spot before the jitter, which each client rolls on its own stream.
                AnoMech.Core.DiagnosticLog.Info($"[AiManager] Move@{time:F1}: {role} ({member.Position.X:F1},{member.Position.Z:F1}) -> ({target.X:F1},{target.Z:F1}) for ({local.X:F2},{local.Y:F2}) {dist:F1}y{(sprinting ? " sprinting" : "")}{(delay > 0f ? $", leaving in {delay:F2}s" : "")}.");
                if (waits)
                {
                    if (delay > 0f && member is SimPlayer) world.Guidance?.Moved(target);
                    world.BotMovement.Depart(member, target, delay, speed, deadline, () =>
                    {
                        using var later = world.Guidance?.Order(label, due);
                        if (sprinting) partyMember?.UseSprint(dist / SprintSpeed + 1f);
                        member.MoveTo(target, speed, facing);
                    });
                    continue;
                }
                if (sprinting) partyMember?.UseSprint(dist / SprintSpeed + 1f);
                if (delay > 0f && member is SimPlayer) world.Guidance?.Moved(target);
                if (delay > 0f) world.Events.Add(delay, () =>
                {
                    using var later = world.Guidance?.Order(label, due);
                    member.MoveTo(target, speed, facing);
                }, file, line);
                else member.MoveTo(target, speed, facing);
            }
        }, file, line);
    }

    // Bots whose job these tethers are take them back from whoever walks into them, if time allows.
    public void KeepTethers(TetherDuty duty, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        var keeper = new TetherKeeper(world, duty);
        keepers.Add(keeper);
        keeper.Start(file, line);
    }

    // Walk, leaving as late as still arrives in time; sprint now if walking can't make it.
    private static (bool Sprint, float Delay) PlanArrival(float dist, float available)
    {
        var slack = available - dist / RunSpeed;
        return slack >= 0f ? (false, slack) : (true, 0f);
    }

    // A strat order that isn't a party Move (a tether grab, a follow, a one-seat walk), with the
    // deadline Learn Mode counts down to.
    public void Order(float time, float deadline, Action order, [CallerArgumentExpression(nameof(order))] string expression = "",
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        var label = GuidanceText.Label(expression);
        world.Events.Add(time, () =>
        {
            using var learn = world.Guidance?.Order(label, deadline);
            order();
        }, file, line);
    }

    // The strat order in effect right now, to file a deferred or reactive move under it.
    public GuidedOrder? CurrentOrder => world.Guidance?.CurrentOrder is { } order ? new GuidedOrder(order.Label, order.Deadline) : null;

    public void Under(GuidedOrder? order, Action action)
    {
        using var learn = order is { } o ? world.Guidance?.Order(o.Label, o.Deadline) : null;
        action();
    }

    // Runs `action` after `delay` under the order in effect now.
    public void Later(float delay, Action action)
    {
        var order = CurrentOrder;
        world.Events.Add(delay, () => Under(order, action));
    }

    // A move a strat makes off its own timeline (reacting to a status, chasing a puddle).
    public void Guide(string label, float deadline, Action action) => Under(new GuidedOrder(label, deadline), action);

    // Shows the player a destination the strat will only send them to later.
    public void Announce(SimCharacter? member, Vector3 destination)
    {
        if (member is SimPlayer) world.Guidance?.Moved(destination);
    }

    // Learn Mode: shows the player, if they hold `role`, where an order will send them, from `time` until it is given.
    public void Preview(float time, PartyRole role, GuidedOrder order, Func<Vector3> spot, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        if (world.Guidance is null) return;
        world.Events.Add(time, () =>
        {
            if (world.Party.Get(role) is SimPlayer) world.Guidance?.Plan(order.Label, order.Deadline, spot());
        }, file, line);
    }

    // `target` is read when the press happens and a null one skips it; no `target` presses on
    // themselves. Learn Mode tells the player `warning` seconds ahead, in the strat's text for `label`.
    public void UseAction(float time, PartyRole role, uint actionId, Func<SimCharacter?>? target = null,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0, float warning = ActionWarningSeconds, string label = UseActionLabel)
        => UseAction(time, role, _ => actionId, target, file, line, warning, label);

    // The action picked from the member's job, e.g. Arm's Length or Surecast.
    public void UseAction(float time, PartyRole role, Func<byte, uint> actionForJob, Func<SimCharacter?>? target = null,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0, float warning = ActionWarningSeconds, string label = UseActionLabel)
    {
        if (world.Guidance is not null)
            world.Events.Add(MathF.Max(0f, time - warning), () =>
        {
            if (world.Guidance is not { } guidance || world.Party.Get(role) is not SimPlayer player) return;
            using var learn = guidance.Order(label, time + ActionGraceSeconds);
            player.Expect(actionForJob(player.ClassJob));
        }, file, line);
        world.Events.Add(time, () =>
        {
            if (world.Party.Get(role) is not ISimPartyMember member) return;
            var at = target?.Invoke();
            if (target is not null && at is null) return;
            using var learn = world.Guidance?.Order(label, time + ActionGraceSeconds);
            member.UseAction(actionForJob(member.ClassJob), at, world.Stream("ai-actions").Random);
        }, file, line);
    }

    // Learn Mode: where the player's seat has to face for a gaze, shown from `showAt` until it
    // resolves. Bots set their own facing through the strat's moves.
    public void Gaze(float showAt, float resolvesAt, Func<IReadOnlyList<Vector3>> sources, bool lookAway,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        if (world.Guidance is null) return;
        world.Events.Add(showAt, () => world.Guidance?.Cue(new GuidanceCue(lookAway ? CueKind.LookAway : CueKind.LookAt, showAt, resolvesAt, sources)), file, line);
    }

    // Learn Mode: the player's seat has to hold `spot` turned towards `direction` when the mechanic
    // resolves. The arrow shows from `showAt`; the step is ordered at `time` and graded on
    // `doesTheJob`, so any facing that works counts. Other seats and runs ignore it.
    public void Face(float showAt, float time, float resolvesAt, PartyRole role, Vector3 spot, Vector3 direction, Func<Placement, bool> doesTheJob,
        string label, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        if (world.Guidance is null || world.Party.PlayerRole != role) return;
        var cue = new GuidanceCue(CueKind.Face, showAt, resolvesAt) { Direction = Vector3.Normalize(direction), DoesTheJob = doesTheJob };
        world.Events.Add(showAt, () => world.Guidance?.Cue(cue), file, line);
        world.Events.Add(time, () =>
        {
            if (world.Guidance is not { } guidance) return;
            using var learn = guidance.Order(label, resolvesAt);
            guidance.Faced(spot, cue);
        }, file, line);
    }

    // Learn Mode: the player's seat has to stand still (or keep moving) when the mechanic resolves.
    public void Stance(float showAt, float resolvesAt, bool keepMoving,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        if (world.Guidance is null) return;
        world.Events.Add(showAt, () => world.Guidance?.Cue(new GuidanceCue(keepMoving ? CueKind.KeepMoving : CueKind.StandStill, showAt, resolvesAt)), file, line);
    }

    // Learn Mode: how long ahead the player is told to press a strat's action, and how late a
    // press still counts as on time.
    private const float ActionWarningSeconds = 5f;
    private const string UseActionLabel = "UseAction";
    private const float ActionGraceSeconds = 1f;

    // Arm's Length or Surecast, whichever each one's job has. No roles = the whole party.
    public void Kbi(float time, IReadOnlyCollection<PartyRole>? roles = null, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        world.Events.Add(time, () =>
        {
            foreach (var role in roles ?? Enum.GetValues<PartyRole>())
                if (world.Party.Get(role) is ISimPartyMember member)
                    member.UseAction(Natives.Data.CanUse(member.ClassJob, JobActions.ArmsLength) ? JobActions.ArmsLength : JobActions.Surecast);
        }, file, line);
    }

    // A human in the seat provokes for themselves. The enemy is looked up when it fires: adds
    // spawn mid-run.
    public void Provoke(float time, PartyRole role, Func<SimEnemy?> enemy, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        world.Events.Add(time, () =>
        {
            if (world.Party.Get(role) is ISimPartyMember member && enemy() is { } target)
                member.UseAction(JobActions.Provoke, target);
        }, file, line);
    }

    public void Automarker(float time, Func<Dictionary<PartyRole, Sign>> mapping, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        world.Events.Add(time, () =>
        {
            world.Party.ClearMarks();
            var marks = mapping();
            AnoMech.Core.DiagnosticLog.Info($"[AiManager] Automarker@{time:F1}: [{string.Join(", ", marks.Select(kv => $"{kv.Key}={kv.Value}"))}].");
            foreach (var (role, sign) in marks)
                if (world.Party.Get(role) is { } member && member.IsAlive())
                    world.Party.Mark(sign, member);
        }, file, line);
    }

    private Vector3 Jitter(Vector3 target, float radius)
    {
        var rng = world.Stream("ai-jitter");
        var theta = rng.NextDouble() * 2.0 * Math.PI;
        var r = radius * MathF.Sqrt((float)rng.NextDouble());
        return new Vector3(
            target.X + r * MathF.Cos((float)theta),
            target.Y,
            target.Z + r * MathF.Sin((float)theta));
    }
}

public readonly record struct GuidedOrder(string Label, float? Deadline);
