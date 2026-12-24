using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// One player going over the edge while the rest still play on. Many hits come at every player, so
// the one that was meant for them then lands on somebody else.
public sealed class FruFallCheck : IMechanicCheck
{
    private const double Consequence = 12, Push = 5, Falling = 1.5, Ahead = 2.5;
    private const float NearEdge = 15.5f;

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (Judge.Collapse(pull) is not { } collapse) yield break;
        var gaveUp = DeathCause.GaveUpAt(pull);
        foreach (var fall in pull.Deaths.Where(d => d.T >= collapse.T - 0.05 && P1Log.Fell(d) && pull.Get(d.Victim) != null && DeathCause.Fatal(pull, d) is (null, null)))
        {
            var t = Math.Min(P1Log.LeftPlatform(pull, fall), fall.T - Falling);
            // The hit that ends the pull may already have landed; its deaths are reported later than a fall.
            var restarted = gaveUp is { } g && fall.T >= g && !Alone(pull, fall);
            // Well ahead of the others it may have been the reason they restarted, or the signal to.
            if (restarted && (fall != collapse || Next(pull, fall) - fall.T < Ahead) || Landed(pull, t) || !P1Log.StillOpen(pull, t)) yield break;
            if (pull.Hits.Any(h => h.Target == fall.Victim && FruLog.Knockbacks.Contains(h.Action) && h.T < fall.T && h.T > fall.T - Push)) continue;
            // Some deaths have no killer in the log although the player was nowhere near the edge.
            if (pull.TrackOf(fall.Victim, fall.T - 6, fall.T).TakeLast(3).ToList() is { Count: > 0 } last && last.All(p => p.At.Length() < NearEdge)) continue;
            var who = pull.Get(fall.Victim)!;
            var marked = pull.Statuses.Any(s => s.Target == fall.Victim && FruLog.Weakens(s) && s.Gained < fall.T && s.Gained > fall.T - Consequence);
            yield return new(t, "Fall", $"{who.Name} went over the edge of the arena")
            {
                Detail = marked ? "They had just picked up Damage Down or Mark of Mortality, so it may have been on purpose." : "No attack and no knockback had hit them just before.",
                AtFault = [who], Victims = [fall.Victim], Confidence = restarted ? Confidence.Possible : Confidence.Likely, Until = fall.T + 0.1,
            };
        }
    }

    // Others jumping later is their restart; a hit that killed somebody in between is what they restarted over.
    private static bool Alone(Pull pull, Death fall)
    {
        var next = Next(pull, fall);
        return pull.Hits.Any(h => h.T > fall.T - Falling && h.T < next - Falling && Pull.IsPlayer(h.Target) && !Pull.IsPlayer(h.Source) && P1Log.Killed(pull, h));
    }

    private static double Next(Pull pull, Death fall)
        => pull.Deaths.Where(d => d != fall && d.T >= fall.T - Falling && P1Log.Fell(d) && pull.Get(d.Victim) != null && DeathCause.Fatal(pull, d) is (null, null)).Select(d => d.T).DefaultIfEmpty(pull.Length).Min();

    private static bool Landed(Pull pull, double t)
        => pull.Hits.Any(h => h.T > t - 4 && h.T < t && Pull.IsPlayer(h.Target) && !Pull.IsPlayer(h.Source) && P1Log.Killed(pull, h));
}
