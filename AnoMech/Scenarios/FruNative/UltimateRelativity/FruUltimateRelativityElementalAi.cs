using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.FruNative.UltimateRelativity;

public sealed class FruUltimateRelativityElementalAi : FruUltimateRelativityAi
{
    public override string Name => "Elemental – Kanabin (run Y, Y north)";
    public override string Group => "Elemental";
    protected override bool MarksThePartyLocally => false;
    private static readonly PartyRole[] Priority = [RegenHealer, ShieldHealer, MainTank, OffTank, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    // The scenario frame puts the first-laser hourglasses at clocks 0, 3 and 5, so the Y points to 4.
    // Clocks run clockwise; the earlier role in the H1 H2 MT ST / D1 D2 D3 D4 order takes the west spot.
    protected override int Clock(PartyRole role) => state.Assignment(role) switch
    {
        RelativityAssignment.ShortSupport => 4,
        RelativityAssignment.LongSupport1 or RelativityAssignment.LongSupport2 => FirstOfPair(role) ? 3 : 5,
        RelativityAssignment.MidSupport => 2,
        RelativityAssignment.MidDps => 6,
        RelativityAssignment.ShortDps1 or RelativityAssignment.ShortDps2 => FirstOfPair(role) ? 1 : 7,
        _ => 0,
    };

    private bool FirstOfPair(PartyRole role)
    {
        var pair = state.Roles.Where(r => SamePair(state.Assignment(r), state.Assignment(role))).ToArray();
        return Priority.First(pair.Contains) == role;
    }

    private static bool SamePair(RelativityAssignment a, RelativityAssignment b) => a == b
        || (a, b) is (RelativityAssignment.LongSupport1, RelativityAssignment.LongSupport2) or (RelativityAssignment.LongSupport2, RelativityAssignment.LongSupport1)
            or (RelativityAssignment.ShortDps1, RelativityAssignment.ShortDps2) or (RelativityAssignment.ShortDps2, RelativityAssignment.ShortDps1);
}
