using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Checks.Dmu;

namespace AnoMech.Postmortem.Checks.Fru;

// The crystal in Phase 4 has just enough health for the hits it can't avoid. One more and it breaks, often
// much later, and the fight can't go on to Phase 5 without it.
public sealed class FruCrystalCheck : IMechanicCheck
{
    private const uint Darklit = 40239, CrystallizeTime = 40298, Water = 40271, Eruption = 40274, Unholy = 40277, Blizzard = 40279, AkhMorn = 40303, AkhMornToo = 40248, MornAfah = 40250;
    private const int CrystalHealth = 1_000_000;
    private static readonly Vector2 Spot = new(0, -16);

    // Attacks that only reach it when a player brings them there, and the status that says who.
    private static readonly Dictionary<uint, (string Name, uint Status)> Brought = new()
    {
        [Water] = ("Dark Water III", 2461), [Eruption] = ("Dark Eruption", 2460), [Unholy] = ("Unholy Darkness", 2454), [Blizzard] = ("Dark Blizzard III", 2462),
        [FruLog.SpiritTaker] = ("Spirit Taker", 0), [AkhMorn] = ("Akh Morn", 0), [AkhMornToo] = ("Akh Morn", 0), [MornAfah] = ("Morn Afah", 0),
    };

    public uint Territory => FruLog.Territory;

    public IEnumerable<Finding> Check(PullContext ctx)
    {
        var pull = ctx.Pull;
        if (pull.Outcome != Outcome.Wipe) yield break;
        if (pull.Hits.FirstOrDefault(h => h.Action is Darklit or CrystallizeTime && !Pull.IsPlayer(h.Target) && h.MaxHp is > 0 and < CrystalHealth) is not { } known) yield break;
        var taken = pull.Hits.Where(h => h.Target == known.Target && !Pull.IsPlayer(h.Source) && h.HpBefore > 0).ToList();
        if (taken.FirstOrDefault(h => h.Damage >= h.HpBefore) is not { } broke || taken.FirstOrDefault(h => Brought.ContainsKey(h.Action) && h.Damage > 0 && h.T <= broke.T) is not { } extra) yield break;
        if (!P1Log.StillOpen(pull, extra.T)) yield break;
        var (name, status) = Brought[extra.Action];
        var near = (status != 0 ? FruLog.Holders(pull, status, extra.T) : pull.Hits.Where(h => h.Seq == extra.Seq && h.Action == extra.Action && Pull.IsPlayer(h.Target)).Select(h => h.Target))
            .Select(id => (Id: id, At: P1Log.At(pull, id, extra.T))).Where(x => x.At is { }).OrderBy(x => Vector2.Distance(x.At!.Value, Spot)).Take(1).ToList();
        var who = P1Log.Members(pull, near.Select(x => x.Id));
        yield return new(extra.T, "Crystal", who.Count == 0 ? $"The crystal broke because {name} had hit it" : $"The crystal broke because {(extra.Action == Unholy ? $"the Unholy Darkness stack on {who[0].Name}" : $"{who[0].Name}'s {name}")} had hit it")
        {
            Detail = $"{(near.Count > 0 ? $"They were {P1Log.Yalms(Vector2.Distance(near[0].At!.Value, Spot))} from it. " : "")}It has just enough health for the hits it can't avoid, so {(broke == extra ? "it broke at once" : $"it broke at {ReportText.Clock(broke.T)}")}. The party can't get to Phase 5 without it.",
            AtFault = who, Victims = FruLog.DiedAfter(pull, broke.T, 60), Confidence = Confidence.Certain, Impact = Impact.Wipes, Until = pull.WipeAt ?? broke.T + 60, LeadsTo = [Judge.ResetKey],
            Evidence = [new(extra.T, $"{name} took {P1Log.Thousands(extra.Damage)} of the crystal's {P1Log.Thousands(extra.HpBefore)} health."), new(broke.T, "The crystal broke.")],
        };
    }
}
