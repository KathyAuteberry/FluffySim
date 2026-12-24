using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UcobNative.NaelDivebombs.UcobNaelDivebombsScenario;

namespace AnoMech.Scenarios.UcobNative.NaelDivebombs;

public sealed class UcobNaelDivebombsAi : IScenarioAi<UcobNaelDivebombsState>
{
    public string Name => "Elemental – Tuufless";
    public string Group => "Elemental";

    private Vector2[] BaitSpots => [new(18.1f, -9.5f), SouthDragonDivesFirst ? new(-4f, 19.5f) : new(8f, 18.8f), new(-17.6f, 10.4f)];
    private Vector2[] NextHypernovaSpots => [new(13f, -15f), SouthDragonDivesFirst ? new(-9f, 17.5f) : new(-1f, 20f)];
    private bool SouthDragonDivesFirst => state.Dragons[1].Bearing == 180;

    private static readonly Vector2 OffTankAside = new(3.5f, -6f);

    private AiManager ai = null!;
    private UcobNaelDivebombsState state = null!;

    public void Run(UcobNaelDivebombsState stateParam, SimWorld world)
    {
        state = stateParam;
        ai = new AiManager(world, BotReaction.Read);
        StackInTheMiddleOffTankAside();
        BaitEachDivebombAtItsWall();
        if (state.MeteorFirst) SpreadForMeteorStream();
        StackAgainInTheMiddle();
    }

    private void One(float at, PartyRole role, Vector2 spot, bool sprint = false, BotReaction? reaction = null)
        => ai.Move(at, () => AiMove.ByRole((role, spot)), jitter: 0f, sprint: sprint, reaction: reaction);

    private void StackInTheMiddleOffTankAside() => ai.Move(0f, () => AiMove.ByRole(PerRole.All.Select(r =>
        (r, r == OffTank ? OffTankAside : Vector2.Zero)).ToArray()));

    private void BaitEachDivebombAtItsWall()
    {
        for (var i = 0; i < 3; i++)
        {
            One(BaitIconsAt[i] + 0.4f, state.Baits[i], BaitSpots[i]);
            var leaves = BaitIconsAt[i] + LockAfterIcon + 0.15f;
            if (i < NextHypernovaSpots.Length)
            {
                One(leaves, state.Baits[i], NextHypernovaSpots[i], reaction: BotReaction.None);
                One(HypernovasAt[i][1] + 0.1f, state.Baits[i], Vector2.Zero, sprint: true);
            }
            else if (!state.MeteorFirst) One(leaves, state.Baits[i], Vector2.Zero, sprint: true, reaction: BotReaction.Tight);
        }
    }

    private static Vector2 MeteorSpot(PartyRole role) => role switch
    {
        MainTank => UcobNativeSpawn.Polar2(90f, 6f),
        OffTank => OffTankAside,
        ShieldHealer => UcobNativeSpawn.Polar2(180f, 6f),
        MeleeDpsA => UcobNativeSpawn.Polar2(225f, 6f),
        MeleeDpsB => UcobNativeSpawn.Polar2(315f, 6f),
        PhysRangedDps => UcobNativeSpawn.Polar2(135f, 6f),
        CasterDps => UcobNativeSpawn.Polar2(270f, 6f),
        _ => Vector2.Zero,
    };

    private void SpreadForMeteorStream()
    {
        ai.Move(DivesAt[0] + DiveHitsAfter + 0.2f, () => AiMove.ByRole(PerRole.All.Where(r => r != state.Baits[2])
            .Select(r => (r, MeteorSpot(r))).ToArray()), jitter: 0.1f);
        One(BaitIconsAt[2] + LockAfterIcon + 0.15f, state.Baits[2], BaitSpots[2] * 0.6f, reaction: BotReaction.Tight);
    }

    private void StackAgainInTheMiddle() => ai.Move(FirstAttackAt + 0.2f, () => AiMove.ByRole(PerRole.All.Select(r =>
        (r, r == OffTank ? state.MeteorFirst ? OffTankAside : Vector2.Zero : Vector2.Zero)).ToArray()));
}
