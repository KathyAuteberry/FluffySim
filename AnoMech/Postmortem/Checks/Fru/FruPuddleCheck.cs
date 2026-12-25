using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// Puddles left on the ground kill whoever stays in one within a few seconds. The log shows it only as
// a bleed with a huge tick, and the death without a killer.
public sealed class FruPuddleCheck : IMechanicCheck
{
    private const uint Bleeding = 3077, BleedingToo = 3078, Hammer = 40218;

    private static readonly Dictionary<uint, (string Mechanic, string Where)> Sources = new()
    {
        [40209] = ("Sinbound Holy", "a puddle left by the Sinbound Holy stacks"),
        [Hammer] = ("Light Rampant", "one of the Luminous Hammer puddles"),
        [40256] = ("Ice crystals", "a puddle left by the crystals"),
        [40257] = ("Ice crystals", "a puddle left by the crystals"),
    };

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (Judge.Collapse(pull) is not { } collapse) yield break;
        foreach (var death in pull.Deaths.Where(d => d.T >= collapse.T - 0.05 && pull.Get(d.Victim) != null))
        {
            if (DeathCause.Fatal(pull, death).Tick is not { } tick || !P1Log.StillOpen(pull, tick.T) || tick.Damage < tick.MaxHp) continue;
            // The bleed is gone again the moment it has killed.
            if (!pull.Statuses.Any(s => s.Target == death.Victim && (s.Status is Bleeding or BleedingToo) && s.Gained < tick.T + 0.1 && !(s.Lost < tick.T - 0.5))) continue;
            if (pull.Hits.LastOrDefault(h => Sources.ContainsKey(h.Action) && h.T <= tick.T && h.T > tick.T - 25) is not { } source) continue;
            // With a player already down, the next puddles drop on others and land among the party.
            if (source.Action == Hammer && collapse.T < tick.T - 1) continue;
            var who = pull.Get(death.Victim)!;
            var (mechanic, where) = Sources[source.Action];
            yield return new(tick.T, mechanic, $"{who.Name} stood in {where}")
            {
                Detail = "The puddles stay on the ground and kill within a few seconds.", AtFault = [who], Victims = [who.Id], Confidence = Confidence.Certain, Until = death.T + 0.1,
            };
        }
    }
}
