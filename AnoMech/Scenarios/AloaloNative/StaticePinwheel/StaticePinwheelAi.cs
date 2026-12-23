using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.AloaloNative.StaticePresentBox;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.StaticePinwheel;

public sealed class StaticePinwheelAi : IScenarioAi<StaticePinwheelState>
{
    public string Name => "JP – game8";
    public string Group => "JP";

    private const float NorthRadius = 15f;
    private const float SpreadRadius = 19f;
    private const float BesideTheLine = 5f;
    private const float SpreadFromNorth = 95f;
    private const float BackInTheMiddleBy = 28.5f;
    private const float Margin = 0.2f;
    private const float Clearance = 1.2f;

    private static readonly Dictionary<PartyRole, Vector2> InTheMiddle = new()
    {
        [MainTank] = new(0f, -2f),
        [PhysRangedDps] = new(2f, 0f),
        [RegenHealer] = new(0f, 2f),
        [MeleeDpsA] = new(-2f, 0f),
    };

    private StaticePinwheelState state = null!;
    private AiManager ai = null!;

    public void Run(StaticePinwheelState stateParam, SimWorld world)
    {
        state = stateParam;
        ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.3f, () => AiMove.ByRole([.. InTheMiddle.Select(p => (p.Key, p.Value))]), jitter: 0.3f);
        foreach (var role in StaticePinwheelState.Seats)
        {
            var spreads = state.SpreadPlayers.Contains(role);
            var spot = spreads ? SpreadSpot(role) : NorthSpot(role);
            var earliest = spreads ? StaticePinwheelScenario.ChainsAppear + 0.15f : StaticePinwheelScenario.SpreadsMarked + 0.1f;
            var holdUntil = state.BullsEyes.Contains(role) ? StaticePinwheelScenario.UncommonGroundAt + 0.1f : StaticePinwheelScenario.FireworksLand + 0.15f;
            var leave = FirstClearDeparture(InTheMiddle[role], spot, earliest, StaticePinwheelScenario.FireworksLand - Margin, holdUntil) ?? earliest;
            ai.Move(leave, () => AiMove.ByRole((role, spot)), jitter: 0f, reaction: BotReaction.Tight);
            var (back, refuge) = WayOutOfTheWalls(role, spot, holdUntil);
            ai.Move(back, () => AiMove.ByRole((role, refuge)), jitter: 0f, reaction: BotReaction.Tight);
        }
    }

    private (float At, Vector2 To) WayOutOfTheWalls(PartyRole role, Vector2 spot, float holdUntil)
    {
        var degrees = MathF.Atan2(spot.X, spot.Y) * 180f / MathF.PI;
        var radius = spot.Length();
        Vector2[] refuges =
        [
            InTheMiddle[role],
            StaticePresentBoxState.OnRim(degrees + 40f, radius), StaticePresentBoxState.OnRim(degrees - 40f, radius),
            StaticePresentBoxState.OnRim(degrees + 70f, radius), StaticePresentBoxState.OnRim(degrees - 70f, radius),
        ];
        foreach (var refuge in refuges)
            if (FirstClearDeparture(spot, refuge, holdUntil, BackInTheMiddleBy, StaticePinwheelScenario.WallLands(StaticePinwheelState.WallSteps - 1)) is { } at)
                return (at, refuge);
        return (holdUntil, InTheMiddle[role]);
    }

    private float RelativeNorth()
    {
        for (var wall = 0; wall < StaticePinwheelState.Walls; wall++)
        {
            var degrees = state.WallDegrees(wall, 0);
            var segment = (((int)MathF.Round(degrees / 30f)) % 12 + 12) % 12;
            if ((segment + 1) % 3 == state.Forbidden) return degrees;
        }
        return state.WallDegrees(0, 0);
    }

    private bool GoesEast(PartyRole spreadPlayer) => state.SpreadPlayers[1] == spreadPlayer;

    private Vector2 SpreadSpot(PartyRole role) =>
        StaticePresentBoxState.OnRim(RelativeNorth() + (GoesEast(role) ? -SpreadFromNorth : SpreadFromNorth), SpreadRadius);

    private Vector2 NorthSpot(PartyRole role)
    {
        var north = RelativeNorth();
        if (!state.BullsEyes.Contains(role)) return StaticePresentBoxState.OnRim(north, NorthRadius);
        var otherBullsEye = state.BullsEyes.First(r => r != role);
        var westSide = state.SpreadPlayers.Contains(otherBullsEye)
            ? GoesEast(otherBullsEye)
            : state.BullsEyes[0] == role;
        return StaticePresentBoxState.OnRim(north + (westSide ? BesideTheLine : -BesideTheLine), NorthRadius);
    }

    private float? FirstClearDeparture(Vector2 from, Vector2 to, float earliest, float arriveBy, float holdUntil)
    {
        var travel = Vector2.Distance(from, to) / AiManager.RunSpeed;
        for (var leave = earliest; leave + travel <= arriveBy; leave += 0.1f)
        {
            if (!WaitingIsSafe(from, earliest, leave)) return null;
            if (StaysClearOfTheWalls(from, to, leave, travel, holdUntil)) return leave;
        }
        return null;
    }

    private bool WaitingIsSafe(Vector2 at, float from, float until)
    {
        for (var step = 0; step < StaticePinwheelState.WallSteps; step++)
        {
            var landing = StaticePinwheelScenario.WallLands(step);
            if (landing >= from - Margin && landing <= until + Margin && state.Scorches(at, step, Clearance)) return false;
        }
        return true;
    }

    private bool StaysClearOfTheWalls(Vector2 from, Vector2 to, float leave, float travel, float holdUntil)
    {
        for (var step = 0; step < StaticePinwheelState.WallSteps; step++)
        {
            var at = StaticePinwheelScenario.WallLands(step);
            if (at < leave - Margin || at > holdUntil + Margin) continue;
            var progress = Math.Clamp((at - leave) / travel, 0f, 1f);
            foreach (var slack in new[] { -Margin, 0f, Margin })
            {
                var shifted = Math.Clamp((at + slack - leave) / travel, 0f, 1f);
                if (state.Scorches(Vector2.Lerp(from, to, shifted), step, Clearance)) return false;
            }
            if (state.Scorches(Vector2.Lerp(from, to, progress), step, Clearance)) return false;
        }
        return true;
    }
}
