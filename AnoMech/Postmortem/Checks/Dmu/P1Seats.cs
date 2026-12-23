using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.DmuNative.GravenImage1;
using AnoMech.Scenarios.DmuNative.GravenImage2;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

// Phase 1 puts every role on its own spot four times, which settles the seats for the whole fight.
public sealed class P1Seats : IMechanicCheck
{
    public uint Territory => 1363;

    public IEnumerable<Finding> Check(PullContext ctx) => [];

    public IEnumerable<SeatHint> SeatHints(Pull pull)
    {
        if (pull.HitsOf(ActionId.FlagrantFireSpread, 30, 45).FirstOrDefault() is { } fire && P1Log.FullParty(pull, fire.T)
            && P1Log.IceSouthwestNortheast(pull, 28, 36) is { } ice)
            yield return new(fire.T, role => DmuGravenImage1Ai.FinalSpot(role, ice, stacks: false));

        if (pull.HitsOf(ActionId.WaveCannon, 38, 48).FirstOrDefault() is { } beam && P1Log.FullParty(pull, beam.T)
            // Someone who misread the fire is still walking back to the row.
            && P1Log.Resolves(pull, ActionId.FlagrantFireStack, 30, 45).All(r => r.Count is 0 or 4))
            yield return new(beam.T, role => new Vector2(DmuGravenImage1Ai.Line.First(l => l.Role == role).X, 0f));

        foreach (var set in new[] { 1, 2 })
        {
            var (from, to) = set == 1 ? (85, 97) : (103, 115);
            var spreads = pull.HitsOf(ActionId.Vitrophyre, from, to).ToList();
            if (spreads.Count == 0 || !P1Log.FullParty(pull, spreads[0].T)) continue;
            // Only the tethered group spreads; the other four stand in the middle.
            var ids = spreads.Select(h => h.Target).ToHashSet();
            var dps = pull.Party.Count(m => ids.Contains(m.Id) && !m.IsSupport) > pull.Party.Count(m => ids.Contains(m.Id) && m.IsSupport);
            yield return new(spreads[0].T, role => role.IsDps() == dps ? DmuGravenImage2Ai.SpreadSlot(role, set) : null);
        }
    }
}
