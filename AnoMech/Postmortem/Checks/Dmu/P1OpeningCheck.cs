using System.Collections.Generic;
using System.Linq;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

// Kefka goes for whoever attacks him first until a tank has built up more enmity.
public sealed class P1OpeningCheck : IMechanicCheck
{
    private const double Opening = 9;

    public uint Territory => 1363;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        var deadly = pull.HitsOf(ActionId.AutoAttack, 0, Opening).FirstOrDefault(h => pull.IsEnemy(h.Source) && pull.Get(h.Target) is { IsTank: false } && P1Log.Killed(pull, h));
        if (deadly == null || pull.Get(deadly.Target) is not { } victim) yield break;
        var tanks = pull.Party.Where(m => m.IsTank).ToList();
        var struck = pull.Hits.Any(h => h.T < deadly.T && !Pull.IsPlayer(h.Target) && tanks.Any(m => m.Id == h.Source));
        yield return new(deadly.T, "Pull", $"Kefka went for {victim.Name} instead of a tank, and his auto-attacks killed them")
        {
            Detail = $"He goes for whoever attacks him first until a tank has more enmity.{(struck ? "" : " No tank had hit him yet.")}",
            Victims = [victim.Id], Confidence = Confidence.Certain, Until = deadly.T + 4,
        };
    }
}
