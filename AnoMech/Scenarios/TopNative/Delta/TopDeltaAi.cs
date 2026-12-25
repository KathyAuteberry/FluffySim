using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Top.TopConstants.Geometry;

namespace AnoMech.Scenarios.TopNative.Delta;

public sealed class TopDeltaAi : ILearnTexts, IScenarioAi<TopDeltaState>
{
    public string Name => "Elemental – Tuufless";
    public string Group => "Elemental";

    private TopDeltaState state = null!;
    private SimWorld world = null!;

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["InitialPositions"] = "Stack in the middle: {where}",
        ["TetherPrePosition"] = "Take your tether spot: {where}",
        ["FistResolveSlots"] = "Take your rocket punch slot: {where}",
        ["TetherResolveStep"] = "Step in to resolve your tether: {where}",
        ["HyperPulseBaitArms"] = "Bait your arm unit's Hyper Pulse: {where}",
        ["HyperPulseDodge"] = "Dodge the Hyper Pulse: {where}",
        ["MonitorPositions"] = "Take your monitor spot: {where}",
        ["MonitorAdjustment"] = "Adjust for your monitor: {where}",
        ["HelloWorldSpots"] = "Take your Hello World spot: {where}",
        ["ReturnToMiddle"] = "Back to the middle: {where}",
        ["TankForward"] = "Off tank steps forward: {where}",
        ["BreakLastTether"] = "Break the last tether: {where}",
    };

    public float ReachFor(string label) => label switch
    {
        "MonitorPositions" => 1.5f,
        "FistResolveSlots" => 1f,
        "TetherResolveStep" => 0.8f,
        "MonitorAdjustment" => 0.8f,
        "HyperPulseBaitArms" => 0.6f,
        "HyperPulseDodge" or "HelloWorldSpots" => 0.5f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    public void Run(TopDeltaState s, SimWorld worldParam)
    {
        state = s;
        world = worldParam;
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.5f, InitialPositions, deadline: 12.9f);
        ai.Move(13f, TetherPrePosition, deadline: 20.9f);
        ai.Move(21f, FistResolveSlots, deadline: 28.7f);
        ai.Move(28.8f, TetherResolveStep, deadline: 30.05f, previewAt: 24f, reaction: BotReaction.Tight);
        ai.Move(31.2f, HyperPulseBaitArms, jitter: 0f, deadline: 35.5f, reaction: BotReaction.Quick);
        ai.Move(36.2f, HyperPulseDodge, 0, deadline: 39.7f, reaction: BotReaction.Tight);
        ai.Move(38.4f, MonitorPositions, deadline: 39.9f, previewAt: 36.4f);
        ai.Move(40, MonitorAdjustment, 0, deadline: 40.45f, facing: PlayerMonitorRotation());
        ai.Move(46f, HelloWorldSpots, deadline: 53.9f);
        ai.Move(56f, ReturnToMiddle, deadline: 61.9f);
        ai.Move(56.5f, TankForward, deadline: 61.9f);
        ai.Move(62.0f, BreakLastTether, deadline: 65f);
    }

    private void Swap01(IAiRoles s)
    {
        if (state.FistColors[0] == state.FistColors[2])
            s.ByPosition(0, 1);
    }

    private void Swap45(IAiRoles s)
    {
        if (state.FistColors[4] == state.FistColors[6])
            s.ByPosition(4, 5);
    }

    private void BeyondDefence(IAiPositions move)
    {
        if (state.BeyondDefenseTarget is { } beyondDefenseTarget) move.AddX(beyondDefenseTarget, 13f);
    }

    private void PlayerMonitorOffset(IAiPositions move)
    {
        move.AddY(state.PlayerMonitorRole, 2);
    }

    private void PlayerMonitorFacing(IAiPositions move)
    {
        move.AddX(state.PlayerMonitorRole, 1.2f * state.PlayerMonitorSide.Mul * state.OmegaMonitorSide.Mul);
    }

    private float PlayerMonitorRotation()
        => state.PlayerMonitorSide.Mul * state.OmegaMonitorSide.Mul * state.EyeSpawn.Mul * MathF.PI / 2f;

    private void OmegaMonitorSafeSide(IAiPositions move)
    {
        var mul = -state.OmegaMonitorSide.Mul * state.EyeSpawn.Mul;
        move.MultiplyY(0, mul);
        move.MultiplyY(1, mul);
        move.MultiplyY(2, mul);
        move.MultiplyY(3, mul);
    }

    private void SwivelSafeSide(IAiPositions move)
    {
        move.MultiplyY(state.SwivelCannonSide.Mul * state.EyeSpawn.Mul);
    }

    private void AdjustEyePosition(IAiPositions move)
    {
        move.MultiplyX(state.EyeSpawn.Mul);
    }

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

    private IAiMove TetherPrePosition()
    {
        return AiMove.Create(
            new(-4.6f, -2.1f),
            new(-4.6f, 2.1f),
            new(-13f, -9.4f),
            new(-13f, 9.4f),
            new(7f, -8f),
            new(7f, 8f),
            new(13.5f, -8f),
            new(13.5f, 8f)
        )
        .Assignments(state.TetherOrder)
        .ApplyPositions(AdjustEyePosition);
    }

    private IAiMove FistResolveSlots()
    {
        return AiMove.Create(
            new Vector2(-12f, -2.5f),
            new Vector2(-12f, 2.5f),
            null,
            null,
            new Vector2(9.5f, -9.5f),
            new Vector2(9.5f, 9.5f),
            new Vector2(9.5f, -9.5f),
            new Vector2(9.5f, 9.5f)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(Swap01, Swap45)
        .ApplyPositions(AdjustEyePosition);
    }

    private IAiMove TetherResolveStep()
    {
        return AiMove.Create(
            null, null,
            new(-12f, -2.5f),
            new(-12f, 2.5f),
            null, null, null, null
        )
        .Assignments(state.TetherOrder)
        .ApplyPositions(AdjustEyePosition);
    }

    private IAiMove HyperPulseBaitArms()
    {
        return AiMove.Create(
            ArmUnitPlacements.Select((placement, i) =>
                                         placement.MoveForward(0.7f)
                                                  .RotateAroundOrigin(
                                                      0.2f * state.ArmRotations[i].Mul * state.EyeSpawn.Mul)
                                                  .Position2)
                             .Prepend(new Vector2(0f, 6f))
                             .Prepend(new Vector2(0f, -6f))
                             .Cast<Vector2?>()
                             .ToArray()
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(Swap01, Swap45)
        .ApplyPositions(AdjustEyePosition);
    }

    private IAiMove HyperPulseDodge()
    {
        return AiMove.Create(
            new(0, 1f),
            new(0, 1f),
            new(0, 1f),
            new(0, 1f),
            new(0, -12),
            new(0, 12),
            new(9, -10),
            new(9, 10)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(Swap45)
        .ApplyPositions(BeyondDefence, PlayerMonitorOffset, OmegaMonitorSafeSide, AdjustEyePosition);
    }

    private IAiMove MonitorPositions()
    {
        return AiMove.Create(
            null, null, null, null,
            new(-7, -16.5f),
            new(-7, 16.5f),
            new(6.5f, -16.5f),
            new(6.5f, 16.5f)
        )
        .Assignments(state.TetherOrder)
        .ApplySwaps(Swap45)
        .ApplyPositions(AdjustEyePosition);
    }

    private IAiMove MonitorAdjustment()
    {
        return AiMove.Single(state.PlayerMonitorRole, new(0f, 1f))
        .ApplyPositions(
            BeyondDefence,
            PlayerMonitorOffset,
            PlayerMonitorFacing,
            OmegaMonitorSafeSide,
            AdjustEyePosition
        );
    }

    private float SafeSideMul => state.SwivelCannonSide.Mul * state.EyeSpawn.Mul;

    private Vector2 World(Vector2 spot) => new(spot.X * state.EyeSpawn.Mul, spot.Y * SafeSideMul);

    private bool OnSafeSide(PartyRole role)
        => world.Party.Get(role) is { } member && member.Position.Z * SafeSideMul > 0;

    private (PartyRole Safe, PartyRole Unsafe) BySide(int slotA, int slotB)
    {
        var a = state.TetherOrder[slotA];
        var b = state.TetherOrder[slotB];
        return OnSafeSide(a) || !OnSafeSide(b) && a < b ? (a, b) : (b, a);
    }

    private static readonly Vector2 NearWorldOnTheCardinal = new(0f, 6.3f);
    private static readonly Vector2 DistantWorldOnTheEdge = new(0f, 19f);
    private static readonly Vector2 SpareBlueTowardsTheBeetle = new(9.5f, 16.45f);
    private static readonly Vector2 SafeGreenAtTheBeetleIntercardinalEdge = new(-13.4f, 13.4f);
    private static readonly Vector2 UnsafeGreenAtTheBeetleIntercardinalMarker = new(-9.19f, 9.19f);
    private static readonly Vector2 UnsafeGreenUnderTheBeetle = new(-18.5f, 1.5f);
    private static readonly Vector2 SafeGreenAwayFromTheBeetle = new(15.6f, 10.4f);

    private (PartyRole Safe, PartyRole Unsafe) lastTether;

    private IAiMove HelloWorldSpots()
    {
        var (towardsSafe, towardsUnsafe) = BySide(4, 5);
        lastTether = BySide(6, 7);
        var (awaySafe, awayUnsafe) = lastTether;
        var spare = state.TetherOrder.Take(4).Where(r => r != state.NearWorldRole && r != state.FarWorldRole);
        return AiMove.ByRole(
        [
            (state.NearWorldRole, World(NearWorldOnTheCardinal)),
            (state.FarWorldRole, World(DistantWorldOnTheEdge)),
            .. spare.Select(r => (r, World(SpareBlueTowardsTheBeetle))),
            (towardsSafe, World(SafeGreenAtTheBeetleIntercardinalEdge)),
            (towardsUnsafe, World(UnsafeGreenAtTheBeetleIntercardinalMarker)),
            (awayUnsafe, World(UnsafeGreenUnderTheBeetle)),
            (awaySafe, World(SafeGreenAwayFromTheBeetle)),
        ]);
    }

    private IAiMove ReturnToMiddle()
    {
        var (awaySafe, awayUnsafe) = lastTether;
        Vector2[] middle = [new(-0.7f, 5.7f), new(-0.7f, 6.5f), new(-0.7f, 7.3f), new(0.7f, 5.7f), new(0.7f, 6.5f), new(0.7f, 7.3f)];
        return AiMove.ByRole(
        [
            .. state.TetherOrder.Take(6).Select((r, i) => (r, World(middle[i]))),
            (awaySafe, World(new Vector2(8f, 4f))),
            (awayUnsafe, World(new Vector2(-9f, 1f))),
        ]);
    }

    private IAiMove TankForward()
    {
        return AiMove.Single(PartyRole.OffTank, new(0, -8f))
            .ApplyPositions(SwivelSafeSide, AdjustEyePosition);
    }

    private IAiMove BreakLastTether()
    {
        var (awaySafe, awayUnsafe) = lastTether;
        return AiMove.ByRole((awaySafe, World(new Vector2(4f, 2.7f))), (awayUnsafe, World(new Vector2(-4f, 2.5f))));
    }
}
