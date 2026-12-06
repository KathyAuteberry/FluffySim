using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UcobNative.HeavensfallIntermission.UcobHeavensfallScenario;

namespace AnoMech.Scenarios.UcobNative.HeavensfallIntermission;

public sealed class UcobHeavensfallAi : IScenarioAi<UcobHeavensfallState>
{
    public string Name => "Elemental – Tuufless";
    public string Group => "Elemental";

    private static readonly Dictionary<PartyRole, (float Bearing, float Radius)> BetweenCardinalCones = new()
    {
        [MainTank] = (292.5f, 8f), [OffTank] = (22.5f, 8f), [RegenHealer] = (202.5f, 16f), [ShieldHealer] = (157.5f, 16f),
        [MeleeDpsA] = (247.5f, 8f), [MeleeDpsB] = (112.5f, 8f), [PhysRangedDps] = (247.5f, 15.5f), [CasterDps] = (112.5f, 15.5f),
    };

    private static readonly Dictionary<PartyRole, (float Bearing, float Radius)> BetweenOtherCones = new()
    {
        [MainTank] = (315f, 8f), [OffTank] = (45f, 8f), [RegenHealer] = (225f, 16f), [ShieldHealer] = (135f, 16f),
        [MeleeDpsA] = (270f, 8f), [MeleeDpsB] = (90f, 8f), [PhysRangedDps] = (270f, 15.5f), [CasterDps] = (90f, 15.5f),
    };

    private AiManager ai = null!;
    private UcobHeavensfallState state = null!;

    public void Run(UcobHeavensfallState stateParam, SimWorld world)
    {
        state = stateParam;
        ai = new AiManager(world);
        TanksInTheNorthLinksPartyInTheSouthLink();
        FanOutBetweenTheFirstCones();
        RotateAwayFromSouthIfTheSecondConesDiffer();
        LeaveTheOffTankAloneInTheNorth();
    }

    private Dictionary<PartyRole, (float Bearing, float Radius)> Fan
        => state.FirstBurstOnTheCardinals ? BetweenCardinalCones : BetweenOtherCones;

    private static float AwayFromSouth(PartyRole role, float bearing) => role == OffTank || bearing is > 0f and < 180f ? bearing - 22.5f : bearing + 22.5f;

    private void TanksInTheNorthLinksPartyInTheSouthLink() => ai.Move(0f, () => AiMove.ByRole(PerRole.All.Select(r =>
        (r, r switch { MainTank => new Vector2(-7.57f, -4.38f), OffTank => new Vector2(7.57f, -4.38f), _ => new Vector2(0f, 8.75f) })).ToArray()), jitter: 0.2f);

    private void FanOutBetweenTheFirstCones() => ai.Move(HitAt + 1.2f, () => AiMove.ByRole(Fan.Select(f =>
        (f.Key, UcobNativeSpawn.Polar2(f.Value.Bearing, f.Value.Radius))).ToArray()), jitter: 0.2f);

    private void RotateAwayFromSouthIfTheSecondConesDiffer() => ai.Move(SecondBurstAt + 0.4f, () => AiMove.ByRole(Fan.Where(_ => state.FirstBurstOnTheCardinals != state.SecondBurstOnTheCardinals).Select(f =>
        (f.Key, UcobNativeSpawn.Polar2(AwayFromSouth(f.Key, f.Value.Bearing), f.Value.Radius))).ToArray()), jitter: 0.2f);

    private void LeaveTheOffTankAloneInTheNorth() => ai.Move(SecondBurstAt + BurstHitsAfter + 0.1f, () => AiMove.ByRole(PerRole.All
        .Where(r => r != OffTank).Select(r => (r, new Vector2(r is MainTank or RegenHealer or MeleeDpsA or PhysRangedDps ? -6f : 6f, 4f))).ToArray()));
}
