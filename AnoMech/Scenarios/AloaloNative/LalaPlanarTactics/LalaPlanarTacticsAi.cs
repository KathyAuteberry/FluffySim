using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.LalaPlanarTactics;

public sealed class LalaPlanarTacticsAi : IScenarioAi<LalaPlanarTacticsState>
{
    public string Name => "JP – game8";
    public string Group => "JP";

    private enum Lane { ThreeDownTheFarColumn, OneAlongTheNearRow, TwoAlongTheMiddleRow, TwoAlongTheFarRow }

    private static readonly IReadOnlyDictionary<Lane, (Vector2 Start, Vector2 Heading)> LanesWithTheNorthWestMissing = new Dictionary<Lane, (Vector2, Vector2)>
    {
        [Lane.ThreeDownTheFarColumn] = (new(7.6f, -12.6f), new(0f, 1f)),
        [Lane.OneAlongTheNearRow] = (new(-13.3f, -7.9f), new(1f, 0f)),
        [Lane.TwoAlongTheMiddleRow] = (new(-13.7f, -2.6f), new(1f, 0f)),
        [Lane.TwoAlongTheFarRow] = (new(-16.1f, 6.5f), new(1f, 0f)),
    };
    private static readonly float[] TurnsBeforeTheMarch = [0.4f, 0.2f, 0.05f];

    private LalaPlanarTacticsState state = null!;
    private SimWorld world = null!;

    public void Run(LalaPlanarTacticsState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.3f, () => AiMove.ByRole((MainTank, new(0f, -4f)), (PhysRangedDps, new(4f, 0f)), (RegenHealer, new(0f, 4f)), (MeleeDpsA, new(-4f, 0f))), jitter: 0f);
        ai.Move(15f, OnTheStartOfYourLane, jitter: 0f);
        ai.Move(LalaPlanarTacticsScenario.MarchStarts + 5.5f, AtTheEndOfYourLane, jitter: 0f);
        foreach (var before in TurnsBeforeTheMarch)
            world.Events.Add(LalaPlanarTacticsScenario.MarchStarts - before, FaceSoTheTurnedMarchRunsDownYourLane);
    }

    private Lane LaneOf(PartyRole role)
    {
        switch (state.Stacks[role])
        {
            case 3: return Lane.ThreeDownTheFarColumn;
            case 1: return Lane.OneAlongTheNearRow;
        }
        var twos = LalaPlanarTacticsState.Seats.Where(r => state.Stacks[r] == 2).ToList();
        var one = LalaPlanarTacticsState.Seats.First(r => state.Stacks[r] == 1);
        bool Targeted(PartyRole r) => state.SurgeTargets.Contains(r);
        var middle = Targeted(one) ? twos.FirstOrDefault(r => !Targeted(r), twos[0]) : twos.FirstOrDefault(Targeted, twos[0]);
        return role == middle ? Lane.TwoAlongTheMiddleRow : Lane.TwoAlongTheFarRow;
    }

    private (Vector2 Start, Vector2 Heading) LaneFor(PartyRole role)
    {
        var (start, heading) = LanesWithTheNorthWestMissing[LaneOf(role)];
        return (LalaPlanarTacticsState.Turn(start, state.MissingCorner), LalaPlanarTacticsState.Turn(heading, state.MissingCorner));
    }

    private IAiMove OnTheStartOfYourLane() => AiMove.ByRole([.. LalaPlanarTacticsState.Seats.Select(r => (r, LaneFor(r).Start))]);

    private IAiMove AtTheEndOfYourLane() => AiMove.ByRole([.. LalaPlanarTacticsState.Seats.Select(r =>
    {
        var (start, heading) = LaneFor(r);
        return (r, start + heading * LalaPlanarTacticsScenario.MarchLength);
    })]);

    private void FaceSoTheTurnedMarchRunsDownYourLane()
    {
        foreach (var role in LalaPlanarTacticsState.Seats)
        {
            if (world.Party.Get(role) is not { } member || !world.Party.IsBotDriven(member)) continue;
            var heading = LaneFor(role).Heading;
            member.SetRotation(MathF.Atan2(heading.X, heading.Y) - state.MarchQuarters(role) * MathF.PI / 2f);
        }
    }
}
