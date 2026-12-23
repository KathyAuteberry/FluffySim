using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game.Learn;

// Learn Mode: the orders the strat gives the player's own seat, turned into steps with a deadline
// and graded against where the player actually is. Orders arrive whether or not anything executes
// them (PlayerMotion, SimPlayer); the label and deadline come from the strat order they were
// issued under (AiManager.Move / Order). An order outside any such order refines the open step,
// as a strat's retries and re-asserts do.
public sealed class PlayerGuidance
{
    public const float DefaultReachTolerance = 2f;
    private readonly float reachTolerance;
    public const float LateGraceSeconds = 1.5f;
    // A tether's own end is the hazard it comes from (a black hole): grab it at least this far out.
    private const float TetherGrabClearance = 3f;

    private readonly Func<float> clock;
    private readonly Func<SimCharacter?> player;
    private readonly Func<Vector3?> position;
    private readonly Func<uint, bool> inEffect;
    private readonly List<GuidanceStep> steps = [];
    private readonly List<GuidanceStep> planned = [];
    private readonly List<GuidanceCue> cues = [];
    private readonly ObstacleField obstacles;
    private (string Label, float? Deadline)? context;
    private (string Label, float? Deadline)? sprintFor;

    public PlayerGuidance(Func<float> clock, Func<SimCharacter?> player, IReadOnlyList<LearnMarker>? timeline = null,
        ILearnTexts? texts = null, Func<Vector3?>? position = null, ObstacleField? obstacles = null,
        float reachTolerance = DefaultReachTolerance, Func<uint, bool>? inEffect = null)
    {
        this.inEffect = inEffect ?? (_ => false);
        this.reachTolerance = reachTolerance;
        this.obstacles = obstacles ?? ObstacleField.Empty;
        this.clock = clock;
        this.player = player;
        this.position = position ?? (() => player()?.Position);
        Timeline = timeline ?? [];
        Texts = texts;
    }

    public IReadOnlyList<LearnMarker> Timeline { get; }

    public float ReachFor(GuidanceStep step) => Texts?.ReachFor(step.Label) ?? reachTolerance;
    public ILearnTexts? Texts { get; }
    public IReadOnlyList<GuidanceStep> Steps => steps;
    public float Now => clock();
    // The run's clock on its first tick: later than zero when a scenario starts partway in.
    public float StartedAt { get; private set; } = float.NaN;

    public bool PlayerDown { get; private set; }
    public bool Finished { get; private set; }
    public bool Cleared => Finished && !PlayerDown;

    public GuidanceStep? CurrentMove => steps.LastOrDefault(s => s.IsMove) is { IsOpen: true } step ? step : null;
    // What the player still has to press, for as long as pressing it helps.
    public IEnumerable<GuidanceStep> OpenActions => UngradedActions.Where(s => !s.Reached && !(s.Deadline < Now));

    private IEnumerable<GuidanceStep> UngradedActions => steps.Where(s => s.Kind == GuidanceKind.Action && s.IsOpen);

    // Steps shown ahead of their order, soonest first.
    public IReadOnlyList<GuidanceStep> Upcoming => planned;

    // A cue stays up this long after its mechanic resolves, so it doesn't vanish on the hit's frame.
    private const float CueLingerSeconds = 0.3f;

    public IEnumerable<GuidanceCue> ActiveCues => cues.Where(c => Now >= c.ShownAt && Now <= c.ResolvesAt + CueLingerSeconds);

    public IReadOnlyList<GuidanceCue> Cues => cues;

    public void Cue(GuidanceCue cue) => cues.Add(cue);

    // The way round the obstacles from `from` to the step's aim, as a bot would walk it.
    public IReadOnlyList<Vector3> Route(Vector3 from, GuidanceStep step)
        => obstacles.Route(new Vector2(from.X, from.Z), new Vector2(step.Aim.X, step.Aim.Z))
                    .Select(p => new Vector3(p.X, from.Y, p.Y)).ToList();

    public IReadOnlyList<IObstacle> Obstacles => obstacles.All;

    private Vector3 Clear(Vector3 spot)
    {
        var clear = obstacles.ClampForSteering(new Vector2(spot.X, spot.Z));
        return new Vector3(clear.X, spot.Y, clear.Y);
    }

    internal void Plan(string label, float? deadline, Vector3 spot)
    {
        if (planned.FirstOrDefault(s => s.Label == label && s.Deadline == deadline) is { } known)
        {
            known.Spot = spot;
            known.Aim = Clear(spot);
            return;
        }
        var step = new GuidanceStep(label, GuidanceKind.Stand, clock(), deadline) { Spot = spot, Aim = Clear(spot), Planned = true };
        planned.Add(step);
        planned.Sort((a, b) => (a.Deadline ?? float.MaxValue).CompareTo(b.Deadline ?? float.MaxValue));
    }

    // The strat order in effect, for a strat that defers or re-issues a move under it.
    public (string Label, float? Deadline)? CurrentOrder => context;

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

    internal void Moved(Vector3 spot) => Record(GuidanceKind.Stand, step => { step.Spot = spot; step.Aim = Clear(spot); });

    internal void Faced(Vector3 spot, GuidanceCue facing)
        => Record(GuidanceKind.Stand, step => { step.Spot = spot; step.Aim = Clear(spot); step.Facing = facing; });

    internal void Followed(SimCharacter? target)
    {
        if (target is null) return;
        Record(GuidanceKind.Follow, step => { step.Target = target; step.Spot = step.Aim = target.Position; });
    }

    internal void Intercepted(SimTether? tether)
    {
        if (tether is null) return;
        Record(GuidanceKind.Tether, step =>
        {
            step.Tether = tether;
            step.Spot = tether.A?.Position ?? step.Spot;
            step.Aim = position() is { } here && tether.A is { } source ? GrabPoint(source.Position, tether.B?.Position, here) : step.Spot;
        });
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
        if (actionId == 0 || UngradedActions.Any(s => s.ActionId == actionId)) return;
        var (label, deadline) = context ?? ("UseAction", null);
        steps.Add(new GuidanceStep(label, GuidanceKind.Action, clock(), deadline) { ActionId = actionId, Target = target, Reached = inEffect(actionId) });
    }

    public void ActionUsed(uint actionId)
    {
        if (UngradedActions.FirstOrDefault(s => s.ActionId == actionId) is { } step) step.Reached = true;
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
            if (planned.FirstOrDefault(p => p.Label == order.Label && p.Deadline == order.Deadline) is { } preview)
            {
                planned.Remove(preview);
                preview.Planned = false;
                preview.Kind = kind;
                if (sprintFor == order) preview.Sprint = true;
                sprintFor = null;
                apply(preview);
                steps.Add(preview);
                return;
            }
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
        // The tail of a walk the strat ordered, landing just after its step was graded.
        if (current is null && steps.LastOrDefault(s => s.IsMove) is { Deadline: { } graded } last && now <= graded + LateGraceSeconds)
        {
            apply(last);
            return;
        }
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
            Grade(step, Missed(step), now);
    }

    private static StepGrade Missed(GuidanceStep step) => step is { Facing: not null, InPlace: true } ? StepGrade.WrongFacing : StepGrade.WrongPlace;

    private static void Grade(GuidanceStep step, StepGrade grade, float now)
    {
        step.Grade = grade;
        step.GradedAt = now;
    }

    public void Tick()
    {
        var now = clock();
        if (float.IsNaN(StartedAt)) StartedAt = now;
        planned.RemoveAll(p => p.Deadline is { } due && due < now);
        if (position() is not { } here) return;
        foreach (var step in planned) step.Aim = Clear(step.Spot);
        foreach (var step in steps)
        {
            if (!step.IsOpen) continue;
            step.Reached = IsReached(step, here);
            if (step.Deadline is not { } due || now < due) continue;
            if (!step.MissedDeadline)
            {
                if (step.Reached) Grade(step, StepGrade.OnTime, now);
                // A facing is read once, when the mechanic goes off: turning after that is too late.
                else if (step.Facing is not null) Grade(step, Missed(step), now);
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
                step.Aim = Clear(step.Spot);
                step.InPlace = Planar(here, step.Aim) <= ReachFor(step);
                return step.InPlace && (step.Facing is not { } facing || player() is { } self && facing.IsFacingRight(self.Placement()));
            case GuidanceKind.Follow:
                if (step.Target is not { } target || !target.IsAlive()) return step.Reached;
                step.Spot = step.Aim = target.Position;
                return Planar(here, target.Position) <= target.HitboxRadius + (player()?.HitboxRadius ?? 0f) + ReachFor(step);
            case GuidanceKind.Tether:
                if (step.Tether is not { IsActive: true, A: { } source } tether) return step.Reached;
                step.Spot = source.Position;
                var held = player() is { } holder && ReferenceEquals(tether.B, holder);
                step.Aim = held ? here : GrabPoint(source.Position, tether.B?.Position, here);
                return held;
            default:
                return step.Reached || inEffect(step.ActionId);
        }
    }

    // The nearest point on the tether's line that is clear of obstacles and of its own source.
    private Vector3 GrabPoint(Vector3 source, Vector3? holder, Vector3 here)
    {
        var a = new Vector2(source.X, source.Z);
        var b = holder is { } h ? new Vector2(h.X, h.Z) : Vector2.Zero;
        var ab = b - a;
        var length = ab.Length();
        if (length < 1e-3f) return here;
        var tMin = MathF.Min(1f, TetherGrabClearance / length);
        var t = Math.Clamp(Vector2.Dot(new Vector2(here.X, here.Z) - a, ab) / (length * length), tMin, 1f);
        var point = obstacles.NearestClearOnSegment(a, b, t, tMin, 1f);
        return new Vector3(point.X, here.Y, point.Y);
    }

    private static float Planar(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

    public void OnPlayerDown()
    {
        PlayerDown = true;
        var now = clock();
        foreach (var step in steps.Where(s => s.IsOpen && s.Deadline is not null)) Grade(step, StepGrade.Failed, now);
    }

    // A step still running when the fight ends had nothing left to be graded against.
    public void OnRunFinished()
    {
        var now = clock();
        foreach (var step in steps.Where(s => s.Grade == StepGrade.Pending && s.Deadline is { } due && now < due))
            Grade(step, StepGrade.Skipped, now);
        Finished = true;
    }
}
