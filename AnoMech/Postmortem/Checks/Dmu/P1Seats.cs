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

    public IEnumerable<SeatHint> SeatHints(PullContext ctx) => ctx.YanOpening ? Hints(ctx.Pull) : [];

    private const float Clear = 6f, PerHint = 1.5f;

    // The healers' and the ranged players' jobs tell their seats, so they show whether a party stands where Mana does.
    // Megabin has the same spots in all of phase 1. Where it lines up for Forsaken is UNVERIFIED, so that settles nothing either.
    public string? Resembles(Pull pull)
    {
        var healers = Pair(m => m.IsHealer, m => m.Job is 6 or 24 or 33);
        var ranged = Pair(m => !m.IsSupport && !m.IsMelee, m => m.IsPhysRanged);
        var leads = new List<float>();
        foreach (var hint in Hints(pull).Concat(TeleTrouncingCheck.Hints(pull)).Concat(ForsakenCheck.Lineups(pull)))
        {
            Lead(hint, healers, PartyRole.RegenHealer, PartyRole.ShieldHealer);
            Lead(hint, ranged, PartyRole.PhysRangedDps, PartyRole.CasterDps);
        }
        return leads.Count > 0 && leads.Average() >= PerHint ? PullContext.ManaGroup : null;

        (Member, Member)? Pair(System.Func<Member, bool> kind, System.Func<Member, bool> first)
            => pull.Party.Where(kind).OrderByDescending(first).ToList() is [var a, var b] && first(a) && !first(b) ? (a, b) : null;

        // How much better the two fit their own spots than each other's.
        void Lead(SeatHint hint, (Member First, Member Second)? pair, PartyRole one, PartyRole two)
        {
            if (pair is not { } p || hint.Spot(one) is not { } a || hint.Spot(two) is not { } b) return;
            if (P1Log.At(pull, p.First.Id, hint.T) is not { } first || P1Log.At(pull, p.Second.Id, hint.T) is not { } second) return;
            leads.Add(System.Math.Clamp(Vector2.Distance(first, b) + Vector2.Distance(second, a) - Vector2.Distance(first, a) - Vector2.Distance(second, b), -Clear, Clear));
        }
    }

    private static IEnumerable<SeatHint> Hints(Pull pull)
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
