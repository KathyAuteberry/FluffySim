using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.TeaNative.AlexanderPrime;

public sealed class TeaAlexanderPrimeElementalAi : TeaAlexanderPrimePartyAi
{
    public override string Name => "Elemental – Tuufless";
    public override string Group => "Elemental";

    protected override PartyRole FirstHeatTank => OffTank;
    protected override PartyRole SecondHeatTank => MainTank;
    protected override PartyRole JumpTank => OffTank;
    protected override Vector2 CardinalOrbDot => new(18.4f, 0f);
    protected override Vector2 IntercardinalOrbDot => new(10.5f, 15.6f);
    protected override Vector2? CrossTethersFirstAt => new(13.8f, 12.4f);
    protected override IReadOnlyList<Vector2> CrystalBox { get; } = [new(5.4f, -17.8f), new(-5.4f, -17.8f), new(-5.4f, -7.2f), new(5.4f, -7.2f)];
    protected override Vector2 AfterFirstFlame => new(-6f, -16f);
    protected override Vector2 AfterSecondFlame => new(-1f, -8f);

    protected override Vector2 OpenerSpot(PartyRole role) => role switch
    {
        OffTank => new(0f, -6.6f),
        MainTank => new(-6.8f, 1.5f),
        RegenHealer => new(-1.2f, 7.5f),
        ShieldHealer => new(0f, 6.1f),
        MeleeDpsA => new(3.4f, 5.6f),
        MeleeDpsB => new(1.5f, 7.3f),
        PhysRangedDps => new(4.6f, 7.0f),
        _ => new(-2.6f, 6.0f),
    };

    protected override Vector2 SecondSetSpot(PartyRole role) => role switch
    {
        MainTank => new(0f, -6.6f),
        OffTank => new(5.8f, 0.3f),
        _ => OpenerSpot(role),
    };

    protected override void SwapTanksAfterTheFirstSpears()
    {
        Go(MainTank, new Vector2(0.4f, -6.6f));
        Go(OffTank, new Vector2(4.8f, -1.6f));
    }

    protected override void SwapTanksAfterTheSecondSpears() => Go(OffTank, new Vector2(1.2f, -6.4f));

    protected override Vector2 FlameSpot(PartyRole role) => TeaElementalP3Assignments.FlameSpot(role);
    protected override Vector2 SwordSpot(PartyRole role) => TeaElementalP3Assignments.SwordSpot(role, state.RestrainingOrderDps, SwordStack());
    protected override Vector2 InitialNumberSpot(int number) => TeaElementalP3Assignments.InitialNumberSpot(number, state.BruteJusticeNorthWest);
    protected override Vector2 HeatStackSpot(PartyRole role) => TeaElementalP3Assignments.HeatStackSpot(role);
    protected override Vector2 EnumerationSpot(PartyRole role) => TeaElementalP3Assignments.EnumerationSpot(role, state.Enumerations);
}
