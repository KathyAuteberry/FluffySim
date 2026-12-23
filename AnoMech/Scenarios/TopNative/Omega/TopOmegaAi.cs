using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios.Top;

namespace AnoMech.Scenarios.TopNative.Omega;

public sealed class TopOmegaAi : ILearnTexts, IScenarioAi<TopOmegaState>
{
    public string Name => "Elemental – Tuufless";
    public string Group => "Elemental";

    private static readonly Sign[] MarkerSigns =
        [Sign.Triangle, Sign.Cross, Sign.Attack1, Sign.Attack2, Sign.Ignore1, Sign.Bind1, Sign.Bind2, Sign.Ignore2];

    private TopOmegaState state = null!;

    private RoleList? helloWorld1;

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["InitialPositions"] = "Take your starting spot: {where}",
        ["Dodge"] = "Dodge to safety: {where}",
        ["HelloWorld1Pos"] = "Take your first Hello World spot: {where}",
        ["GatherMiddle"] = "Gather in the middle: {where}",
        ["HelloWorld2Pos"] = "Take your second Hello World spot: {where}",
        ["StepInAfterTethers"] = "Step in after the tethers: {where}",
    };

    public float ReachFor(string label) => label switch
    {
        "Dodge" => 0.8f,
        "HelloWorld1Pos" or "GatherMiddle" or "HelloWorld2Pos" => 0.5f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    public void Run(TopOmegaState s, SimWorld world)
    {
        state = s;
        helloWorld1 = solveHelloWorld1(world.Party);
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0f, InitialPositions, deadline: 19.9f);
        ai.Move(20f, Dodge(0), arrivalTime: 24f);
        ai.Move(24f, Dodge(1), arrivalTime: 28f);
        ai.Automarker(28f, () => HelloWorldMarkers(helloWorld1?.List));
        ai.Move(32f, HelloWorld1Pos, jitter: 0.1f, arrivalTime: 41f);
        ai.Automarker(47f, () => HelloWorldMarkers(state.HelloWorld2));
        ai.Move(48f, GatherMiddle, jitter: 0f, deadline: 52.9f);
        ai.Move(53f, HelloWorld2Pos, arrivalTime: 57f);
        ai.Move(57.7f, StepInAfterTethers, arrivalTime: 58.9f);
        ai.Move(62f, InitialPositions, deadline: 68f);
        ai.KeepTethers(new TetherDuty(TopConstants.TetherId.PassableTether, 48f, 57.5f)
        {
            Holders = TetherHolders,
            GrabbedBy = 53f,
            Spot = (role, _) => (world.Events.Elapsed < 53f ? GatherMiddle() : HelloWorld2Pos())[(int)role]!.Value,
            StillWorksAt = (_, spot) => spot.Length() <= 19.5f,
        });
    }

    private IReadOnlyList<PartyRole> TetherHolders() => state.HelloWorld2 is { } order ? [order[2], order[3]] : [];

    private IAiMove InitialPositions()
    {
        return AiMove.Create(
            new(-2.10f, -5.08f),
            new(2.10f, -5.08f),
            new(-0.7f, 5.7f),
            new(-0.7f, 6.5f),
            new(-0.7f, 7.3f),
            new(0.7f, 5.7f),
            new(0.7f, 6.5f),
            new(0.7f, 7.3f)
        ).NaturalOrder();
    }

    private Func<IAiMove> Dodge(int attack)
    {
        return () => AiMove.All(new(0, -1f))
                           .ApplyPositions(
                               AdjustSafeCardinal(attack),
                               AdjustSafeSpot(attack)
                           );
    }

    private Dictionary<PartyRole, Sign> HelloWorldMarkers(IReadOnlyList<PartyRole>? list)
    {
        if (list == null) return [];
        return Enumerable.Range(0, 8).ToDictionary(i => list[i], i => MarkerSigns[i]);
    }

    private IAiMove HelloWorld1Pos()
    {
        return AiMove.Create(
            new(9.7f, -3f),
            new(1.8f, 9.4f),
            new(-11f, -7.7f),
            new(-11f, 7.7f),
            new(2f, -18.8f),
            new(18.9f, -3.4f),
            new(18.9f, 3.4f),
            new(2f, 18.8f)
        )
        .Assignments(helloWorld1?.List)
        .ApplyPositions(AdjustForSafeMonitorSide);
    }

    private IAiMove GatherMiddle()
    {
        return AiMove.Create(
            new (0, 0),
            new (0, 0),
            new(0, -3f),
            new(0, -3f),
            new (0, 0),
            new (0, 0),
            new (0, 0),
            new (0, 0)
        )
        .Assignments(state.HelloWorld2)
        .ApplyPositions(state.BettleSpawnDirection.Apply);
    }

    private IAiMove HelloWorld2Pos()
    {
        return AiMove.Create(
            new(-2.5f, 9.7f),
            new(9f, 2f),
            new(-9.5f, -16.5f),
            new(9.5f, -16.5f),
            new(-18.8f, 2f),
            new(-4f, 18.8f),
            new(4f, 18.8f),
            new(18.8f, 2f)
        )
        .Assignments(state.HelloWorld2)
        .ApplyPositions(state.BettleSpawnDirection.Apply);
    }

    private IAiMove StepInAfterTethers()
    {
        return AiMove.Create(
            null,
            new(7f, 1f),
            new(-9.5f, -12.5f),
            new(9.5f, -12.5f),
            null,
            null,
            null,
            null
        )
        .Assignments(state.HelloWorld2)
        .ApplyPositions(state.BettleSpawnDirection.Apply);
    }

    Action<IAiPositions> AdjustSafeCardinal(int attack)
    {
        var startDirection = state.AttackDirections[attack * 2];
        var adjustmentToSafeVertical = startDirection.Index() % 4 == 1 ? -1 : +1;
        var safeAdjustment = state.FirstWaveCannonFront ? -1 : +1;
        var doubleAdjustment = attack == 0 ? 1 : -1;
        var safe = startDirection.Rotate(adjustmentToSafeVertical * safeAdjustment * doubleAdjustment);
        return safe.Apply;
    }

    Action<IAiPositions> AdjustSafeSpot(int attack)
    {
        var attackf = state.OmegaAttacks[attack * 2];
        var attackm = state.OmegaAttacks[attack * 2 + 1];
        float mul;
        if (attackf == OmegaAttack.Legs)
            mul = attackm == OmegaAttack.Sword ? 2.5f : -2.5f;
        else
            mul = attackm == OmegaAttack.Sword ? -17f : -10f;
        return move => move.Multiply(mul);
    }

    private void AdjustForSafeMonitorSide(IAiPositions move)
    {
        move.MultiplyX(state.MonitorSide.Mul);
    }

    private RoleList solveHelloWorld1(SimParty party)
    {
        var jumpTargets = state.HelloWorld1JumpOrder;
        return new RoleList(party,
            [
                state.HelloWorldTargets[0], state.HelloWorldTargets[1], state.MonitorTargets[0], state.MonitorTargets[1],
                jumpTargets[0], jumpTargets[1], jumpTargets[2], jumpTargets[3]
            ]
        );
    }
}
