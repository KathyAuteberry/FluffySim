using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P3BlackHole;
using static AnoMech.Scenarios.DmuNative.LimitCut.DmuLimitCutState;
using AnoMech.Scenarios.Umad;

namespace AnoMech.Scenarios.DmuNative.LimitCut;

public sealed class DmuLimitCutAi : IScenarioAi<DmuLimitCutState>, ILearnTexts
{
    public string Name => "Mana – Standard";
    public string Group => "Mana";

    private DmuLimitCutState state = null!;
    private AiManager ai = null!;
    private SimWorld world = null!;

    public void Run(DmuLimitCutState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        ai = new AiManager(world, BotReaction.Read);

        ai.Move(0.3f, StackAtBosses, deadline: 4.4f, reaction: BotReaction.Quick);
        ai.Move(4.5f, BaitOut, arrivalTime: 7.5f, previewAt: 1.5f);
        ai.Move(8.4f, BaitBack, arrivalTime: 12.6f, previewAt: 5.5f);
        ai.Order(LimitBreakFrom, 14.94f, LimitBreakForTheCyclones);
        world.Events.Add(14.94f, MainTankLimitBreakIfBothTanksAreBots);
        world.Events.Add(13.1f, FaceForVacuumWave);
        ai.Gaze(world.Party.PlayerRole.IsTank() ? TanksTurnAt : 13.1f, VacuumWaveAt, ExdeathPosition, lookAway: state.Winds[world.Party.PlayerRole] == Wind.Headwind);
        ai.Move(17.5f, StackForCyclones, arrivalTime: 19.6f);
        ai.Move(20.6f, ChargeSpots, arrivalTime: 30.2f);
        ai.Move(32.7f, ClearForThunder, arrivalTime: 37.5f);
        ai.Order(33.6f, 37.5f, () => FirstTankOntoExdeath(state.ThunderPlan));
        ai.Order(FirstThunderAt - 5f, FirstThunderAt - 0.2f, () => ExpectInvulnIfThePlanSaysSo(state.ThunderPlan));
        ai.Order(37.9f, FirstThunderAt - 0.2f, () => InvulnIfThePlanSaysSo(state.ThunderPlan));
        MitigateFirstSharedSet();
        ai.Move(38.9f, () => SwapThunderTanks(state.ThunderPlan), arrivalTime: 41.2f, deadline: 41.8f);
        ScheduleThunderClearance(state.ThunderPlan, 36.5f, 38.9f, 41.7f, FirstThunderAt, SecondThunderAt);
        ai.Move(41.9f, ReturnToExdeathAtTheEdge, sprint: true, deadline: 45.3f, reaction: BotReaction.None);
        ai.Move(47.0f, WaitClearOfExdeath, arrivalTime: 50.3f);
        ai.Move(51.0f, NextThunderBystanderWaitsForTheSwap, arrivalTime: 54.0f);
        ai.Order(51.0f, 54.7f, () => FirstTankOntoExdeath(state.NextThunderPlan));
        ai.Order(NextFirstThunderAt - 5f, NextFirstThunderAt - 0.2f, () => ExpectInvulnIfThePlanSaysSo(state.NextThunderPlan));
        ai.Order(55.08f, NextFirstThunderAt - 0.2f, () => InvulnIfThePlanSaysSo(state.NextThunderPlan));
        MitigateNextSharedSet();
        ai.Move(56.08f, () => SwapThunderTanks(state.NextThunderPlan), arrivalTime: 58.4f, deadline: 59.0f);
        ScheduleThunderClearance(state.NextThunderPlan, 53.7f, 56.08f, 59.4f, NextFirstThunderAt, NextSecondThunderAt);
    }

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["StackAtBosses"] = "Stack in front of the bosses ({where})",
        ["BaitOut"] = "Run out to bait Umbra Smash ({where})",
        ["LimitBreakForTheCyclones"] = "Face the way the arrow shows, then use tank LB3 ({action}): it locks your facing and covers the stack for the Cyclones",
        ["BaitBack"] = "Come back into the stack ({where})",
        ["StackForCyclones"] = "Stack away from Exdeath for the Cyclones ({where})",
        ["ChargeSpots"] = "Stand on the edge at your number's safe spot ({where})",
        ["ClearForThunder"] = "Clear Exdeath for Thunder III ({where})",
        ["FirstTankOntoExdeath"] = "First Thunder tank: stay on Exdeath",
        ["StayClearOfTheThunder"] = "Stay 10 y clear of Exdeath and the Thunder tanks ({where})",
        ["SwapThunderTanks"] = "Thunder tanks swap places ({where})",
        ["ExpectInvulnIfThePlanSaysSo"] = "Invuln the Thunder III: use {action}",
        ["InvulnIfThePlanSaysSo"] = "Invuln the Thunder III: use {action}",
        ["ReprisalForSharedThunder"] = "Thunder III: {action} Exdeath now, to soften the hits",
        ["SecondaryMitigationForSharedThunder"] = "Thunder III: {action} for your hit",
        ["RampartThroughBothThunderSets"] = "Thunder III: {action} now, so it lasts through your hit in the next set too",
        ["ShortMitigationForSharedThunder"] = "Thunder III: {action} just before your hit",
        ["BigMitigationForTheNextThunder"] = "Thunder III: {action} for your hit; Rampart is still up",
        ["ShortMitigationAgainForTheNextThunder"] = "Thunder III: {action} just before your hit",
        ["ReturnToExdeathAtTheEdge"] = "Go back to Exdeath at the edge and wait there for the next Thunder III ({where})",
        ["WaitClearOfExdeath"] = "Next Thunder III: Exdeath stays where he is, wait well clear of him ({where})",
        ["NextThunderBystanderWaitsForTheSwap"] = "Next Thunder III: wait 11 y from Exdeath for the swap ({where})",
    };

    public float ReachFor(string label) => label == "ReturnToExdeathAtTheEdge" ? 4f : PlayerGuidance.DefaultReachTolerance;

    private IReadOnlyList<Vector3> ExdeathPosition() => state.Objects.Exdeath is { } exdeath ? [exdeath.Position] : [];

    private static (PartyRole First, PartyRole? Second) ThunderRoles(ThunderIIIAssignment plan) => ThunderIIIPlanning.Roles(plan);
    private static PartyRole ThunderBystanderTank(ThunderIIIAssignment plan) => ThunderRoles(plan).First == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;

    private IAiMove ClearForThunder() => ClearOfExdeath(ThunderBystanderTank(state.ThunderPlan));
    private IAiMove WaitClearOfExdeath() => ClearOfExdeath(state.ChaosTank);

    private IAiMove ClearOfExdeath(PartyRole waitingTank)
    {
        var coords = new Vector2?[8];
        coords[(int)waitingTank] = FromExdeathAcrossTheMiddle(11f);
        for (var slot = 2; slot < 8; slot++)
            coords[slot] = FromExdeathAcrossTheMiddle(14f + slot / 3 * 1.2f, (slot % 3 - 1) * 1.5f);
        return AiMove.Create(coords).NaturalOrder();
    }

    private Vector2 FromExdeathAcrossTheMiddle(float distance, float sideways = 0f)
    {
        var exdeath = state.Objects.Exdeath is { } boss ? Flat(boss.Position) : Vector2.Zero;
        var inward = exdeath.LengthSquared() > 1f ? -Vector2.Normalize(exdeath) : Flat(OnCircle(Hold + MathF.PI, 1f));
        return exdeath + inward * distance + new Vector2(-inward.Y, inward.X) * sideways;
    }

    private IAiMove ReturnToExdeathAtTheEdge()
        => AiMove.Single(state.ExdeathTank, FromExdeathAcrossTheMiddle(-3.8f));

    private IAiMove NextThunderBystanderWaitsForTheSwap()
        => AiMove.Single(ThunderBystanderTank(state.NextThunderPlan), FromExdeathAcrossTheMiddle(11f));

    private void FirstTankOntoExdeath(ThunderIIIAssignment plan)
    {
        if (state.Objects.Exdeath is not { } exdeath) return;
        if (world.Party.Get(ThunderRoles(plan).First) is { } first && first.IsAlive()) first.Follow(exdeath);
    }

    private void ExpectInvulnIfThePlanSaysSo(ThunderIIIAssignment plan)
    {
        if (DmuP3Actions.IsInvulnPlan(plan)) BotActions.ExpectInvulnerability(world, ThunderRoles(plan).First);
    }

    private void InvulnIfThePlanSaysSo(ThunderIIIAssignment plan)
    {
        if (DmuP3Actions.IsInvulnPlan(plan)) BotActions.UseInvulnerability(world, ThunderRoles(plan).First);
    }

    private void MitigateNextSharedSet()
    {
        if (DmuP3Actions.IsInvulnPlan(state.NextThunderPlan) || ThunderRoles(state.NextThunderPlan) is not (var first, { } second)) return;
        ReprisalOnceInReach(first, NextFirstThunderAt - 10f, NextFirstThunderAt - 3f, NextFirstThunderAt - 0.3f);
        ai.Order(NextFirstThunderAt - 7f, NextFirstThunderAt - 3f, () => BigMitigationForTheNextThunder(first));
        ai.Order(NextFirstThunderAt - 2.8f, NextFirstThunderAt - 0.3f, () => ShortMitigationAgainForTheNextThunder(first));
        ai.Order(NextSecondThunderAt - 7f, NextSecondThunderAt - 3f, () => BigMitigationForTheNextThunder(second));
        ai.Order(NextSecondThunderAt - 2.8f, NextSecondThunderAt - 0.3f, () => ShortMitigationAgainForTheNextThunder(second));
    }

    private void BigMitigationForTheNextThunder(PartyRole tank) => BotActions.ExpectBigMitigation(world, tank);
    private void ShortMitigationAgainForTheNextThunder(PartyRole tank) => BotActions.ExpectShortMitigationAgainAfter(world, tank, NextFirstThunderAt - FirstThunderAt);

    private void MitigateFirstSharedSet()
    {
        if (DmuP3Actions.IsInvulnPlan(state.ThunderPlan) || ThunderRoles(state.ThunderPlan) is not (var first, { } second)) return;
        ReprisalOnceInReach(second, FirstThunderAt - 6f, SecondThunderAt - 0.4f, SecondThunderAt - 0.1f);
        ai.Order(FirstThunderAt - 5.8f, FirstThunderAt - 3.1f, () => SecondaryMitigationForSharedThunder(first));
        ai.Order(FirstThunderAt - 2.8f, FirstThunderAt - 0.3f, () => RampartThroughBothThunderSets(first));
        ai.Order(FirstThunderAt - 2.8f, FirstThunderAt - 0.3f, () => ShortMitigationForSharedThunder(first));
        ai.Order(SecondThunderAt - 5.8f, SecondThunderAt - 3.1f, () => SecondaryMitigationForSharedThunder(second));
        ai.Order(SecondThunderAt - 2.8f, SecondThunderAt - 0.3f, () => RampartThroughBothThunderSets(second));
        ai.Order(SecondThunderAt - 2.8f, SecondThunderAt - 0.3f, () => ShortMitigationForSharedThunder(second));
    }

    private const float ReprisalRadius = 5f;

    private void ReprisalOnceInReach(PartyRole tank, float from, float to, float deadline)
    {
        var asked = false;
        for (var t = from; t < to; t += 0.2f)
            ai.Order(t, deadline, () => ReprisalForSharedThunder(tank, ref asked));
    }

    private bool ExdeathIsInReprisalReach(PartyRole tank)
        => state.Objects.Exdeath is { } exdeath && world.Party.Get(tank) is { } member
           && Vector2.Distance(Flat(member.Position), Flat(exdeath.Position)) <= ReprisalRadius + exdeath.HitboxRadius;

    private void ReprisalForSharedThunder(PartyRole tank, ref bool asked)
    {
        if (asked || !ExdeathIsInReprisalReach(tank)) return;
        asked = true;
        BotActions.ExpectReprisal(world, tank);
    }

    private void SecondaryMitigationForSharedThunder(PartyRole tank) => BotActions.ExpectSecondaryMitigation(world, tank);
    private void RampartThroughBothThunderSets(PartyRole tank) => BotActions.ExpectRampart(world, tank);
    private void ShortMitigationForSharedThunder(PartyRole tank) => BotActions.ExpectShortMitigation(world, tank);

    private IAiMove SwapThunderTanks(ThunderIIIAssignment plan)
    {
        var (first, second) = ThunderRoles(plan);
        if (second is not { } secondRole) return AiMove.Create().NaturalOrder();
        var a = world.Party.Get(first);
        var b = world.Party.Get(secondRole);
        if (a is null || b is null) return AiMove.Create().NaturalOrder();
        var coords = new Vector2?[8];
        coords[(int)secondRole] = Flat(a.Position);
        coords[(int)first] = JustClearOfExdeathTowards(Flat(b.Position));
        return AiMove.Create(coords).NaturalOrder();
    }

    private const float ArenaEdge = 19f;

    private Vector2 JustClearOfExdeathTowards(Vector2 spot)
    {
        if (state.Objects.Exdeath is not { } exdeath) return spot;
        var boss = Flat(exdeath.Position);
        var offset = spot - boss;
        var outward = boss + (offset.LengthSquared() > 1e-4f ? Vector2.Normalize(offset) : Vector2.UnitX) * ThunderClearDistance;
        return outward.Length() <= ArenaEdge ? outward : boss - Vector2.Normalize(boss) * ThunderClearDistance;
    }

    private const float FirstThunderAt = 38.57f;
    private const float SecondThunderAt = 41.6f;
    private const float NextFirstThunderAt = 55.75f;
    private const float NextSecondThunderAt = 58.78f;
    private const float ThunderClearDistance = 10f;
    private const float ThunderClearanceInterval = 0.4f;

    private void ScheduleThunderClearance(ThunderIIIAssignment plan, float fromTime, float swapTime, float toTime, float firstHit, float secondHit)
    {
        var (first, second) = ThunderRoles(plan);
        for (var t = fromTime; t < swapTime; t += ThunderClearanceInterval)
            world.Events.Add(t, () => ai.Guide("StayClearOfTheThunder", firstHit, () => EnforceThunderClearanceOnce(first, second)));
        var postSwapExcluded = second ?? first;
        for (var t = swapTime; t <= toTime; t += ThunderClearanceInterval)
            world.Events.Add(t, () => ai.Guide("StayClearOfTheThunder", secondHit, () => EnforceThunderClearanceOnce(postSwapExcluded, null, leaving: second is null ? null : first)));
    }

    private void EnforceThunderClearanceOnce(PartyRole first, PartyRole? second, PartyRole? leaving = null)
    {
        if (second is { } secondRole
            && world.Party.Get(first) is { } firstMember && firstMember.IsAlive()
            && world.Party.Get(secondRole) is { } secondMember && secondMember.IsAlive())
        {
            var firstPos = Flat(firstMember.Position);
            var secondPos = Flat(secondMember.Position);
            if ((secondPos - firstPos).LengthSquared() < ThunderClearDistance * ThunderClearDistance)
            {
                var away = firstPos.LengthSquared() > 1e-4f ? Vector2.Normalize(-firstPos) : new Vector2(0f, -1f);
                var seat = firstPos + RotateVec(away, MathF.PI / 2f) * ThunderClearDistance;
                var seatClearRadius = 19f;
                if (seat.LengthSquared() > seatClearRadius * seatClearRadius)
                    seat = seat.LengthSquared() > 1e-4f ? Vector2.Normalize(seat) * seatClearRadius : seat;
                secondMember.MoveTo(new Vector3(seat.X, 0f, seat.Y));
            }
        }

        if (state.Objects.Exdeath is not { } exdeath || !exdeath.IsAlive()) return;
        var bossPos = Flat(exdeath.Position);
        for (var i = 0; i < 8; i++)
        {
            var role = (PartyRole)i;
            if (role == first || role == second || role == leaving) continue;
            if (world.Party.Get(i) is not { } member || !member.IsAlive()) continue;
            var offset = Flat(member.Position) - bossPos;
            if (offset.LengthSquared() >= ThunderClearDistance * ThunderClearDistance) continue;
            var dir = offset.LengthSquared() > 1e-4f ? Vector2.Normalize(offset) : new Vector2(1f, 0f);
            var target = bossPos + dir * ThunderClearDistance;
            var clearRadius = 19f;
            if (target.LengthSquared() > clearRadius * clearRadius)
                target = target.LengthSquared() > 1e-4f ? Vector2.Normalize(target) * clearRadius : target;
            member.MoveTo(new Vector3(target.X, 0f, target.Y));
        }
    }

    private static Vector2 RotateVec(Vector2 v, float radians)
    {
        var cos = MathF.Cos(radians);
        var sin = MathF.Sin(radians);
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }

    private void MainTankLimitBreakIfBothTanksAreBots()
    {
        if (world.Party.Get(PartyRole.MainTank) is not { } mainTank || world.Party.Get(PartyRole.OffTank) is not { } offTank) return;
        if (!world.Party.IsBotDriven(mainTank) || !world.Party.IsBotDriven(offTank)) return;
        world.Party.UseLimitBreak(PartyRole.MainTank);
    }

    private float Hold => SpotHeading(state.BossSpot);

    private Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private Vector2 StackSpot(int slot)
    {
        var spread = OnCircle(Hold + MathF.PI / 2f, (slot % 4 - 1.5f) * 0.3f) + OnCircle(Hold, slot / 4 * 0.4f);
        return Flat(OnCircle(Hold, 5.5f) + spread);
    }

    private IAiMove StackAtBosses()
    {
        var coords = new Vector2?[8];
        for (var slot = 0; slot < 8; slot++) coords[slot] = StackSpot(slot);
        return AiMove.Create(coords).NaturalOrder();
    }

    private const float VacuumWaveAt = 16.13f;
    private const float TanksTurnAt = 9.5f;
    private const float LimitBreakFrom = 12.5f;

    private void LimitBreakForTheCyclones()
    {
        if (world.Party.PlayerRole.IsTank()) BotActions.ExpectLimitBreak(world, world.Party.PlayerRole, 3);
    }

    private IAiMove StackForCyclones()
    {
        var away = state.Objects.Exdeath is { } exdeath && exdeath.Position.LengthSquared() > 1f
            ? MathF.Atan2(-exdeath.Position.X, -exdeath.Position.Z)
            : Hold + MathF.PI;
        var centre = OnCircle(away, 4.3f);
        var coords = new Vector2?[8];
        for (var slot = 0; slot < 8; slot++)
            coords[slot] = Flat(centre + OnCircle(away + MathF.PI / 2f, (slot % 3 - 1f) * 0.4f) + OnCircle(away, slot / 3 * 0.4f));
        return AiMove.Create(coords).NaturalOrder();
    }

    private IAiMove BaitOut() => AiMove.Single(state.BaitRole, Flat(OnCircle(Hold + MathF.PI, 17.7f)));

    private IAiMove BaitBack() => AiMove.Single(state.BaitRole, StackSpot((int)state.BaitRole));

    private IAiMove ChargeSpots()
    {
        var coords = new Vector2?[8];
        for (var k = 0; k < 8; k++)
            coords[(int)state.Numbers[k]] = Flat(OnCircle(state.SafeHeading(k), 19f));
        return AiMove.Create(coords).NaturalOrder();
    }

    private void FaceForVacuumWave()
    {
        if (state.Objects.Exdeath is not { } exdeath) return;
        for (var slot = 0; slot < 8; slot++)
        {
            var member = world.Party.Get(slot);
            if (member is null || !member.IsAlive() || member is not ISimPartyMember pm) continue;
            if (member is SimPlayer && !DebugBotControl.Enabled) continue;
            var away = member.Position - exdeath.Position;
            member.Face(state.Winds[pm.Role] == Wind.Headwind ? member.Position + away : exdeath.Position);
        }
    }
}
