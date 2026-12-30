using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.FruNative.ParadiseRegained.FruParadiseRegainedState;

namespace AnoMech.Scenarios.FruNative.ParadiseRegained;

public class FruParadiseRegainedAi : IScenarioAi<FruParadiseRegainedState>
{
    public virtual string Name => "Mana – Nukemaru";
    public virtual string Group => "Mana";

    private readonly bool polarizingOnly;
    private readonly float polarizingOffset;
    public FruParadiseRegainedAi(bool polarizingOnly = false, float polarizingOffset = 0f)
    {
        this.polarizingOnly = polarizingOnly;
        this.polarizingOffset = polarizingOffset;
    }

    protected FruParadiseRegainedState state = null!;

    public void Run(FruParadiseRegainedState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world, BotReaction.Read);
        if (!polarizingOnly)
        {
            if (state.RequireInvulnerability)
                world.Events.Add(13f, () =>
                {
                    BotActions.UseInvulnerability(world, PartyRole.MainTank);
                    BotActions.UseInvulnerability(world, PartyRole.OffTank);
                });
            ai.Move(0f, () => WaitAroundPandora(), deadline: TowerShowAt(0));
            ai.Move(TowerShowAt(0), () => HealersTakeTheFirstTower(), deadline: TowerHitAt(0));
            ai.Move(TowerShowAt(0), () => OthersTakeTheirSideOfTheFirstTower(), deadline: 13f);
            ai.Move(WingOrderShownAt, () => DodgeTheFirstCleave(), deadline: TowerHitAt(0));
            ai.Move(16f, () => HealersSprintToTheFarSide(), sprint: true, deadline: TowerHitAt(1));
            ai.Move(16f, () => CrossToTheSecondCleaveSpots(), deadline: TowerHitAt(1));
            ai.Move(20.8f, () => MainTankComesBackFromTheBuster(), deadline: TowerHitAt(2));
            ai.Move(22.8f, () => MainTankTurnsPandoraNorth(), deadline: 25f, reaction: BotReaction.Quick);
        }
        var offset = (polarizingOnly ? -29.35f : 0f) + polarizingOffset;
        ai.Move(polarizingOnly ? 0f : 22.8f, () => LineUpForPolarizing(), deadline: 30f + offset);
        if (!polarizingOnly) ai.Move(30.6f + offset, () => MainTankJoinsTheFirstLine(), deadline: LinesAimedAt(0) + offset);
        for (var round = 0; round < 4; round++)
        {
            var r = round;
            if (r > 0) ai.Move(LinesAt(r) - 1.4f + offset, () => ByRole(role => LineSpot(role, r, dodged: false)), jitter: 0f, arrivalTime: LinesAimedAt(r) + offset);
            ai.Move(LinesAt(r) + 0.1f + offset, () => ByRole(role => LineSpot(role, r, dodged: true)), jitter: 0f, arrivalTime: EchoAt(r) + offset);
        }
        ai.Move(53.4f + offset, () => MainTankTurnsPandoraNorth());
    }

    private static float LinesAimedAt(int round) => LinesAt(round) - 0.1f;

    private const float WingOrderShownAt = 8.5f;

    private static readonly Vector3 NorthOfPandora = new(0f, 0f, -6f);

    private IAiMove WaitAroundPandora() => ByRole(WaitingSpot);
    private IAiMove HealersTakeTheFirstTower() => ByRole(role => role.IsHealer() ? state.Rotate(FirstTowerSoak(role)) : null);
    private IAiMove OthersTakeTheirSideOfTheFirstTower() => ByRole(role => role.IsHealer() ? null : state.Rotate(FirstTowerSpot(role)));
    private IAiMove DodgeTheFirstCleave() => ByRole(role => state.Rotate(FirstWingSpot(role)));
    private IAiMove HealersSprintToTheFarSide() => ByRole(role => role.IsHealer() ? state.Rotate(SecondWingSpot(role)) : null);
    private IAiMove CrossToTheSecondCleaveSpots() => ByRole(role => role.IsHealer() ? null : state.Rotate(SecondWingSpot(role)));
    private IAiMove MainTankComesBackFromTheBuster() => MainTankTo(state.DarkFirst ? state.Rotate(new Vector3(0f, 0f, -4.5f)) : NorthOfPandora);
    private static IAiMove MainTankTurnsPandoraNorth() => MainTankTo(NorthOfPandora);
    private IAiMove LineUpForPolarizing() => ByRole(role => role == PartyRole.MainTank && !polarizingOnly ? null : LineSpot(role, 0, dodged: false));
    private static IAiMove MainTankJoinsTheFirstLine() => MainTankTo(LineSpot(PartyRole.MainTank, 0, dodged: false));

    private static IAiMove MainTankTo(Vector3 spot) => ByRole(role => role == PartyRole.MainTank ? spot : null);

    private static Vector3? WaitingSpot(PartyRole role) => role switch
    {
        PartyRole.MainTank => NorthOfPandora,
        PartyRole.OffTank => new(-3f, 0f, 2.5f),
        PartyRole.RegenHealer => new(-1.2f, 0f, 4.5f),
        PartyRole.ShieldHealer => new(1.2f, 0f, 4.5f),
        PartyRole.MeleeDpsA => new(-4.5f, 0f, 1f),
        PartyRole.MeleeDpsB => new(4.5f, 0f, 1f),
        PartyRole.PhysRangedDps => new(-3.5f, 0f, 5f),
        _ => new(3.5f, 0f, 5f),
    };

    protected float SafeSide => state.DarkFirst ? -1f : 1f;

    protected virtual Vector3 FirstTowerSoak(PartyRole role) => new(role == PartyRole.RegenHealer ? -0.9f : 0.9f, 0f, 7.3f);

    protected virtual Vector3 FirstTowerSpot(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(0f, 0f, -7f),
        PartyRole.OffTank => new(-3.5f, 0f, 2f),
        PartyRole.MeleeDpsA => new(-4.6f, 0f, 3.3f),
        PartyRole.MeleeDpsB => new(3.2f, 0f, 2f),
        PartyRole.PhysRangedDps => new(0.8f, 0f, 1.3f),
        _ => new(-1.5f, 0f, 2.2f),
    };

    protected virtual Vector3 FirstWingSpot(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(0f, 0f, -7f),
        PartyRole.OffTank => state.DarkFirst ? new(-1.8f, 0f, 1.1f) : new(14.2f, 0f, 8.2f),
        PartyRole.RegenHealer => new(SafeSide * 0.8f, 0f, 7.5f),
        PartyRole.ShieldHealer => new(SafeSide * 1.8f, 0f, 7.5f),
        PartyRole.MeleeDpsA => new(SafeSide * 7.2f, 0f, -1.4f),
        PartyRole.MeleeDpsB => new(SafeSide * 7.9f, 0f, -1.7f),
        PartyRole.PhysRangedDps => new(SafeSide * 7f, 0f, -2.4f),
        _ => new(SafeSide * 7.8f, 0f, -2.6f),
    };

    protected virtual Vector3 SecondWingSpot(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(0f, 0f, state.DarkFirst ? -15f : -2f),
        PartyRole.OffTank => state.DarkFirst ? new(-1.8f, 0f, 1.1f) : new(8.6f, 0f, 5.5f),
        PartyRole.RegenHealer => new(SafeSide * (state.DarkFirst ? 1.3f : 2.2f), 0f, state.DarkFirst ? -7.6f : -8.8f),
        PartyRole.ShieldHealer => new(SafeSide * (state.DarkFirst ? 2.9f : 3.2f), 0f, state.DarkFirst ? -7.6f : -9.4f),
        PartyRole.MeleeDpsA => new(SafeSide * -6.4f, 0f, -5.7f),
        PartyRole.MeleeDpsB => new(SafeSide * -5f, 0f, -5.4f),
        PartyRole.PhysRangedDps => new(SafeSide * 6.2f, 0f, -5.2f),
        _ => new(SafeSide * 7.4f, 0f, -4.6f),
    };

    public static int? AssignedTower(FruParadiseRegainedState state, PartyRole role) => role switch
    {
        PartyRole.RegenHealer or PartyRole.ShieldHealer => 0,
        PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => state.EastSecond == state.DarkFirst ? 1 : 2,
        PartyRole.PhysRangedDps or PartyRole.CasterDps => state.EastSecond == state.DarkFirst ? 2 : 1,
        _ => null,
    };

    private static int BaitOrder(PartyRole role) => role switch
    {
        PartyRole.MainTank or PartyRole.OffTank => 0,
        PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => 1,
        PartyRole.PhysRangedDps or PartyRole.CasterDps => 2,
        _ => 3,
    };

    private static bool StartsWest(PartyRole role)
        => role is PartyRole.MainTank or PartyRole.RegenHealer or PartyRole.MeleeDpsA or PartyRole.PhysRangedDps;

    private static Vector3 LineSpot(PartyRole role, int round, bool dodged)
    {
        var order = BaitOrder(role);
        var crossed = dodged ? order <= round : order < round;
        var sign = StartsWest(role) != crossed ? -1f : 1f;
        if (!dodged)
        {
            var depth = order == round ? 4f : 6f;
            return new Vector3(sign * depth, 0f, depth);
        }
        var next = order == Math.Min(round + 1, 3);
        return new Vector3(sign * (next ? 0.6f : 1.8f), 0f, next ? 6.2f : 8.5f);
    }

    private static IAiMove ByRole(Func<PartyRole, Vector3?> at)
        => AiMove.Create(Enum.GetValues<PartyRole>().Select(role => at(role) is { } p ? new Vector2(p.X, p.Z) : (Vector2?)null).ToArray()).NaturalOrder();
}

public sealed class FruParadiseRegainedElementalAi(bool polarizingOnly = false, float polarizingOffset = 0f)
    : FruParadiseRegainedAi(polarizingOnly, polarizingOffset)
{
    public override string Name => "Elemental – Evansith (ranged left, melee right)";
    public override string Group => "Elemental";

    public static int? FixedTower(FruParadiseRegainedState state, PartyRole role) => role switch
    {
        PartyRole.RegenHealer or PartyRole.ShieldHealer => 0,
        PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => state.EastSecond ? 1 : 2,
        PartyRole.PhysRangedDps or PartyRole.CasterDps => state.EastSecond ? 2 : 1,
        _ => null,
    };

    protected override Vector3 FirstTowerSpot(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(-1.2f, 0f, 2.4f),
        PartyRole.OffTank => new(1.2f, 0f, 2.4f),
        _ => SpreadSouth(role),
    };

    protected override Vector3 FirstWingSpot(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(SafeSide * 6.0622f, 0f, -3.5f),
        PartyRole.OffTank => state.DarkFirst ? new(0f, 0f, 1.7f) : new(7f, 0f, 7f),
        PartyRole.RegenHealer or PartyRole.ShieldHealer => FirstTowerSoak(role),
        _ => state.DarkFirst ? SpreadSouth(role) : TuckedUnderPandora(role),
    };

    protected override Vector3 SecondWingSpot(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(0f, 0f, state.DarkFirst ? -10f : -1.6f),
        PartyRole.OffTank => state.DarkFirst ? new(-6f, 0f, 3.5f) : new(8.7f, 0f, 5f),
        PartyRole.RegenHealer => new(-1f, 0f, state.DarkFirst ? -3.2f : -7.7f),
        PartyRole.ShieldHealer => new(1f, 0f, state.DarkFirst ? -3.2f : -7.7f),
        PartyRole.MeleeDpsA => new(5f, 0f, -5.2f),
        PartyRole.MeleeDpsB => new(6.4f, 0f, -5.4f),
        PartyRole.PhysRangedDps => new(-5f, 0f, -5.2f),
        _ => new(-6.4f, 0f, -5.4f),
    };

    private static Vector3 SpreadSouth(PartyRole role) => role switch
    {
        PartyRole.MeleeDpsA => new(4.5f, 0f, 5.5f),
        PartyRole.MeleeDpsB => new(4.8f, 0f, 5.7f),
        PartyRole.PhysRangedDps => new(-4.5f, 0f, 5.5f),
        _ => new(-4.8f, 0f, 5.7f),
    };

    private static Vector3 TuckedUnderPandora(PartyRole role)
        => new(role is PartyRole.MeleeDpsA or PartyRole.MeleeDpsB ? 1.2f : -1.2f, 0f, role is PartyRole.MeleeDpsA or PartyRole.PhysRangedDps ? 2.4f : 2.8f);
}
