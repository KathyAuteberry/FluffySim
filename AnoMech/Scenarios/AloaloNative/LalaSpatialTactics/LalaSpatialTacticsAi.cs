using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.AloaloNative.LalaSpatialTactics;

public sealed class LalaSpatialTacticsAi : IScenarioAi<LalaSpatialTacticsState>
{
    public string Name => "JP – game8";
    public string Group => "JP";

    private const float IntoTheSafeQuarter = 4.5f;

    private LalaSpatialTacticsState state = null!;

    public void Run(LalaSpatialTacticsState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.3f, () => InTheMiddleRow(FirstColumn), jitter: 0f);
        ai.Move(LalaSpatialTacticsScenario.FireAt(3) + 0.3f, () => InTheMiddleRow(SecondColumn), jitter: 0f);
        ai.Move(LalaSpatialTacticsScenario.FireAt(6) + 0.3f, () => InTheMiddleRow(ThirdColumn), jitter: 0f);
        ai.Move(LalaSpatialTacticsScenario.FireAt(9) + 0.3f, IntoTheSafeQuarterOfTheBlight, jitter: 0f);
    }

    private int CrossesToTake(PartyRole role) => state.Stacks[role] - 1;

    private static float FirstColumn(int crosses) => crosses switch { 0 => 0f, 1 => 16f, _ => -8f };
    private static float SecondColumn(int crosses) => crosses switch { 0 => 8f, 1 => 16f, _ => -8f };
    private static float ThirdColumn(int crosses) => crosses switch { 0 => 8f, 1 => 16f, 2 => -8f, _ => -16f };

    private IAiMove InTheMiddleRow(Func<int, float> column) => AiMove.ByRole([.. LalaSpatialTacticsState.Seats.Select(r =>
        (r, state.Oriented(new Vector2(column(CrossesToTake(r)), CrossesToTake(r) == 3 ? 2f : -2f))))]);

    private IAiMove IntoTheSafeQuarterOfTheBlight()
    {
        var safe = new Vector2(MathF.Sin(state.Blight.SafeFacing), MathF.Cos(state.Blight.SafeFacing)) * IntoTheSafeQuarter;
        var across = new Vector2(safe.Y, -safe.X) / IntoTheSafeQuarter;
        var seats = LalaSpatialTacticsState.Seats;
        return AiMove.ByRole((seats[0], safe - across * 0.5f), (seats[1], safe + across * 0.5f), (seats[2], safe - across * 1.5f), (seats[3], safe + across * 1.5f));
    }
}
