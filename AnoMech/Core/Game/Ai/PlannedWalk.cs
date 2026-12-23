using System;
using System.Collections.Generic;
using System.Numerics;

namespace AnoMech.Core.Game.Ai;

// A walk a strat has in mind but hasn't ordered: where somebody would be at a given time, so it can
// pick a way that keeps clear of what else moves meanwhile.
public sealed record PlannedWalk(float Leaves, IReadOnlyList<Vector2> Points)
{
    private const float Step = 0.4f;

    public float Arrives
    {
        get
        {
            var length = 0f;
            for (var i = 1; i < Points.Count; i++) length += Vector2.Distance(Points[i - 1], Points[i]);
            return Leaves + length / AiManager.RunSpeed;
        }
    }

    // `late`: how much later than planned they set off.
    public Vector2 At(float time, float late = 0f)
    {
        var walked = (time - Leaves - late) * AiManager.RunSpeed;
        for (var i = 1; i < Points.Count && walked > 0f; i++)
        {
            var leg = Vector2.Distance(Points[i - 1], Points[i]);
            if (walked < leg) return Vector2.Lerp(Points[i - 1], Points[i], walked / leg);
            walked -= leg;
            if (i == Points.Count - 1) return Points[i];
        }
        return Points[0];
    }

    // Standing around before and after it counts too.
    public bool IsClear(float from, float until, float late, Func<float, Vector2, bool> inTheWay)
    {
        for (var time = from; time < until; time += Step / AiManager.RunSpeed)
            if (inTheWay(time, At(time, late))) return false;
        return true;
    }
}
