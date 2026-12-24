using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Postmortem;

// Jobs settle most seats. The strategy's spots settle the rest: of the two ways to seat a pair,
// the one that puts both players nearer their spots over all hints wins, if it wins clearly. A seat the
// player gave for themselves comes before that, as long as their job can have it.
public static class SeatResolver
{
    private const float ClearMargin = 1.5f;

    public static void Resolve(Pull pull, IReadOnlyList<SeatHint> hints, Member? me = null, PartyRole? seat = null)
    {
        foreach (var member in pull.Party) member.Role = null;
        if (me == null || seat is not { } own || !Fits(me, own)) seat = null;
        var tanks = pull.Party.Where(m => m.IsTank).ToList();
        var healers = pull.Party.Where(m => m.IsHealer).ToList();
        var dps = pull.Party.Where(m => !m.IsSupport).ToList();

        if (tanks.Count == 2) Pair(pull, hints, tanks, MainTank, OffTank, Own(tanks, MainTank, OffTank) ?? Opener(pull, tanks));
        if (healers.Count == 2)
        {
            var regen = healers.Where(m => m.Job is 6 or 24 or 33).ToList();
            Pair(pull, hints, healers, RegenHealer, ShieldHealer, regen.Count == 1 ? regen[0] : Own(healers, RegenHealer, ShieldHealer));
        }
        var melee = dps.Where(m => m.IsMelee).ToList();
        var ranged = dps.Where(m => m.IsPhysRanged).ToList();
        var casters = dps.Where(m => m.IsCaster).ToList();
        if (melee.Count == 2) Pair(pull, hints, melee, MeleeDpsA, MeleeDpsB, Own(melee, MeleeDpsA, MeleeDpsB));
        if (ranged.Count == 1) ranged[0].Role = PhysRangedDps;
        if (casters.Count == 1) casters[0].Role = CasterDps;
        if (ranged.Count == 2 && casters.Count == 0) Pair(pull, hints, ranged, PhysRangedDps, CasterDps, Own(ranged, PhysRangedDps, CasterDps));
        if (casters.Count == 2 && ranged.Count == 0) Pair(pull, hints, casters, PhysRangedDps, CasterDps, Own(casters, PhysRangedDps, CasterDps));
        if (me is { Role: null } && seat is { } left && pull.Get(left) == null) me.Role = left;

        // Whoever of the pair has its first seat, when the player is one of the two and said which is theirs.
        Member? Own(List<Member> pair, PartyRole first, PartyRole second)
            => me == null || !pair.Contains(me) ? null : seat == first ? me : seat == second ? pair.First(m => m != me) : null;
    }

    private static bool Fits(Member member, PartyRole seat)
        => member.IsTank ? seat.IsTank() : member.IsHealer ? seat.IsHealer() : member.IsMelee ? seat.IsMelee() : seat is PhysRangedDps or CasterDps;

    // The boss's autos before any swap go to the main tank.
    private static Member? Opener(Pull pull, List<Member> tanks)
    {
        var autos = pull.Hits.Where(h => h.T < 15 && h.TargetCount == 1 && !Pull.IsPlayer(h.Source))
            .Select(h => tanks.FirstOrDefault(m => m.Id == h.Target)).OfType<Member>().ToList();
        return autos.Count >= 2 && autos.Distinct().Count() == 1 ? autos[0] : null;
    }

    private static void Pair(Pull pull, IReadOnlyList<SeatHint> hints, List<Member> pair, PartyRole first, PartyRole second, Member? known)
    {
        if (known == null)
        {
            var lead = hints.Sum(h => Lead(pull, h, pair, first, second));
            if (Math.Abs(lead) < ClearMargin) return;
            known = lead > 0 ? pair[0] : pair[1];
        }
        known.Role = first;
        pair.First(m => m != known).Role = second;
    }

    // Positive when seating the pair in order fits this hint better. One hint counts for at most a
    // few yalms, so a single player out of place can't outvote the rest of the pull.
    private static float Lead(Pull pull, SeatHint hint, List<Member> pair, PartyRole first, PartyRole second)
    {
        if (hint.Spot(first) is not { } a || hint.Spot(second) is not { } b) return 0;
        if (pull.At(pair[0].Id, hint.T) is not { Age: < 1.5 } p || pull.At(pair[1].Id, hint.T) is not { Age: < 1.5 } q) return 0;
        var inOrder = Vector2.Distance(p.At, a) + Vector2.Distance(q.At, b);
        var swapped = Vector2.Distance(p.At, b) + Vector2.Distance(q.At, a);
        return Math.Clamp(swapped - inOrder, -6f, 6f);
    }
}
