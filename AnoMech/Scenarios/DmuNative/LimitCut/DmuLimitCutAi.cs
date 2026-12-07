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
        ai = new AiManager(world);

        ai.Move(0.5f, StackAtBosses, deadline: 4.4f);
        ai.Move(4.5f, BaitOut, arrivalTime: 7.5f);
        ai.Move(8.3f, TanksIntoStack, arrivalTime: 12.0f);
        ai.Move(8.4f, BaitBack, arrivalTime: 12.6f);
        world.Events.Add(14.94f, MainTankLimitBreakIfBothTanksAreBots);
        world.Events.Add(15.3f, FaceForVacuumWave);
        ai.Gaze(15.3f, 19.85f, ExdeathPosition, lookAway: state.Winds[world.Party.PlayerRole] == Wind.Headwind);
        ai.Move(17.5f, StackForCyclones, arrivalTime: 19.6f);
        ai.Move(20.6f, ChargeSpots, arrivalTime: 30.2f);
        ai.Move(32.7f, ClearForThunder, arrivalTime: 37.5f);
        ai.Order(33.6f, 37.5f, () => FirstTankOntoExdeath());
        world.Events.Add(37.9f, InvulnIfThePlanSaysSo);
        MitigateSharedThunder();
        ai.Move(38.9f, SwapThunderTanks, arrivalTime: 41.2f, deadline: 41.8f);
        ScheduleThunderClearance(36.5f, 38.9f, 42.2f);
        ai.Move(47.0f, GatherMidForBlackHole, deadline: 50.5f);
    }

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["StackAtBosses"] = "Stack in front of the bosses ({where})",
        ["BaitOut"] = "Run out to bait Umbra Smash ({where})",
        ["TanksIntoStack"] = "Tanks join the stack ({where})",
        ["BaitBack"] = "Come back into the stack ({where})",
        ["StackForCyclones"] = "Stack away from Exdeath for the Cyclones ({where})",
        ["ChargeSpots"] = "Stand on the edge at your number's safe spot ({where})",
        ["ClearForThunder"] = "Clear Exdeath for Thunder III ({where})",
        ["FirstTankOntoExdeath"] = "First Thunder tank: stay on Exdeath",
        ["StayClearOfTheThunder"] = "Stay 10 y clear of Exdeath and the Thunder tanks ({where})",
        ["SwapThunderTanks"] = "Thunder tanks swap places ({where})",
        ["ReprisalForSharedThunder"] = "Thunder III: {action} Exdeath before the first hit",
        ["RampartThroughBothThunderSets"] = "Thunder III: {action} now, so it lasts through your hit in the next set too",
        ["ShortMitigationForSharedThunder"] = "Thunder III: {action} just before your hit",
        ["GatherMidForBlackHole"] = "Gather in the middle for Black Hole ({where})",
    };

    private IReadOnlyList<Vector3> ExdeathPosition() => state.Objects.Exdeath is { } exdeath ? [exdeath.Position] : [];

    private (PartyRole First, PartyRole? Second) ThunderRoles => ThunderIIIPlanning.Roles(state.ThunderPlan);
    private PartyRole ThunderBystanderTank => ThunderRoles.First == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;

    private IAiMove ClearForThunder()
    {
        var coords = new Vector2?[8];
        coords[(int)ThunderBystanderTank] = Flat(OnCircle(Hold, 10.6f));
        for (var slot = 2; slot < 8; slot++)
            coords[slot] = Flat(OnCircle(Hold + MathF.PI, 4f) + OnCircle(Hold + MathF.PI / 2f, (slot % 3 - 1) * 1.5f) + OnCircle(Hold + MathF.PI, slot / 3 * 1.5f));
        return AiMove.Create(coords).NaturalOrder();
    }

    private void FirstTankOntoExdeath()
    {
        if (state.Objects.Exdeath is not { } exdeath) return;
        if (world.Party.Get(ThunderRoles.First) is { } first && first.IsAlive()) first.Follow(exdeath);
    }

    private void InvulnIfThePlanSaysSo()
    {
        if (DmuP3Actions.IsInvulnPlan(state.ThunderPlan)) BotActions.UseInvulnerability(world, ThunderRoles.First);
    }

    private void MitigateSharedThunder()
    {
        if (DmuP3Actions.IsInvulnPlan(state.ThunderPlan) || ThunderRoles is not (var first, { } second)) return;
        ai.Order(FirstThunderAt - 5.5f, FirstThunderAt - 3.2f, () => ReprisalForSharedThunder(first));
        ai.Order(FirstThunderAt - 2.8f, FirstThunderAt - 0.3f, () => RampartThroughBothThunderSets(first));
        ai.Order(FirstThunderAt - 2.8f, FirstThunderAt - 0.3f, () => ShortMitigationForSharedThunder(first));
        ai.Order(SecondThunderAt - 2.8f, SecondThunderAt - 0.3f, () => RampartThroughBothThunderSets(second));
        ai.Order(SecondThunderAt - 2.8f, SecondThunderAt - 0.3f, () => ShortMitigationForSharedThunder(second));
    }

    private void ReprisalForSharedThunder(PartyRole tank) => BotActions.ExpectReprisal(world, tank);
    private void RampartThroughBothThunderSets(PartyRole tank) => BotActions.ExpectRampart(world, tank);
    private void ShortMitigationForSharedThunder(PartyRole tank) => BotActions.ExpectShortMitigation(world, tank);

    private IAiMove SwapThunderTanks()
    {
        var (first, second) = ThunderRoles;
        if (second is not { } secondRole) return AiMove.Create().NaturalOrder();
        var a = world.Party.Get(first);
        var b = world.Party.Get(secondRole);
        if (a is null || b is null) return AiMove.Create().NaturalOrder();
        var coords = new Vector2?[8];
        coords[(int)secondRole] = Flat(a.Position);
        coords[(int)first] = Flat(b.Position);
        return AiMove.Create(coords).NaturalOrder();
    }

    private const float FirstThunderAt = 38.57f;
    private const float SecondThunderAt = 41.6f;
    private const float ThunderClearDistance = 10f;
    private const float ThunderClearanceInterval = 0.4f;

    private void ScheduleThunderClearance(float fromTime, float swapTime, float toTime)
    {
        var (first, second) = ThunderRoles;
        for (var t = fromTime; t < swapTime; t += ThunderClearanceInterval)
            world.Events.Add(t, () => ai.Guide("StayClearOfTheThunder", FirstThunderAt, () => EnforceThunderClearanceOnce(first, second)));
        var postSwapExcluded = second ?? first;
        for (var t = swapTime; t <= toTime; t += ThunderClearanceInterval)
            world.Events.Add(t, () => ai.Guide("StayClearOfTheThunder", SecondThunderAt, () => EnforceThunderClearanceOnce(postSwapExcluded, null)));
    }

    private void EnforceThunderClearanceOnce(PartyRole first, PartyRole? second)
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
            if (role == first || (second is { } sec && role == sec)) continue;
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
        coords[(int)state.ChaosTank] = Flat(OnCircle(Hold, 7.5f));
        coords[(int)state.ExdeathTank] = Flat(OnCircle(Hold, 9.1f) + OnCircle(Hold + MathF.PI / 2f, 2.5f));
        for (var slot = 2; slot < 8; slot++) coords[slot] = StackSpot(slot);
        return AiMove.Create(coords).NaturalOrder();
    }

    private static IAiMove GatherMidForBlackHole() =>
        AiMove.Create(
            new(2.5f, 0f), new(-2.5f, 0f),
            new(0f, 1.5f), new(0f, -1.5f),
            new(1f, 1f), new(-1f, 1f), new(1f, -1f), new(-1f, -1f)).NaturalOrder();

    private IAiMove TanksIntoStack()
    {
        var coords = new Vector2?[8];
        coords[(int)PartyRole.MainTank] = StackSpot((int)PartyRole.MainTank);
        coords[(int)PartyRole.OffTank] = StackSpot((int)PartyRole.OffTank);
        return AiMove.Create(coords).NaturalOrder();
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
