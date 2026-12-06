using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game.Learn;

// Learn Mode: the orders the strat gives the player's own seat, turned into steps with a deadline
// and graded against where the player actually is. Orders arrive whether or not anything executes
// them (PlayerMotion, SimPlayer); the label and deadline come from the strat order they were
// issued under (AiManager.Move / Order). An order outside any such order refines the open step,
// as a strat's retries and re-asserts do.
public sealed class PlayerGuidance
{
    public const float ReachTolerance = 2f;
    public const float LateGraceSeconds = 1.5f;

    private readonly Func<float> clock;
    private readonly Func<SimCharacter?> player;
    private readonly Func<Vector3?> position;
    private readonly List<GuidanceStep> steps = [];
    private (string Label, float? Deadline)? context;
    private (string Label, float? Deadline)? sprintFor;

    public PlayerGuidance(Func<float> clock, Func<SimCharacter?> player, IReadOnlyList<LearnMarker>? timeline = null,
        ILearnTexts? texts = null, Func<Vector3?>? position = null)
    {
        this.clock = clock;
        this.player = player;
        this.position = position ?? (() => player()?.Position);
        Timeline = timeline ?? [];
        Texts = texts;
    }

    public IReadOnlyList<LearnMarker> Timeline { get; }
    public ILearnTexts? Texts { get; }
    public IReadOnlyList<GuidanceStep> Steps => steps;
    public float Now => clock();

    public bool PlayerDown { get; private set; }
    public bool Finished { get; private set; }
    public bool Cleared => Finished && !PlayerDown;

    public GuidanceStep? CurrentMove => steps.LastOrDefault(s => s.IsMove) is { IsOpen: true } step ? step : null;
    public IEnumerable<GuidanceStep> OpenActions => steps.Where(s => s.Kind == GuidanceKind.Action && s.IsOpen);

    public IDisposable Order(string label, float? deadline)
    {
        var previous = context;
        context = (label, deadline);
        return new Scope(this, previous);
    }

    private sealed class Scope(PlayerGuidance guidance, (string, float?)? previous) : IDisposable
    {
        public void Dispose() => guidance.context = previous;
    }

    internal void Moved(Vector3 spot) => Record(GuidanceKind.Stand, step => step.Spot = spot);

    internal void Followed(SimCharacter? target)
    {
        if (target is null) return;
        Record(GuidanceKind.Follow, step => { step.Target = target; step.Spot = target.Position; });
    }

    internal void Intercepted(SimTether? tether)
    {
        if (tether is null) return;
        Record(GuidanceKind.Tether, step => { step.Tether = tether; step.Spot = tether.A?.Position ?? step.Spot; });
    }

    // A strat sprints before it walks, so a sprint under an order whose step doesn't exist yet
    // waits for it.
    internal void Sprinted()
    {
        if (CurrentMove is { } step && (context is null || (step.Label, step.Deadline) == context)) step.Sprint = true;
        else sprintFor = context;
    }

    internal void ActionOrdered(uint actionId, SimCharacter? target)
    {
        if (actionId == 0 || OpenActions.Any(s => s.ActionId == actionId)) return;
        var (label, deadline) = context ?? ("UseAction", null);
        steps.Add(new GuidanceStep(label, GuidanceKind.Action, clock(), deadline) { ActionId = actionId, Target = target });
    }

    public void ActionUsed(uint actionId)
    {
        if (OpenActions.FirstOrDefault(s => s.ActionId == actionId) is { } step) step.Reached = true;
    }

    private void Record(GuidanceKind kind, Action<GuidanceStep> apply)
    {
        var now = clock();
        var current = CurrentMove;
        if (context is { } order)
        {
            if (current is not null && current.Label == order.Label && current.Deadline == order.Deadline)
            {
                current.Kind = kind;
                apply(current);
                return;
            }
            if (current is not null) Supersede(current, now);
            Add(order.Label, kind, now, order.Deadline, apply);
            return;
        }
        if (current is not null && (current.Deadline is not { } due || now <= due + LateGraceSeconds))
        {
            current.Kind = kind;
            apply(current);
            return;
        }
        if (current is not null) Supersede(current, now);
        Add(kind.ToString(), kind, now, null, apply);
    }

    private void Add(string label, GuidanceKind kind, float now, float? deadline, Action<GuidanceStep> apply)
    {
        var step = new GuidanceStep(label, kind, now, deadline);
        if (sprintFor is { } sprint && sprint == (label, deadline)) step.Sprint = true;
        sprintFor = null;
        apply(step);
        steps.Add(step);
    }

    // An order landing on the deadline's own frame runs before that frame's Tick, so a step due by
    // now is graded on where the player last stood rather than skipped.
    private static void Supersede(GuidanceStep step, float now)
    {
        if (step.Deadline is not { } due || now < due)
            Grade(step, StepGrade.Skipped, now);
        else if (step.Reached)
            Grade(step, step.MissedDeadline ? StepGrade.Late : StepGrade.OnTime, now);
        else
            Grade(step, StepGrade.WrongPlace, now);
    }

    private static void Grade(GuidanceStep step, StepGrade grade, float now)
    {
        step.Grade = grade;
        step.GradedAt = now;
    }

    public void Tick()
    {
        var now = clock();
        if (position() is not { } here) return;
        foreach (var step in steps)
        {
            if (!step.IsOpen) continue;
            step.Reached = IsReached(step, here);
            if (step.Deadline is not { } due || now < due) continue;
            if (!step.MissedDeadline)
            {
                if (step.Reached) Grade(step, StepGrade.OnTime, now);
                else step.MissedDeadline = true;
            }
            else if (step.Reached) Grade(step, StepGrade.Late, now);
            else if (now > due + LateGraceSeconds) Grade(step, StepGrade.WrongPlace, now);
        }
    }

    private bool IsReached(GuidanceStep step, Vector3 here)
    {
        switch (step.Kind)
        {
            case GuidanceKind.Stand:
                return Planar(here, step.Spot) <= ReachTolerance;
            case GuidanceKind.Follow:
                if (step.Target is not { } target || !target.IsAlive()) return step.Reached;
                step.Spot = target.Position;
                return Planar(here, target.Position) <= target.HitboxRadius + (player()?.HitboxRadius ?? 0f) + ReachTolerance;
            case GuidanceKind.Tether:
                if (step.Tether is not { IsActive: true, A: { } source } tether) return step.Reached;
                step.Spot = tether.B is { } held && !ReferenceEquals(held, player())
                    ? NearestOnSegment(source.Position, held.Position, here)
                    : source.Position;
                return player() is { } self && ReferenceEquals(tether.B, self);
            default:
                return step.Reached;
        }
    }

    private static float Planar(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

    private static Vector3 NearestOnSegment(Vector3 a, Vector3 b, Vector3 p)
    {
        var ab = new Vector2(b.X - a.X, b.Z - a.Z);
        var lengthSq = ab.LengthSquared();
        if (lengthSq < 1e-6f) return a;
        var t = Math.Clamp(Vector2.Dot(new Vector2(p.X - a.X, p.Z - a.Z), ab) / lengthSq, 0f, 1f);
        return new Vector3(a.X + ab.X * t, a.Y, a.Z + ab.Y * t);
    }

    public void OnPlayerDown()
    {
        PlayerDown = true;
        var now = clock();
        foreach (var step in steps.Where(s => s.IsOpen && s.Deadline is not null)) Grade(step, StepGrade.Failed, now);
    }

    public void OnRunFinished() => Finished = true;
}
