using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// A phase that wasn't beaten in time. The log doesn't say who did too little damage, only what cost some.
public sealed class FruEnrageCheck : IMechanicCheck
{
    private const double DeathDelay = 8, Early = 9;

    // Each one's cast is seen in every pull that gets there, and some even log its hit; it only kills when
    // the phase isn't over yet.
    private static readonly Dictionary<uint, (string Name, string Phase, double Length)> Enrages = new()
    {
        [40128] = ("Burnished Glory", "the Fatebreaker", 165),
    };

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (Judge.Collapse(pull) is not { } collapse || pull.Outcome != Outcome.Wipe) yield break;
        foreach (var cast in pull.Casts.Where(c => Enrages.ContainsKey(c.Action)))
        {
            var (name, boss, length) = Enrages[cast.Action];
            var landing = cast.T + cast.Duration;
            var landed = pull.HitsOf(cast.Action, cast.T, landing + 3).Any(h => Pull.IsPlayer(h.Target) && P1Log.Killed(pull, h));
            // Parties that see it coming jump off before it lands.
            if (!landed && !(DeathCause.GaveUpAt(pull) is { } gaveUp && gaveUp > landing - Early && gaveUp < landing + 1 && !pull.HitsOf(cast.Action).Any())) continue;
            var dead = pull.Deaths.Where(d => d.T > landing - length && d.T < cast.T && pull.Get(d.Victim) != null).Select(d => d.Victim).Distinct().ToList();
            var marked = pull.Statuses.Where(s => s.Status == P1Log.DamageDown && Pull.IsPlayer(s.Target) && s.Gained > landing - length && s.Gained < cast.T && !dead.Contains(s.Target)).Select(s => s.Target).Distinct().ToList();
            var costs = new[] { dead.Count > 0 ? $"{P1Log.Names(pull, dead)} had died" : "", marked.Count > 0 ? $"{P1Log.Names(pull, marked)} had Damage Down" : "" }.Where(s => s != "").ToList();
            yield return new(cast.T, "Enrage", $"The party ran out of time: {boss} was still up when {name} {(landed ? "went off" : "was about to go off")}")
            {
                Detail = costs.Count > 0 ? $"What cost damage in this phase: {string.Join(", and ", costs)}." : "Nobody had died or picked up Damage Down in this phase, so it was damage alone.",
                Victims = pull.Deaths.Where(d => d.T >= cast.T && d.T < landing + DeathDelay).Select(d => d.Victim).Distinct().ToList(),
                Confidence = Confidence.Certain, Impact = Impact.Wipes, Until = landing + DeathDelay,
            };
        }
    }
}
