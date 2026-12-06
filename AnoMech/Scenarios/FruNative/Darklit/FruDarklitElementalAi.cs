using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.FruNative.Darklit;

public sealed class FruDarklitElementalAi : FruDarklitAi
{
    public override string Name => "Elemental – Evansith (healer anchor)";
    public override string Group => "Elemental";
    protected override DarklitManaAssignments Assignments(DarklitPattern pattern) => new EvansithAssignments(pattern);

    private sealed class EvansithAssignments(DarklitPattern pattern)
        : DarklitManaAssignments(pattern, r => (r is PhysRangedDps or CasterDps) != (pattern.RequiresDpsSideSwap && r is MeleeDpsA or PhysRangedDps))
    {
        public override Vector3 SideAdjustedLineup(PartyRole role)
            => pattern.RequiresDpsSideSwap && role is MeleeDpsA or PhysRangedDps
                ? Lineup(role == MeleeDpsA ? PhysRangedDps : MeleeDpsA) : Lineup(role);
    }
}
