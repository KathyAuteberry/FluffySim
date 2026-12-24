using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.TeaNative.AlexanderPrime;

public sealed class TeaAlexanderPrimeAi : TeaAlexanderPrimePartyAi
{
    public override string Name => "Mana – 3/4 fixed";
    public override string Group => "Mana";

    protected override PartyRole FirstHeatTank => MainTank;
    protected override PartyRole SecondHeatTank => OffTank;
    protected override PartyRole JumpTank => MainTank;
    protected override Vector2 CardinalOrbDot => new(18.0f, -0.4f);
    protected override Vector2 IntercardinalOrbDot => new(13.0f, 12.9f);
    protected override IReadOnlyList<Vector2> CrystalBox { get; } = [new(5.4f, -17.6f), new(-5.4f, -17.6f), new(-5.2f, -7.0f), new(5.2f, -7.0f)];
    protected override Vector2 AfterFirstFlame => new(-1f, 0f);
    protected override Vector2 AfterSecondFlame => new(-2f, -17f);

    protected override Vector2 OpenerSpot(PartyRole role) => role switch
    {
        MainTank => new(0f, 6.1f),
        OffTank => new(-6.6f, -1.0f),
        RegenHealer => new(-0.7f, -6.0f),
        ShieldHealer => new(-2.3f, -7.6f),
        MeleeDpsA => new(-3.9f, -7.3f),
        MeleeDpsB => new(1.1f, -7.6f),
        PhysRangedDps => new(0.5f, -5.9f),
        _ => new(2.2f, -8.4f),
    };

    protected override Vector2 SecondSetSpot(PartyRole role) => role switch
    {
        OffTank => new(-0.4f, 6.2f),
        MainTank => new(7.8f, -2.2f),
        _ => OpenerSpot(role),
    };

    protected override void SwapTanksAfterTheFirstSpears()
    {
        Go(MainTank, new Vector2(-0.3f, -5.6f));
        Go(OffTank, new Vector2(0.6f, 4.8f));
    }

    protected override void SwapTanksAfterTheSecondSpears() => Go(OffTank, new Vector2(-0.7f, -7.0f));

    protected override Vector2 FlameSpot(PartyRole role) => TeaManaP3Assignments.FlameSpot(role);
    protected override Vector2 SwordSpot(PartyRole role) => TeaManaP3Assignments.SwordSpot(role, state);
    protected override Vector2 InitialNumberSpot(int number) => TeaManaP3Assignments.InitialNumberSpot(number);
    protected override Vector2 HeatStackSpot(PartyRole role) => MidRing(role);
    protected override Vector2 EnumerationSpot(PartyRole role) => TeaManaP3Assignments.EnumerationSpot(role, state.Enumerations);
}
