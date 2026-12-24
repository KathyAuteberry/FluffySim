using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UcobNative.Blackfire.UcobBlackfireScenario;

namespace AnoMech.Scenarios.UcobNative.Blackfire;

public sealed class UcobBlackfireAi : UcobTrioAi<UcobBlackfireState>
{
    protected override void Play()
    {
        StackInTheMiddle();
        RunTowardNaelAheadOfLiquidHell();
        TanksAndHealersLeftDpsRight();
        MarkedStackOppositeNaelOthersBesideTheirTowers();
        EnterTowersOnTheSecondHypernova();
        GatherInTheMiddle();
    }

    private Vector2 North(Vector2 spot) => UcobNativeSpawn.RotateFromNorth(spot, State.NaelBearing);

    private static bool GoesLeft(PartyRole role) => role is MainTank or OffTank or RegenHealer or ShieldHealer;

    private void StackInTheMiddle()
    {
        Place(0f, r => r == MainTank ? new(0f, -5f) : new(0f, 2f), jitter: 1f);
        Place(UcobTrio.VanishAt + 0.1f, _ => Vector2.Zero);
    }

    private void RunTowardNaelAheadOfLiquidHell() => Place(LiquidHellsAt[0] + 0.15f, _ => North(new(0f, -19.5f)), reaction: BotReaction.Quick);

    private void TanksAndHealersLeftDpsRight()
    {
        Place(LiquidHellsAt[3] + 0.1f, r => North(new(GoesLeft(r) ? -12f : 12f, -16f)), reaction: BotReaction.Quick);
        Place(LiquidHellsAt[4] + 0.15f, r => North(new(GoesLeft(r) ? -18.5f : 18.5f, -5f)), reaction: BotReaction.Quick);
    }

    private int TowerOf(PartyRole role)
    {
        if (State.Marked.Contains(role)) return -1;
        if (role is MainTank or OffTank) return 3;
        if (role is RegenHealer or ShieldHealer) return 2;
        return role == PerRole.All.First(r => r >= MeleeDpsA && !State.Marked.Contains(r)) ? 0 : 1;
    }

    private static Vector2 Tower(int index) => UcobNativeSpawn.Polar2(45f + 90f * index, TowerRadius);

    private static Vector2 Beside(int tower) => tower switch
    {
        0 => new(16f, -8.5f), 1 => new(16f, 6f), 2 => new(-16f, 6f), _ => new(-16f, -8.5f),
    };

    private void MarkedStackOppositeNaelOthersBesideTheirTowers()
    {
        Place(StackIconsAt + 0.4f, r => TowerOf(r) is var t && t >= 0 ? North(Beside(t)) : North(new(GoesLeft(r) ? -8f : 8f, 12f)), reaction: BotReaction.Tight);
        Place(StackIconsAt + 1.5f, r => State.Marked.Contains(r) ? North(new(0f, 9f)) : null, reaction: BotReaction.Prepared);
        Place(HypernovasAt[0] + 0.2f, r => State.Marked.Contains(r) ? North(new(0f, 17f)) : null, reaction: BotReaction.Tight);
    }

    private void EnterTowersOnTheSecondHypernova()
        => Place(HypernovasAt[1] + 0.2f, r => TowerOf(r) is var t && t >= 0 ? North(Tower(t)) : null, reaction: BotReaction.Quick);

    private void GatherInTheMiddle()
    {
        Place(StackHitsAt + 0.3f, r => State.Marked.Contains(r) ? North(new(6.5f, 16.5f)) : null, reaction: BotReaction.Tight);
        Place(TowersAt + UcobTrio.TowerCastSeconds + 0.1f, r => TowerOf(r) is var t && t >= 0 ? North(Tower(t) * 0.1f) : North(new(0.5f, 1f)), reaction: BotReaction.None);
    }
}
