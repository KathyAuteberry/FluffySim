using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.AloaloNative.StaticeTrickReload;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.StaticeDartboard;

public sealed class StaticeDartboardAi : IScenarioAi<StaticeDartboardState>
{
    public string Name => "JP – game8";
    public string Group => "JP";

    private const float ClearOfABurst = 12.8f;
    private const float InsideTheArena = 18f;
    private const float PopKnockback = 13f;
    private const float AroundTheMiddle = 1.5f;
    private const float SpreadRadius = 8f;
    private static readonly float[] TurnsBeforeTheMarch = [0.4f, 0.2f, 0.05f];

    private StaticeDartboardState state = null!;
    private SimWorld world = null!;

    public void Run(StaticeDartboardState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.3f, () => AiMove.ByRole((MainTank, new(0f, -3f)), (PhysRangedDps, new(2f, 1f)), (RegenHealer, new(0f, 3f)), (MeleeDpsA, new(-2f, 1f))), jitter: 0f);
        ai.Move(30f, ClearOfTheBurstsNearYourColour, jitter: 0f);
        ai.Move(StaticeDartboardScenario.BurstsLand + 0.1f, OnYourColour, jitter: 0f, deadline: StaticeDartboardScenario.FirstTrapshootingLands);
        ai.Move(StaticeDartboardScenario.UncommonGroundAt + 0.5f, IntoTheSafeSlice, jitter: 0f);
        foreach (var role in StaticeDartboardState.Seats)
            ai.UseAction(StaticeDartboardScenario.FirstPopLands - 2.3f, role, KnockbackImmunity.ActionId);
        ai.Move(StaticeDartboardScenario.ConesLand + 0.1f, WhereTheSecondPopKeepsYouInside, jitter: 0f);
        ai.Move(StaticeDartboardScenario.SecondPopLands + 1.6f, OneMarchFromYourTrapshootingSpot, jitter: 0f);
        ai.Move(StaticeDartboardScenario.MarchStarts + 2.1f, OnYourTrapshootingSpot, jitter: 0f);
        foreach (var before in TurnsBeforeTheMarch)
            world.Events.Add(StaticeDartboardScenario.MarchStarts - before, FaceSoTheMarchEndsOnYourSpot);
    }

    private static Vector2 Polar(float degrees, float radius) =>
        new Vector2(MathF.Sin(degrees * MathF.PI / 180f), MathF.Cos(degrees * MathF.PI / 180f)) * radius;

    private IReadOnlyList<PartyRole> YellowRedBlueThenNoDart()
    {
        var darts = state.BullsEyes;
        var red = darts.Contains(MainTank) && darts.Contains(RegenHealer) ? darts.Single(r => r is MeleeDpsA or PhysRangedDps) : PhysRangedDps;
        var yellow = darts.Contains(RegenHealer) ? RegenHealer : MeleeDpsA;
        var blue = darts.Contains(MainTank) ? MainTank : MeleeDpsA;
        return [yellow, red, blue, .. StaticeDartboardState.Seats.Where(r => !darts.Contains(r))];
    }

    private Vector2 ColourSpot(PartyRole role)
    {
        var i = YellowRedBlueThenNoDart().ToList().IndexOf(role);
        return state.StackFirst ? Polar(new[] { 15f, 45f, 75f, 195f }[i], AroundTheMiddle) : Polar(new[] { 15f, 135f, 255f, 315f }[i], SpreadRadius);
    }

    private IEnumerable<Vector2> ArenaSpots()
    {
        yield return Vector2.Zero;
        for (var r = 1.5f; r <= InsideTheArena; r += 1.5f)
            for (var a = 0; a < 48; a++)
                yield return Polar(a * 7.5f, r);
    }

    private IAiMove ClearOfTheBurstsNearYourColour()
    {
        var bursts = state.BurstsAt.ToList();
        var safe = ArenaSpots().Where(p => bursts.All(b => Vector2.Distance(p, b) >= ClearOfABurst)).ToList();
        return AiMove.ByRole([.. StaticeDartboardState.Seats.Select((r, i) =>
            (r, safe.OrderBy(p => Vector2.Distance(p, ColourSpot(r))).Skip(i % 2).First()))]);
    }

    private IAiMove OnYourColour() => AiMove.ByRole([.. StaticeDartboardState.Seats.Select(r => (r, ColourSpot(r)))]);

    private static Vector2 Away(Vector2 at, Vector2 from) => at + Vector2.Normalize(at - from) * PopKnockback;

    private IAiMove IntoTheSafeSlice()
    {
        var facing = StaticeTrickReloadState.SliceFacing(state.SafeSlice) * 180f / MathF.PI;
        return AiMove.ByRole([.. StaticeDartboardState.Seats.Select((r, i) => (r, Polar(facing + (i - 1.5f) * 8f, 9f)))]);
    }

    private IAiMove WhereTheSecondPopKeepsYouInside()
    {
        var balloon = state.SecondBalloon;
        return AiMove.ByRole([.. StaticeDartboardState.Seats.Select(r =>
        {
            var from = world.Party.Get(r) is { } m ? new Vector2(m.Position.X, m.Position.Z) : Vector2.Zero;
            var stand = ArenaSpots().Where(p => Vector2.Distance(p, balloon) > 1f && Away(p, balloon).Length() <= InsideTheArena)
                .OrderBy(p => Vector2.Distance(p, from)).First();
            return (r, stand);
        })]);
    }

    private Vector2 TrapshootingSpot(PartyRole role)
    {
        var i = Array.IndexOf(StaticeDartboardState.Seats, role);
        return !state.StackFirst ? Polar(i * 90f, 0.6f) : Polar(45f + i * 90f, SpreadRadius);
    }

    private Vector2 MarchStart(PartyRole role)
    {
        var spot = TrapshootingSpot(role);
        var me = world.Party.Get(role) is { } m ? new Vector2(m.Position.X, m.Position.Z) : Vector2.Zero;
        return Enumerable.Range(0, 36).Select(a => spot + Polar(a * 10f, StaticeDartboardScenario.MarchLength))
            .Where(p => p.Length() <= InsideTheArena).OrderBy(p => Vector2.Distance(p, me)).First();
    }

    private readonly Dictionary<PartyRole, Vector2> marchStarts = [];

    private IAiMove OneMarchFromYourTrapshootingSpot()
    {
        foreach (var role in StaticeDartboardState.Seats) marchStarts[role] = MarchStart(role);
        return AiMove.ByRole([.. StaticeDartboardState.Seats.Select(r => (r, marchStarts[r]))]);
    }

    private IAiMove OnYourTrapshootingSpot() => AiMove.ByRole([.. StaticeDartboardState.Seats.Select(r => (r, TrapshootingSpot(r)))]);

    private void FaceSoTheMarchEndsOnYourSpot()
    {
        foreach (var role in StaticeDartboardState.Seats)
        {
            if (world.Party.Get(role) is not { } member || !world.Party.IsBotDriven(member)) continue;
            var towards = TrapshootingSpot(role) - new Vector2(member.Position.X, member.Position.Z);
            member.SetRotation(MathF.Atan2(towards.X, towards.Y) - StaticeDartboardState.Offset(state.Glitters[role]));
        }
    }
}
