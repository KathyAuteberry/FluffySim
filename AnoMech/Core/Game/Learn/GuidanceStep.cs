using System.Numerics;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game.Learn;

public enum GuidanceKind
{
    Stand,
    Follow,
    Tether,
    Action,
}

public enum StepGrade
{
    Pending,
    OnTime,
    Late,
    WrongPlace,
    // On the spot, but turned the wrong way when it counted.
    WrongFacing,
    Failed,
    // Replaced by the strat's next order before its deadline: nothing to grade.
    Skipped,
}

// One thing the strat asked of the player's seat. Spot follows a moving target (a boss, a tether
// line) while the step is open.
public sealed class GuidanceStep
{
    internal GuidanceStep(string label, GuidanceKind kind, float issuedAt, float? deadline)
    {
        Label = label;
        Kind = kind;
        IssuedAt = issuedAt;
        Deadline = deadline;
    }

    public string Label { get; }
    public GuidanceKind Kind { get; internal set; }
    public float IssuedAt { get; }
    public float? Deadline { get; }

    public Vector3 Spot { get; internal set; }
    // Where to stand for it right now: Spot pushed clear of obstacles, a clear point on a tether's
    // line, a boss's live position.
    public Vector3 Aim { get; internal set; }
    // Shown ahead of time (AiManager.Move previewAt), not yet ordered: never graded until it is.
    public bool Planned { get; internal set; }
    public SimCharacter? Target { get; internal set; }
    public SimTether? Tether { get; internal set; }
    public uint ActionId { get; internal set; }
    // Set when the step is only done facing the right way too.
    public GuidanceCue? Facing { get; internal set; }
    public bool InPlace { get; internal set; }
    public bool Sprint { get; internal set; }

    public bool Reached { get; internal set; }
    public StepGrade Grade { get; internal set; }
    public float? GradedAt { get; internal set; }
    internal bool MissedDeadline { get; set; }

    public bool IsOpen => Grade == StepGrade.Pending;
    public bool IsMove => Kind != GuidanceKind.Action;
}
