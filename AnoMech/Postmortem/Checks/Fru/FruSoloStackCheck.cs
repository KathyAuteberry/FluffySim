using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// A Dark Water stack that has lost a player gives everyone left in it Mark of Mortality. Its holder can take it alone
// instead, for one death and no marks.
public sealed class FruSoloStackCheck : IMechanicCheck
{
    private const uint Water = 40271, HasWater = 2461;
    private const float WellAway = 8;
    private const int Needed = 4;

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx) => [];

    public IEnumerable<TakenAlone> TakenAlone(Pull pull)
    {
        foreach (var wave in FruLog.Waves(pull, 1, 0, pull.Length, Water).Where(w => w.Count == 2))
        {
            var (alone, full) = (wave.MinBy(s => s.Count)!, wave.MaxBy(s => s.Count)!);
            if (alone.Count != 1 || full.Count != Needed || pull.Get(alone[0].Target) is not { } holder || full.Any(h => h.Target == holder.Id)) continue;
            var t = alone[0].T;
            if (!FruLog.Holders(pull, HasWater, t).Contains(holder.Id) || P1Log.At(pull, holder.Id, t) is not { } at) continue;
            var others = pull.Party.Where(m => m != holder && full.All(h => h.Target != m.Id)).ToList();
            var up = others.Where(m => !pull.IsDead(m.Id, t)).ToList();
            if (up.Count == others.Count || up.Count == 0) continue;
            if (pull.Party.Where(m => m != holder && !pull.IsDead(m.Id, t)).Any(m => P1Log.At(pull, m.Id, t) is not { } there || Vector2.Distance(at, there) < WellAway)) continue;
            yield return new(t, holder, alone[0].Name, up);
        }
    }
}
