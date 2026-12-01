using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.Fru.Darklit;

public sealed class FruDarklitElementalAi : FruDarklitAi
{
    public override string Name => "Elemental – Evansith (healer anchor)";
    public override string Group => "Elemental";
    protected override DarklitManaAssignments Assignments(DarklitPattern pattern) => new EvansithAssignments(pattern);

    // Light Rampant arcs: healers NW, tanks NE, melee SE, ranged SW. When one role holds both DPS
    // tethers, group 1's DPS change sides so each side keeps one tether.
    private sealed class EvansithAssignments(DarklitPattern pattern)
        : DarklitManaAssignments(pattern, r => (r is MeleeDpsA or MeleeDpsB) != (pattern.RequiresDpsSideSwap && r is MeleeDpsA or PhysRangedDps))
    {
        public override Vector3 Lineup(PartyRole role) => base.Lineup(role switch
        {
            MeleeDpsA => CasterDps, MeleeDpsB => PhysRangedDps, PhysRangedDps => MeleeDpsB, CasterDps => MeleeDpsA, _ => role,
        });

        public override Vector3 SideAdjustedLineup(PartyRole role)
            => pattern.RequiresDpsSideSwap && role is MeleeDpsA or PhysRangedDps
                ? Lineup(role == MeleeDpsA ? PhysRangedDps : MeleeDpsA) : Lineup(role);
    }
}
