using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Fru.LightRampant;

public sealed class FruLightRampantElementalAi : FruLightRampantAi
{
    public override string Name => "Elemental – Evansith (4:4 east and west)";
    public override string Group => "Elemental";
    protected override IReadOnlyList<PartyRole> Ring { get; } =
        [RegenHealer, ShieldHealer, MainTank, OffTank, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    private static readonly int[] HexagonNwClockwiseToTower = [2, 1, 0, 5, 4, 3];
    private static readonly Vector3[] WestPuddleDrops =
        [new(-19f, 0f, 0f), new(-12.6f, 0f, 0f), new(-6.4f, 0f, 2f), new(-6.5f, 0f, -4.5f), new(-6f, 0f, -11f)];
    private static readonly HashSet<PartyRole> WestHalf = [RegenHealer, ShieldHealer, PhysRangedDps, CasterDps];

    protected override IReadOnlyDictionary<PartyRole, int> AssignTowers(IReadOnlyList<PartyRole> puddleTargets)
    {
        var chained = Ring.Where(r => !puddleTargets.Contains(r)).ToArray();
        var start = chained.Count(r => !r.IsDps()) == 2 ? 5 : 0;
        return Enumerable.Range(0, 6).ToDictionary(hex => chained[(start + hex) % 6], hex => HexagonNwClockwiseToTower[hex]);
    }

    protected override (PartyRole North, PartyRole South) PuddleSides(IReadOnlyList<PartyRole> puddleTargets)
    {
        var (a, b) = (puddleTargets[0], puddleTargets[1]);
        if (WestHalf.Contains(a) != WestHalf.Contains(b)) return WestHalf.Contains(a) ? (a, b) : (b, a);
        if (a.IsDps() != b.IsDps()) return a.IsDps() ? (a, b) : (b, a);
        var leading = Ring.ToList().IndexOf(a) > Ring.ToList().IndexOf(b) ? a : b;
        var trailing = leading == a ? b : a;
        return a.IsDps() ? (leading, trailing) : (trailing, leading);
    }

    protected override Vector3 NorthPuddleDrop(int drop) => WestPuddleDrops[drop];
    protected override Vector3 NorthPuddleExit => Camp(north: true, first: true);
}
