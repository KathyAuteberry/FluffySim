using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace AnoMech.Core.Game.Learn;

public enum CueKind { LookAway, LookAt, StandStill, KeepMoving, Face }

// Something the player has to do with their body rather than their feet, shown on the guidance
// ring from ShownAt until the mechanic resolves.
public sealed record GuidanceCue(CueKind Kind, float ShownAt, float ResolvesAt, Func<IReadOnlyList<Vector3>>? Sources = null)
{
    // A gaze holder stands on its own source, which never hits it.
    private const float OwnSourceRadius = 1f;

    // Face only: the ground direction to teach, and whether a pose does the job; other facings may too.
    public Vector3 Direction { get; init; }
    public Func<Placement, bool>? DoesTheJob { get; init; }

    public bool IsFacing => IsGaze || Kind == CueKind.Face;
    public bool IsGaze => Kind is CueKind.LookAway or CueKind.LookAt;

    // The ground direction to face from `here`, or null when no source hits that spot.
    public Vector3? FacingFrom(Vector3 here)
    {
        if (Kind == CueKind.Face) return Direction;
        var sources = HittingSources(here).ToList();
        if (sources.Count == 0) return null;
        var toward = sources.Aggregate(Vector3.Zero, (sum, s) => sum + Flat(s - here));
        if (toward.LengthSquared() < 1e-6f) return null;
        toward = Vector3.Normalize(toward);
        return Kind == CueKind.LookAway ? -toward : toward;
    }

    public bool IsFacingRight(Placement pose)
        => Kind == CueKind.Face
            ? DoesTheJob?.Invoke(pose) ?? true
            : HittingSources(pose.Position).All(s => Kind == CueKind.LookAway ? !pose.IsLookingAt(s) : !pose.IsLookingAwayFrom(s));

    private IEnumerable<Vector3> HittingSources(Vector3 here)
        => (Sources?.Invoke() ?? []).Where(s => Flat(s - here).Length() > OwnSourceRadius);

    private static Vector3 Flat(Vector3 v) => v with { Y = 0f };
}
