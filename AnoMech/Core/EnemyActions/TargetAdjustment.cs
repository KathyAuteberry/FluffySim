using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.EnemyActions;

// Picks some of those an action's area caught. As AreaSpec.AdjustTargets, those it drops aren't hit
// at all: no effects, not in the ActionEffect, not in ActionResolved.Hits. In
// EnemyActionEffects.On, it only narrows who those effects apply to.
public interface ITargetAdjustment
{
    IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits);
}

public static class Targets
{
    // An action that only shows an animation another actor's action already carries.
    public static readonly ITargetAdjustment Nobody = new Pick((_, _) => []);

    // The player the action comes out of (CastTarget.Originator).
    public static readonly ITargetAdjustment ExceptOriginator = Where((ctx, h) => h != ctx.Originator);

    public static readonly ITargetAdjustment OnlyCastTarget = Where((ctx, h) => h == ctx.Target);

    public static readonly ITargetAdjustment ExceptCastTarget = Where((ctx, h) => h != ctx.Target);

    public static readonly ITargetAdjustment NotFacingCaster = Where((ctx, h) => !h.Placement().IsLookingAt(ctx.Caster.Position));

    public static ITargetAdjustment HavingStatus(ushort statusId) => Where((_, h) => h.HasStatus(statusId));

    public static ITargetAdjustment NotHavingStatus(ushort statusId) => Where((_, h) => !h.HasStatus(statusId));

    public static ITargetAdjustment Designated(Designation designation) => Where((_, h) => h.IsDesignated(designation));

    // The first `count` in the area's order: nearest the origin, or furthest up a line (the front of
    // a wild charge).
    public static ITargetAdjustment Front(int count) => new Pick((_, hits) => hits.Take(count));

    public static ITargetAdjustment BehindFront(int count) => new Pick((_, hits) => hits.Skip(count));

    // An area that has to hold exactly `count` players, none of them standing in another one (TEA's
    // Enumeration): spares them all when it does. With the wrong count it hits everyone in it; with
    // the right one it hits only those another Enumeration already counted. It marks whoever it counts
    // as it picks, so the overlapping areas must resolve in the same frame (an instant action), and it
    // belongs only in AreaSpec.AdjustTargets: inside On(...) it would count them again.
    public static ITargetAdjustment Enumeration(int count) => new Pick((_, hits) =>
    {
        if (hits.Count != count) return hits;
        var counted = hits.Where(h => h.HasStatus(SimOnlyStatus.InEnumeration)).ToList();
        foreach (var h in hits) h.AddStatus(SimOnlyStatus.InEnumeration, 0.1f);
        return counted;
    });

    // The one character standing on the caster's spot (within 0.01y), where no originator says who
    // the caster stands on.
    public static readonly ITargetAdjustment ExceptOnCasterSpot = new Pick((ctx, hits) =>
        hits.MinBy(h => DistanceXZ(h.Position, ctx.Caster.Position)) is { } baiter && DistanceXZ(baiter.Position, ctx.Caster.Position) <= 0.01f
            ? hits.Where(h => h != baiter)
            : hits);

    // Any other pick, written out where the ready-made ones don't fit.
    public static ITargetAdjustment Custom(Func<EnemyActionContext, IReadOnlyList<SimCharacter>, IEnumerable<SimCharacter>> pick) => new Pick(pick);

    private static float DistanceXZ(System.Numerics.Vector3 a, System.Numerics.Vector3 b)
        => System.MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    private static Pick Where(Func<EnemyActionContext, SimCharacter, bool> keep)
        => new((ctx, hits) => hits.Where(h => keep(ctx, h)));

    private sealed class Pick(Func<EnemyActionContext, IReadOnlyList<SimCharacter>, IEnumerable<SimCharacter>> pick) : ITargetAdjustment
    {
        public IReadOnlyList<SimCharacter> Adjust(EnemyActionContext ctx, IReadOnlyList<SimCharacter> hits)
            => pick(ctx, hits).ToList();
    }
}
