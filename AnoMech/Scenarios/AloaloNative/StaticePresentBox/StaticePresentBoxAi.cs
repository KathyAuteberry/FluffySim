using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.StaticePresentBox;

public sealed class StaticePresentBoxAi : IScenarioAi<StaticePresentBoxState>
{
    public string Name => "JP – game8";
    public string Group => "JP";

    private const float ReactAfterTethers = 0.1f;
    private const float LureRadius = 18f;
    private const float RimStepDegrees = 20f;
    private const float ArriveBeforeFireworks = 0.4f;
    private const float Step = 0.05f;

    private static readonly Dictionary<PartyRole, Vector2> AroundTheCentre = new()
    {
        [MainTank] = new(0f, -2f),
        [PhysRangedDps] = new(2f, 0f),
        [RegenHealer] = new(0f, 2f),
        [MeleeDpsA] = new(-2f, 0f),
    };

    private StaticePresentBoxState state = null!;
    private AiManager ai = null!;

    public void Run(StaticePresentBoxState stateParam, SimWorld world)
    {
        state = stateParam;
        ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.3f, () => AiMove.ByRole([.. AroundTheCentre.Select(p => (p.Key, p.Value))]), jitter: 0.3f);
        var react = StaticePresentBoxScenario.TethersAppear + ReactAfterTethers;
        ai.Move(react, () => AiMove.ByRole([.. state.MissilePlayers.Select(r => (r, Vector2.Zero))]), jitter: 0f);
        ai.Move(StaticePresentBoxScenario.ChainsAppear + 0.15f, () => AiMove.ByRole([.. state.MissilePlayers.Select((r, i) => (r, state.MissileSpot(i)))]), jitter: 0f);
        for (var claw = 0; claw < 2; claw++)
            FollowTheRoute(state.ClawPlayers[claw], LureTheClawAwayThenCircleBack(AroundTheCentre[state.ClawPlayers[claw]], state.ClawStart(claw), react));
    }

    private void FollowTheRoute(PartyRole role, IReadOnlyList<(float At, Vector2 To)> route)
    {
        foreach (var (at, to) in route)
            ai.Move(at, () => AiMove.ByRole((role, to)), jitter: 0f, reaction: at == route[0].At ? BotReaction.Prepared : BotReaction.None);
    }

    private IReadOnlyList<(float At, Vector2 To)> LureTheClawAwayThenCircleBack(Vector2 from, Vector2 claw, float start)
    {
        var spot = state.ClawSpot;
        var arriveBy = StaticePresentBoxScenario.FireworksLand - ArriveBeforeFireworks;
        var best = (Margin: float.MinValue, Route: (IReadOnlyList<(float, Vector2)>)[(start, spot)]);
        for (var lureDegrees = 0f; lureDegrees < 360f; lureDegrees += 10f)
        {
            var lure = StaticePresentBoxState.OnRim(lureDegrees, LureRadius);
            var reachLure = start + Vector2.Distance(from, lure) / AiManager.RunSpeed;
            foreach (var clockwise in new[] { true, false })
            {
                var rim = AlongTheRim(lureDegrees, spot, clockwise);
                for (var leave = reachLure; leave < arriveBy; leave += 0.25f)
                {
                    var route = Timed(start, from, lure, leave, rim);
                    if (route[^1].At > arriveBy) break;
                    var margin = ClosestTheClawGets(from, route, claw);
                    if (margin > best.Margin) best = (margin, route);
                }
            }
        }
        return best.Route;
    }

    private static List<Vector2> AlongTheRim(float fromDegrees, Vector2 spot, bool clockwise)
    {
        var spotDegrees = MathF.Atan2(spot.X, spot.Y) * 180f / MathF.PI;
        var sweep = ((spotDegrees - fromDegrees) % 360f + 360f) % 360f;
        if (clockwise) sweep -= 360f;
        var steps = (int)MathF.Ceiling(MathF.Abs(sweep) / RimStepDegrees);
        var points = new List<Vector2>();
        for (var i = 1; i < steps; i++) points.Add(StaticePresentBoxState.OnRim(fromDegrees + sweep * i / steps, LureRadius));
        points.Add(spot);
        return points;
    }

    private static List<(float At, Vector2 To)> Timed(float start, Vector2 from, Vector2 lure, float leave, IEnumerable<Vector2> rim)
    {
        var route = new List<(float, Vector2)> { (start, lure) };
        var at = leave;
        var previous = lure;
        foreach (var point in rim)
        {
            route.Add((at, point));
            at += Vector2.Distance(previous, point) / AiManager.RunSpeed;
            previous = point;
        }
        route.Add((at, previous));
        return route;
    }

    private static float ClosestTheClawGets(Vector2 from, IReadOnlyList<(float At, Vector2 To)> route, Vector2 claw)
    {
        var player = from;
        var leg = 0;
        var closest = float.MaxValue;
        for (var t = route[0].At; t < StaticePresentBoxScenario.AddsVanish; t += Step)
        {
            while (leg + 1 < route.Count && route[leg + 1].At <= t) leg++;
            player = Towards(player, route[leg].To, AiManager.RunSpeed * Step);
            if (t >= StaticePresentBoxScenario.ClawsWalk)
            {
                claw = Towards(claw, player, StaticePresentBoxScenario.ClawSpeed * Step);
                closest = MathF.Min(closest, Vector2.Distance(claw, player));
            }
        }
        return closest;
    }

    private static Vector2 Towards(Vector2 from, Vector2 to, float distance)
    {
        var offset = to - from;
        var length = offset.Length();
        return length <= distance ? to : from + offset / length * distance;
    }
}
