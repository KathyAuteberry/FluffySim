using System;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.FruNative.DiamondDust;

// Kanabin (Evansith colour pairs): supports start on the cardinals and DPS on the intercardinals,
// each sharing a waymark colour with one neighbour (MT/R1 red, ST/R2 yellow, H2/M2 blue, H1/M1
// purple). Marked players drop in line with the waymarks the first circles are not on, unmarked
// bait in line with those they are on, so supports step anticlockwise and DPS clockwise to their
// colour's other waymark when they must. Red/purple knock back west, yellow/blue east, and after
// the knockback the groups go on as upstream's partner swap, which is the same strat.
public sealed class FruDiamondDustElementalAi : IScenarioAi<FruDiamondDustState>
{
    public string Name => "Elemental – Kanabin (colour pairs)";
    public string Group => "Elemental";
    private SimWorld world = null!;
    private FruDiamondDustState state = null!;

    public void Run(FruDiamondDustState stateParam, SimWorld worldParam)
    {
        world = worldParam;
        state = stateParam;
        state.PartnerSwapContinuation = true;
        world.Events.Add(0f, () =>
        {
            foreach (var role in Enum.GetValues<PartyRole>()) Move(role, FruDiamondDustState.At(ClockSector(role), 8f), BotReaction.Read);
        });
        world.Events.Add(16.3f, () => MoveSpreads(state.Axe ? 19f : 3f, state.Axe ? 17f : 1f));
        world.Events.Add(21.8f, () => { if (!state.Axe) MoveStonesOut(); });
        world.Events.Add(22.06f, () => { if (state.Axe) MoveConeBaitsIn(); });
        world.Events.Add(22.6f, () => { if (!state.Axe) MoveConeBaitsIn(); });
        world.Events.Add(24.36f, MoveStoneKnockbackGroups);
        world.Events.Add(24.81f, MoveKnockbackGroups);
    }

    public static int ClockSector(PartyRole role) => role switch
    {
        MainTank => 0, PhysRangedDps => 7, OffTank => 2, CasterDps => 1,
        ShieldHealer => 4, MeleeDpsB => 3, RegenHealer => 6, MeleeDpsA => 5,
        _ => throw new ArgumentOutOfRangeException(nameof(role)),
    };

    public static bool WestGroup(PartyRole role) => role is MainTank or PhysRangedDps or RegenHealer or MeleeDpsA;

    public static int AdjustedSector(FruDiamondDustState state, PartyRole role)
    {
        var circlesOnCardinals = state.FirstIcicleAxis % 2 == 0;
        var wantsCardinal = circlesOnCardinals != state.HasStone(role);
        var sector = ClockSector(role);
        var onCardinal = sector % 2 == 0;
        if (wantsCardinal == onCardinal) return sector;
        return (sector + (onCardinal ? 7 : 1)) % 8;
    }

    public static Vector3 KnockbackPosition(FruDiamondDustState state, PartyRole role)
    {
        var west = state.FirstIcicleAxis is >= 1 and <= 3 ? state.FirstIcicleAxis + 4 : state.FirstIcicleAxis;
        return FruDiamondDustState.At(west + (WestGroup(role) ? 0 : 4), 6f);
    }

    private void MoveSpreads(float stoneRadius, float coneRadius)
    {
        foreach (var role in Enum.GetValues<PartyRole>())
            Move(role, FruDiamondDustState.At(AdjustedSector(state, role), state.HasStone(role) ? stoneRadius : coneRadius), BotReaction.Read);
    }

    private void MoveStonesOut()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
            if (state.HasStone(role)) Move(role, FruDiamondDustState.At(AdjustedSector(state, role), 8f), BotReaction.Read);
    }

    private void MoveConeBaitsIn()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
            if (!state.HasStone(role)) Move(role, FruDiamondDustState.At(AdjustedSector(state, role), 3f), state.Axe ? BotReaction.Tight : BotReaction.Read);
    }

    private void MoveStoneKnockbackGroups()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
            if (state.HasStone(role)) Move(role, KnockbackPosition(state, role), state.Axe ? BotReaction.Tight : BotReaction.Prepared);
    }

    private void MoveKnockbackGroups()
    {
        foreach (var role in Enum.GetValues<PartyRole>()) Move(role, KnockbackPosition(state, role), BotReaction.Prepared);
    }

    private void Move(PartyRole role, Vector3 position, BotReaction reaction)
    {
        if (world.Party.Get(role) is { } member && world.Party.IsBotDriven(member)) world.BotMovement.Move(member, position, reaction: reaction);
    }
}
