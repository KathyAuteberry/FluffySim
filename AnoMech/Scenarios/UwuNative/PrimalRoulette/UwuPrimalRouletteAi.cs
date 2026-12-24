using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UwuNative.PrimalRoulette.UwuPrimalRouletteScenario;

namespace AnoMech.Scenarios.UwuNative.PrimalRoulette;

public sealed class UwuPrimalRouletteAi : IScenarioAi<UwuPrimalRouletteState>
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["TankLimitBreakForUltima"] = "Ultima: tank LB3 ({action}) now",
    };

    private const float BotLimitBreakAt = UltimaAt + 2f;
    private const float GroupJitter = 0.2f;
    private static readonly Vector2 SouthWestOfUltima = new(-4.4f, 4.4f);
    private static readonly Vector2 SouthEastOfUltima = new(4.4f, 4.4f);
    private static readonly Vector2 SouthWestOrbs = new(-8f, 8f);
    private static readonly Vector2 SouthEastOrbs = new(8f, 8f);
    private static readonly Vector2 NorthWestOrbs = new(-8f, -8f);
    private static readonly Vector2 NorthEastOrbs = new(8f, -8f);
    private static readonly Vector2 North = new(0f, -17f);
    private static readonly Vector2 NorthWestCorner = new(-12.5f, -12.5f);
    private static readonly Vector2 NorthWestOfTheWeights = new(-8.5f, -14f);
    private static readonly Vector2 JustOutsideTheWheel = new(0f, -10.3f);
    private static readonly Vector2 InsideTheWheel = new(0f, -6f);

    private SimWorld world = null!;
    private AiManager ai = null!;

    public void Run(UwuPrimalRouletteState state, SimWorld worldParam)
    {
        world = worldParam;
        ai = new AiManager(world, BotReaction.Read);

        ai.Order(UltimaAt, UltimaAt + 4.8f, TankLimitBreakForUltima);
        world.Events.Add(BotLimitBreakAt, BotTankLimitBreak);
        ai.Move(9f, TanksSouthWestOthersSouthEastForTheKnockback, arrivalTime: AethericBoomAt + 2.5f);
        ai.Move(19.9f, TakeTheSouthernOrbs, arrivalTime: OrbsAt + 1f);
        ai.Move(23.7f, TakeTheNorthernOrbs, sprint: true, deadline: OrbsAt + 6f);
        ai.Move(29f, GatherNorth, GroupJitter, arrivalTime: ViscousAt);
        for (var i = 0; i < PrimalsAt.Length; i++)
        {
            switch (state.Order[i])
            {
                case UwuPrimal.Garuda: DodgeGaruda(PrimalsAt[i]); break;
                case UwuPrimal.Ifrit: DodgeIfrit(PrimalsAt[i]); break;
                case UwuPrimal.Titan: DodgeTitan(PrimalsAt[i]); break;
            }
        }
    }

    private void DodgeGaruda(float at)
    {
        ai.Move(at + 4.3f, WaitJustOutsideTheWickedWheel, GroupJitter, deadline: at + WickedWheelAfter + 2.7f);
        ai.Move(at + WickedWheelAfter + 3.1f, EnterTheWickedWheel, GroupJitter, deadline: at + WickedTornadoAfter - 0.7f);
        ai.Move(at + GarudaLeavesAfter + 0.1f, GatherNorthAwayFromTheFeathers, GroupJitter, deadline: at + FeatherRainAfter + 1f);
    }

    private void DodgeIfrit(float at)
    {
        ai.Move(at + EruptionAfter + 0.1f, RunToTheNorthWestCorner, GroupJitter, sprint: true, deadline: at + EruptionAfter + 3f);
        ai.Move(at + HellfireAfter + 4f, GatherNorth, GroupJitter);
    }

    private void DodgeTitan(float at)
    {
        ai.Move(at + WeightsAfter[0] + 0.1f, StepNorthWest, GroupJitter, deadline: at + WeightsAfter[1]);
        ai.Move(at + WeightsAfter[1] + 0.1f, StepBackNorth, GroupJitter, deadline: at + WeightsAfter[2]);
        ai.Move(at + WeightsAfter[2] + 0.8f, StepNorthWest, GroupJitter, sprint: true, deadline: at + WeightsAfter[2] + 3f);
        ai.Move(at + EarthenFuryAfter + 4f, GatherNorth, GroupJitter);
    }

    private void TankLimitBreakForUltima()
    {
        if (world.Party.PlayerRole == PartyRole.MainTank) BotActions.ExpectLimitBreak(world, PartyRole.MainTank, 3);
    }

    private void BotTankLimitBreak()
    {
        if (world.Party.Get(PartyRole.MainTank) is { } tank && world.Party.IsBotDriven(tank)) world.Party.UseLimitBreak(PartyRole.MainTank);
    }

    private static IAiMove TanksSouthWestOthersSouthEastForTheKnockback() => TanksAndOthers(SouthWestOfUltima, SouthEastOfUltima);
    private static IAiMove TakeTheSouthernOrbs() => TanksAndOthers(SouthWestOrbs, SouthEastOrbs);
    private static IAiMove TakeTheNorthernOrbs() => TanksAndOthers(NorthWestOrbs, NorthEastOrbs);
    private static IAiMove GatherNorth() => AiMove.All(North);
    private static IAiMove GatherNorthAwayFromTheFeathers() => AiMove.All(North);
    private static IAiMove WaitJustOutsideTheWickedWheel() => AiMove.All(JustOutsideTheWheel);
    private static IAiMove EnterTheWickedWheel() => AiMove.All(InsideTheWheel);
    private static IAiMove RunToTheNorthWestCorner() => AiMove.All(NorthWestCorner);
    private static IAiMove StepNorthWest() => AiMove.All(NorthWestOfTheWeights);
    private static IAiMove StepBackNorth() => AiMove.All(North);

    private static IAiMove TanksAndOthers(Vector2 tanks, Vector2 others)
        => AiMove.Create(tanks, tanks, others, others, others, others, others, others).NaturalOrder();
}
