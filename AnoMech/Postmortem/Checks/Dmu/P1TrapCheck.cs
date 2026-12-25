using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

// Each role group has one trap holder, and the other three share the burst.
public sealed class P1TrapCheck : IMechanicCheck
{
    public const string FirstKey = "p1-trap-1";
    private const string Mechanic = "Double-trouble Trap";
    private const int Sharers = 3;

    public uint Territory => 1363;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        foreach (var from in new[] { 47, 112 })
            if (Burst(ctx, from, from + 8) is { } found) yield return found;
    }

    private static Finding? Burst(PullContext ctx, double from, double to)
    {
        var pull = ctx.Pull;
        var bursts = P1Log.Resolves(pull, ActionId.DoubleTroubleTrapBurst, from, to).Where(r => r.Count > 0).ToList();
        if (bursts.Count == 0) return null;
        var t = bursts[0][0].T;
        var killed = P1Log.KilledBy(pull, bursts.SelectMany(b => b));
        if (killed.Count == 0) return null;
        var key = from < 100 ? FirstKey : "";
        var hit = bursts.SelectMany(b => b).Select(h => h.Target).ToList();

        var dead = pull.Party.Where(m => pull.IsDead(m.Id, t)).ToList();
        if (dead.Count > 0)
            // Only worth telling as the consequence of whatever killed the missing player.
            return key == "" || pull.Deaths.Any(d => d.T <= t && P1Log.Fell(d)) || dead.Count > 2 || !P1Log.FullParty(pull, t - 5) ? null : new(t, Mechanic, $"With {P1Log.Names(dead)} dead there were too few to share the trap, and it killed {P1Log.Names(pull, killed)}")
            {
                Victims = killed, Confidence = Confidence.Certain, Until = t + 4, Key = key,
            };
        if (!P1Log.StillOpen(pull, t) || !P1Log.FullParty(pull, t)) return null;

        if (bursts.Count == 2 && P1Log.Members(pull, killed.Where(id => hit.Count(x => x == id) > 1)) is { Count: > 0 } twice)
            return new(t, Mechanic, $"{P1Log.Names(twice)} {P1Log.Were(twice)} hit by both groups' traps")
            {
                Detail = ctx.YanOpening ? "Tanks and healers share one trap and damage dealers the other, far enough apart that nobody takes both."
                    : "The two groups have to be far enough apart that nobody takes both.",
                AtFault = twice, Victims = killed, Confidence = Confidence.Likely, Until = t + 4, Key = key,
            };

        // Who shares with whom is the strategy's; without it, whoever is in no burst is only missing from the one that is short.
        if (!ctx.YanOpening && (bursts.Count != 2 || bursts.Count(b => b.Count < Sharers) != 1)) return null;
        foreach (var thin in bursts.Where(b => b.Count < Sharers && b.Any(h => killed.Contains(h.Target))))
        {
            var support = pull.Get(thin[0].Target)?.IsSupport;
            var holder = ctx.YanOpening ? pull.Party.FirstOrDefault(m => m.IsSupport == support && Holds(m))
                : pull.Party.Where(Holds).MinBy(m => P1Log.At(pull, m.Id, t) is { } a && P1Log.At(pull, thin[0].Target, t) is { } b ? Vector2.Distance(a, b) : float.MaxValue);
            var missing = pull.Party.Where(m => (!ctx.YanOpening || m.IsSupport == support) && !Holds(m) && !hit.Contains(m.Id)).ToList();
            if (missing.Count == 0) continue;
            if (P1Log.Alone(pull, thin, missing, Sharers) is { } loner)
                return new(t, Mechanic, $"{loner.Name} had the trap and wasn't with {P1Log.Names(missing)}, who share it")
                {
                    Detail = "It takes all three others of the group to survive it.",
                    AtFault = [loner], Victims = killed, Confidence = Confidence.Likely, Until = t + 4, Key = key,
                };
            var gap = holder != null && P1Log.At(pull, holder.Id, t) is { } a && P1Log.At(pull, missing[0].Id, t) is { } b ? Vector2.Distance(a, b) : (float?)null;
            return new(t, Mechanic, $"{P1Log.Names(missing)} {P1Log.Were(missing)} too far away to share {(holder != null ? $"{holder.Name}'s" : "the")} trap")
            {
                Detail = $"It takes all three others of the group to survive it{(gap is { } g ? $"; {missing[0].Name} was {P1Log.Yalms(g)} from the holder" : "")}.",
                AtFault = missing, Victims = killed, Confidence = Confidence.Certain, Until = t + 4, Key = key,
            };
        }
        return null;

        bool Holds(Member m) => pull.StatusesOf(m.Id, StatusId.DoubleTroubleTrap).Any(s => s.Gained < t && s.Lost is { } lost && lost > t - 1.5 && lost < t + 1);
    }
}
