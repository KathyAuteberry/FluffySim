using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Umad.UmadConstants;
using AnoMech.Scenarios.Umad;
using AnoMech.Scenarios.Umad.P3BlackHole;

namespace AnoMech.Scenarios.DmuNative.BlackHole;

public sealed class DmuBlackHoleAi : IScenarioAi<DmuBlackHoleState>, ILearnTexts
{
    public string Name => "Mana – Selfmark";
    public string Group => "Mana";

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["StackCentreTanksHoldBossesCentred"] = "Opening: tanks hold Chaos and Exdeath on the middle, everyone else stacks {where}",
        ["StackCentre"] = "Stack in the middle",
        ["DodgeSlap"] = "Slap Happy: take your role's safe spot, {where}",
        ["GrabNewTether"] = "Your selfmark is up: grab your black hole's tether ({where})",
        ["RegrabTetherIfLost"] = "You lost the tether: grab it back ({where})",
        ["PullTether"] = "Pull the tether to {where} so Nothingness misses the stack",
        ["GrabTether"] = "Take over the next tether ({where})",
        ["ReturnToMiddle"] = "Hand off done: back to the middle",
        ["ResolveFirstThunder"] = "Thunder III: get on Exdeath and take both hits",
        ["ResolveSecondThunder"] = "Thunder III: get on Exdeath and take the first hit",
        ["InvulnIfThePlanSaysSo"] = "Invuln the Thunder III: use {action}",
        ["RampartForSharedThunder"] = "Thunder III: {action} now, so it still covers your hit",
        ["SecondaryMitigationForSharedThunder"] = "Thunder III: {action} now, on top of Rampart",
        ["ShortMitigationForSharedThunder"] = "Thunder III: {action} just before your hit",
        ["ExpectInvulnIfThePlanSaysSo"] = "Invuln the Thunder III: use {action}",
        ["SwapFirstThunderTanks"] = "Tank swap for the second Thunder III: {where}",
        ["SwapSecondThunderTanks"] = "Tank swap for the second Thunder III: {where}",
        ["SeatSecondTankBesideFirst"] = "Thunder III: wait 10y beside your co-tank, ready to swap ({where})",
        ["KeepClearOfThunder"] = "Thunder III: get at least 10y away from Exdeath ({where})",
        ["DodgeEdict"] = "Damning Edict: get behind Chaos, {where}",
        ["DodgeEdictAndLookUpon"] = "Damning Edict + Look Upon Me: behind Chaos and outside the line, {where}",
        ["AnchorMtForImplosion"] = "Park Chaos so Implosion faces a known angle: {where}",
        ["DodgeImplosion"] = "Implosion: stand on your safe diagonal, {where}",
        ["DodgeLookUponSplitHolder"] = "Look Upon Me: ride your tether out to {where}, clear of the line",
        ["DodgeLookUponSplitOthers"] = "Look Upon Me: take the edge opposite the tether, {where}",
        ["PrepositionForStomp"] = "Stomp-a-Mole: everyone in the middle for the first Blizzard III",
        ["StompBlizzardCorners"] = "Blizzard III: spread to your corner, {where}",
        ["StompStackAndTowers"] = "Knock Down stack or tower, {where}",
        ["StompSwapWest"] = "Swap stack and towers, {where}",
        ["StompSwapEast"] = "Swap stack and towers, {where}",
        ["RunFromTheLastStack"] = "Blizzard III freezes whoever stands still: start running, {where}",
        ["KeepRunningThroughBlizzard"] = "Keep running until Blizzard III is through, {where}",
    };

    public float ReachFor(string label) => label switch
    {
        "DodgeSlap" or "StackCentre" or "PullTether" => 1.5f,
        "DodgeEdictAndLookUpon" or "StompStackAndTowers" => 1f,
        "StompBlizzardCorners" => 0.8f,
        "DodgeImplosion" => 0.5f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    private int TetherSeat(int seat) => state.MarkerSeat(seat);

    private void PressSelfmarks()
    {
        for (var seat = 0; seat < 8; seat++)
            if (state.Marker(seat) is { } marker && state.Roles.Get(seat) is { } member)
                world.Party.Mark(marker, member);
    }

    private DmuBlackHoleState state = null!;
    private SimWorld world = null!;
    private AiManager ai = null!;

    public void Run(DmuBlackHoleState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        assignedHole.Clear();
        setHoles.Clear();
        implosionChaos = null;
        implosionSpots = null;
        ai = new AiManager(world, BotReaction.Read);

        // Kept here so a peer's debug-bot replay gets it from the same Run.
        world.Events.Add(25.17f, () => state.ScenarioObjects.TetherSortFrom = state.KefkaPosition[0]);
        world.Events.Add(55.70f, () => state.ScenarioObjects.TetherSortFrom = state.KefkaPosition[1]);
        world.Events.Add(89.95f, () => state.ScenarioObjects.TetherSortFrom = state.KefkaPosition[2]);
        world.Events.Add(123.83f, () => state.ScenarioObjects.TetherSortFrom = state.KefkaPosition[3]);

        world.Events.Add(9.5f, PressSelfmarks);
        ai.Move(7f, StackCentreTanksHoldBossesCentred, deadline: 13.4f);
        ai.Move(11f, StackCentre, deadline: 13.4f);
        // No arrivalTime: this wave has four staggered resolves behind one Move, and deferring
        // to the last one wiped the party on the first rows.
        ai.Move(18f, () => DodgeSlap(slapIndex: 0, kefkaIndex: 0), deadline: 22.14f);
        // A full second before GrabTether, or StackCentre's deferred MoveTo cancels the Intercept.
        ai.Move(24.8f, StackCentre, deadline: 32.27f, reaction: BotReaction.Quick);
        ai.Order(26.2f, 28.2f, () => GrabNewTether(tetherIndex: 0, playerIndex: 4));
        ScheduleTetherRegrab(26.6f, 28.2f, tetherIndex: 0, playerIndex: 4);
        ai.Order(28.2f, 32.27f, () => PullTether(playerIndex: 4, clockwise: false));
        ai.Order(32.4f, 34.4f, () => GrabNewTether(() => NewTetherNearest(playerIndex: 4), playerIndex: 4));
        ai.Order(32.4f, 34.4f, () => GrabNewTether(() => 1 - NewTetherNearest(playerIndex: 4), playerIndex: 0));
        ai.Order(34.4f, 39.33f, () => PullTether(playerIndex: 4));
        ai.Order(34.4f, 39.33f, () => PullTether(playerIndex: 0));
        // Follow self-sustains. Right after the 39.33 Nothingness: MT's pull spot can be ~19y from
        // Exdeath, too far to run before the 42.63 hit.
        ai.Order(39.4f, 42.63f, ResolveFirstThunder);
        ai.Order(37.6f, 42.63f, () => ExpectInvulnIfThePlanSaysSo(state.ThunderSet1));
        ai.Order(41.9f, 42.63f, () => InvulnIfThePlanSaysSo(state.ThunderSet1));
        MitigateSharedThunder(ai, state.ThunderSet1, firstHit: 42.63f);
        ai.Move(43.19f, SwapFirstThunderTanks, deadline: 45.63f, reaction: BotReaction.Quick);
        {
            var (set1First, set1Second) = ThunderIIIPlanning.Roles(state.ThunderSet1);
            ScheduleThunderClearance(39.5f, 43.19f, 43.5f, 46.2f, 42.63f, 45.63f, set1First, set1Second);
        }
        ai.Move(46.5f, DodgeEdict, deadline: 50.58f);
        // Sprint: DodgeEdict's spot can be ~20y from the slap target, more than RunSpeed covers
        // in the ~1.7s available.
        ai.Move(50.6f, () => DodgeSlap(slapIndex: 1, kefkaIndex: 1), sprint: true, deadline: 52.59f, previewAt: 46.5f);
        ai.Move(56f, StackCentre, deadline: 62.83f, reaction: BotReaction.Quick);
        ai.Order(58.1f, 60.1f, () => GrabNewTether(tetherIndex: 0, playerIndex: 4));
        ai.Order(58.1f, 60.1f, () => GrabNewTether(tetherIndex: 1, playerIndex: 0));
        ai.Order(58.1f, 60.1f, () => GrabNewTether(tetherIndex: 2, playerIndex: 3));
        ai.Order(60.1f, 62.83f, () => PullTether(playerIndex: 4));
        ai.Order(60.1f, 62.83f, () => PullTether(playerIndex: 0));
        ai.Order(60.1f, 62.83f, () => PullTether(playerIndex: 3));
        ai.Order(64f, 67.93f, () => GrabTether(tetherIndex: 0, playerIndex: 5, intercept: 1f));
        ai.Order(66f, 69f, () => ReturnToMiddle(playerIndex: 4));
        ai.Order(69f, 73.03f, () => GrabTether(tetherIndex: 1, playerIndex: 1, intercept: 1f));
        ai.Order(71f, 74f, () => ReturnToMiddle(playerIndex: 0));
        ai.Move(73.1f, DodgeEdictAndLookUpon, deadline: 77.87f);
        ai.Move(80f, StackCentre, deadline: 83.94f, reaction: BotReaction.Quick);
        ai.Order(82f, 83.94f, ResolveSecondThunder);
        ai.Order(78.9f, 83.94f, () => ExpectInvulnIfThePlanSaysSo(state.ThunderSet2));
        ai.Order(83.2f, 83.94f, () => InvulnIfThePlanSaysSo(state.ThunderSet2));
        MitigateSharedThunder(ai, state.ThunderSet2, firstHit: 83.94f);
        ai.Move(84.5f, SwapSecondThunderTanks, deadline: 86.94f, reaction: BotReaction.Quick);
        {
            var (set2First, set2Second) = ThunderIIIPlanning.Roles(state.ThunderSet2);
            ScheduleThunderClearance(80.5f, 84.5f, 84.9f, 87.5f, 83.94f, 86.94f, set2First, set2Second);
        }
        ai.Move(88f, StackCentre, deadline: 97.12f);
        ai.Order(92.3f, 94.3f, () => GrabNewTether(tetherIndex: 0, playerIndex: 5));
        ai.Order(92.3f, 94.3f, () => GrabNewTether(tetherIndex: 1, playerIndex: 1));
        ai.Order(92.3f, 94.3f, () => GrabNewTether(tetherIndex: 2, playerIndex: 7));
        ai.Order(94.3f, 97.12f, () => PullTether(playerIndex: 5));
        ai.Order(94.3f, 97.12f, () => PullTether(playerIndex: 1));
        ai.Order(94.3f, 97.12f, () => PullTether(playerIndex: 7));
        ai.Order(98f, 102.22f, () => GrabTether(tetherIndex: 0, playerIndex: 6, intercept: 1f));
        ai.Order(100f, 103f, () => ReturnToMiddle(playerIndex: 5));
        ai.Order(103f, 107.32f, () => GrabTether(tetherIndex: 1, playerIndex: 2, intercept: 1f));
        ai.Order(105f, 108f, () => ReturnToMiddle(playerIndex: 1));
        // 7, 6 and 2 hold their tether spots until the wave's holes despawn (~109.3): earlier,
        // a still-tethered hole's next Nothingness would follow them into the stack. Recalled
        // with lead time before Implosion.
        ai.Order(109.5f, 113f, () => ReturnToMiddle(playerIndex: 7));
        ai.Order(110.5f, 114f, () => ReturnToMiddle(playerIndex: 6));
        ai.Order(111.5f, 115f, () => ReturnToMiddle(playerIndex: 2));
        ai.Order(110f, 113.38f, () => AnchorMtForImplosion(kefkaIndex: 3));
        // arrivalTime = each hit's actual resolve time, so a role that needs more than RunSpeed
        // sprints instead of arriving late.
        ai.Move(117f, () => DodgeImplosion(shockwaveIndex: 0, slapIndex: 2, slapKefkaIndex: 3), jitter: 0f, arrivalTime: 119.09f);
        ai.Move(119.2f, () => DodgeImplosion(shockwaveIndex: 1, slapIndex: 2, slapKefkaIndex: 3), jitter: 0f, arrivalTime: 121.11f, previewAt: 117f);
        ai.Move(121.3f, () => DodgeSlap(slapIndex: 2, kefkaIndex: 3), sprint: true, deadline: 123.19f, previewAt: 117f);
        ai.Move(124f, StackCentre, deadline: 130.6f, reaction: BotReaction.Prepared);
        ai.Order(125.9f, 127.9f, () => GrabNewTether(tetherIndex: 0, playerIndex: 6));
        ai.Order(125.9f, 127.9f, () => GrabNewTether(tetherIndex: 1, playerIndex: 2));
        ai.Order(127.9f, 130.6f, () => PullTether(playerIndex: 6));
        ai.Order(127.9f, 130.6f, () => PullTether(playerIndex: 2));
        ai.Order(130.8f, 134f, () => GrabTether(tetherIndex: 0, playerIndex: 2));
        ai.Order(130.8f, 134f, () => ReturnToMiddle(playerIndex: 6));
        ScheduleTetherRegrab(131.2f, 134f, tetherIndex: 0, playerIndex: 2);
        ai.Move(134f, () => DodgeLookUponSplitHolder(tetherPlayerIndex: 2, lookKefkaIndex: 4, leaveWithoutTether: false), sprint: true, deadline: 137.35f);
        ai.Move(134f, () => DodgeLookUponSplitOthers(tetherPlayerIndex: 2, lookKefkaIndex: 4), sprint: true, deadline: 137.35f);
        ai.Move(134.5f, () => DodgeLookUponSplitHolder(tetherPlayerIndex: 2, lookKefkaIndex: 4, leaveWithoutTether: false), sprint: true, deadline: 137.35f);
        ai.Move(135f, () => DodgeLookUponSplitHolder(tetherPlayerIndex: 2, lookKefkaIndex: 4, leaveWithoutTether: true), sprint: true, deadline: 137.35f);
        ai.Move(139f, PrepositionForStomp, deadline: 146.68f);
        ai.Move(147f, StompBlizzardCorners, deadline: 149.68f);
        ai.Move(149.8f, StompStackAndTowers, deadline: 152.13f, previewAt: 147f);
        ai.Move(152.4f, StompSwapWest, deadline: 154.79f, previewAt: 149.8f);
        ai.Move(153.7f, StompSwapEast, deadline: 156.13f, previewAt: 149.8f);
        ai.Stance(157f, BlizzardFreezeAt, keepMoving: true);
        ai.Move(158.3f, RunFromTheLastStack, deadline: BlizzardFreezeAt - 0.3f);
        ai.Move(159.7f, KeepRunningThroughBlizzard, jitter: 0f, deadline: 162.5f, reaction: BotReaction.Quick);
    }

    private static IAiMove StackCentreTanksHoldBossesCentred() =>
        AiMove.Create(
            new(6.0f, 0f),
            new(-3.8f, 0f),
            new(0f, 0f),
            new(0f, 0f),
            new(0f, 0f),
            new(0f, 0f),
            new(0f, 0f),
            new(0f, 0f)).NaturalOrder();

    private static IAiMove StackCentre() => AiMove.All(new(0f, 0f));

    // Right's slots are grouped by role: each cone targets one tank, healer and dps, and the
    // co-members share the target's spot as an intentional shared soak.
    private IAiMove DodgeSlap(int slapIndex, int kefkaIndex)
    {
        var move = SlapSpots(slapIndex, kefkaIndex);
        for (int i = 0; i < 8; i++)
        {
            var member = world.Party.Get(i);
            if (member is null || !member.IsAlive()) continue;
            AnoMech.Core.DiagnosticLog.Info(
                $"[DmuBlackHoleAi] DodgeSlap({slapIndex},{kefkaIndex}): role{i} from ({member.Position.X:F1},{member.Position.Z:F1}) -> target {move[i]}.");
        }
        return move;
    }

    private IAiMove SlapSpots(int slapIndex, int kefkaIndex)
    {
        var direction = state.SlapAttacks[slapIndex] == ActionId.SlapHappy_Right
                            ? state.KefkaPosition[kefkaIndex].Flip()
                            : state.KefkaPosition[kefkaIndex];

        IAiMove move = state.SlapAttacks[slapIndex] == ActionId.SlapHappy_Left
                   ? AiMove.All(new(9f, 0f)).ApplyPositions(direction.Apply).ApplyPositions(p => p.Multiply(1, 9f/7f))
                   : (IAiMove)AiMove.Create(
                                        new(7f, 7f), new(7f, 7f),
                                        new(9f, 0f), new(9f, 0f),
                                        new(7f, -7f), new(7f, -7f), new(7f, -7f), new(7f, -7f))
                                    .NaturalOrder()
                                    .ApplyPositions(direction.Apply);
        return move;
    }

    // First Lightning III from Exdeath: a stack-radius tank buster snapshotted twice,
    // 3s apart, onto whoever is closest to Exdeath. The OT eats both by standing in the
    // middle of Exdeath's hitbox (so it stays the closest); everyone else clears the
    // blast by sliding straight out from Exdeath's centre along their own bearing.
    private const float ThunderBusterRadius = 8f;     // blast radius non-OTs must clear
    private const float ThunderClearDistance = 10f;   // where they park, just past it

    // Follow, not a coordinate snapshot: Exdeath keeps chasing OffTank until RunThunder's freeze.
    private void ResolveFirstThunder()
    {
        if (state.ScenarioObjects.Exdeath is not { } exdeath) return;
        var (first, _) = ThunderIIIPlanning.Roles(state.ThunderSet1);
        if (world.Party.Get((int)first) is not { } firstMember || !firstMember.IsAlive()) return;
        (firstMember as ISimPartyMember)?.UseSprint(3.5f);
        firstMember.Follow(exdeath, speed: AiManager.SprintSpeed);
    }

    private void MitigateSharedThunder(AiManager ai, ThunderIIIAssignment plan, float firstHit)
    {
        if (DmuP3Actions.IsInvulnPlan(plan) || ThunderIIIPlanning.Roles(plan) is not (var first, { } second)) return;
        ai.Order(firstHit - 8.5f, firstHit - 6f, () => RampartForSharedThunder(first));
        ai.Order(firstHit - 6f, firstHit - 3.5f, () => RampartForSharedThunder(second));
        ai.Order(firstHit - 5.8f, firstHit - 3.1f, () => SecondaryMitigationForSharedThunder(first));
        ai.Order(firstHit - 2.9f, firstHit - 0.3f, () => ShortMitigationForSharedThunder(first));
        ai.Order(firstHit - 3f, firstHit - 0.2f, () => SecondaryMitigationForSharedThunder(second));
        ai.Order(firstHit + 0.1f, firstHit + 2.7f, () => ShortMitigationForSharedThunder(second));
    }

    private void RampartForSharedThunder(PartyRole tank) => BotActions.ExpectRampart(world, tank);
    private void SecondaryMitigationForSharedThunder(PartyRole tank) => BotActions.ExpectSecondaryMitigation(world, tank);
    private void ShortMitigationForSharedThunder(PartyRole tank) => BotActions.ExpectShortMitigation(world, tank);

    private void ExpectInvulnIfThePlanSaysSo(ThunderIIIAssignment plan)
    {
        if (DmuP3Actions.IsInvulnPlan(plan)) BotActions.ExpectInvulnerability(world, ThunderIIIPlanning.Roles(plan).First);
    }

    private void InvulnIfThePlanSaysSo(ThunderIIIAssignment plan)
    {
        if (DmuP3Actions.IsInvulnPlan(plan)) BotActions.UseInvulnerability(world, ThunderIIIPlanning.Roles(plan).First);
    }

    private void ResolveSecondThunder()
    {
        if (state.ScenarioObjects.Exdeath is not { } exdeath) return;
        var (first, _) = ThunderIIIPlanning.Roles(state.ThunderSet2);
        if (world.Party.Get((int)first) is { } firstMember && firstMember.IsAlive())
            firstMember.Follow(exdeath);
    }

    // Shared by both sets' swap: after the first hit the two tanks trade spots, so "first"
    // slides into the middle and "second" takes over the seat. Reads live positions (Exdeath
    // is frozen across both hits). No-op if this set's plan doesn't call for a swap.
    private IAiMove SwapThunderTanks(ThunderIIIAssignment plan)
    {
        var (first, second) = ThunderIIIPlanning.Roles(plan);
        if (second is not { } secondRole) return AiMove.Create().NaturalOrder();
        var a = world.Party.Get(first);
        var b = world.Party.Get(secondRole);
        if (a is null || b is null) return AiMove.Create().NaturalOrder();

        var coords = new Vector2?[8];
        coords[(int)secondRole] = new Vector2(a.Position.X, a.Position.Z);
        coords[(int)first]      = new Vector2(b.Position.X, b.Position.Z);
        return AiMove.Create(coords).NaturalOrder();
    }

    private IAiMove SwapFirstThunderTanks() => SwapThunderTanks(state.ThunderSet1);
    private IAiMove SwapSecondThunderTanks() => SwapThunderTanks(state.ThunderSet2);

    // Keeps every other role at least ThunderClearDistance from Exdeath, reasserted repeatedly
    // rather than predicted once, since Exdeath keeps chasing OffTank. Exdeath only: MainTank
    // permanently follows Chaos, and only Exdeath casts Thunder III.
    private void SeatSecondTankBesideFirst(PartyRole first, PartyRole? second)
    {
        // Re-seated against first's live position each check; first is still converging on Exdeath.
        if (second is { } secondRole
            && world.Party.Get((int)first) is { } firstMember && firstMember.IsAlive()
            && world.Party.Get((int)secondRole) is { } secondMember && secondMember.IsAlive())
        {
            var firstPos = new Vector2(firstMember.Position.X, firstMember.Position.Z);
            var secondPos = new Vector2(secondMember.Position.X, secondMember.Position.Z);
            var offset = secondPos - firstPos;
            if (offset.LengthSquared() < ThunderClearDistance * ThunderClearDistance)
            {
                var outward = firstPos.LengthSquared() > 1f ? RotateVec(Vector2.Normalize(-firstPos), MathF.PI / 2f)
                    : offset.LengthSquared() > 1e-4f ? Vector2.Normalize(offset)
                    : new Vector2(1f, 0f);
                var seat = firstPos + outward * ThunderClearDistance;
                // The seat can land past the wall when first is near the edge.
                var seatClearRadius = ArenaRadius - 1f;
                if (seat.LengthSquared() > seatClearRadius * seatClearRadius)
                    seat = seat.LengthSquared() > 1e-4f ? Vector2.Normalize(seat) * seatClearRadius : seat;
                secondMember.MoveTo(new Vector3(seat.X, 0f, seat.Y));
            }
        }
    }

    private void KeepClearOfThunder(PartyRole first, PartyRole? second)
    {
        if (state.ScenarioObjects.Exdeath is { } exdeath && exdeath.IsAlive())
        {
            var bossPos = new Vector2(exdeath.Position.X, exdeath.Position.Z);
            for (int i = 0; i < 8; i++)
            {
                var role = (PartyRole)i;
                if (role == first || (second is { } sec && role == sec)) continue;
                if (world.Party.Get(i) is not { } member || !member.IsAlive()) continue;
                var pos = new Vector2(member.Position.X, member.Position.Z);
                var offset = pos - bossPos;
                if (offset.LengthSquared() >= ThunderClearDistance * ThunderClearDistance) continue;
                var dir = offset.LengthSquared() > 1e-4f ? Vector2.Normalize(offset) : new Vector2(1f, 0f);
                var target = bossPos + dir * ThunderClearDistance;
                // "Away from Exdeath" can point through the wall when Exdeath is near the edge.
                var clearRadius = ArenaRadius - 1f;
                if (target.LengthSquared() > clearRadius * clearRadius)
                    target = target.LengthSquared() > 1e-4f ? Vector2.Normalize(target) * clearRadius : target;
                member.MoveTo(new Vector3(target.X, 0f, target.Y));
            }
        }
    }

    // Paused from swapStart to swapLand: seat-reassertion would cancel SwapThunderTanks
    // mid-crossing. After the swap, second is settled at the boss and first is a normal bystander.
    private const float ThunderClearanceInterval = 0.4f;

    private void ScheduleThunderClearance(float fromTime, float swapStart, float swapLand, float toTime, float firstHit, float secondHit, PartyRole first, PartyRole? second)
    {
        for (var t = fromTime; t < swapStart; t += ThunderClearanceInterval)
        {
            ai.Order(t, swapStart, () => SeatSecondTankBesideFirst(first, second));
            ai.Order(t, firstHit, () => KeepClearOfThunder(first, second));
        }
        var postSwapExcluded = second ?? first;
        for (var t = swapLand; t <= toTime; t += ThunderClearanceInterval)
            ai.Order(t, secondHit, () => KeepClearOfThunder(postSwapExcluded, null));
    }

    // Dodge the edict by tucking just behind the casting boss, but as close to arena
    // center as the rect allows so the follow-up slap dodge is a short hop. The edict
    // is a forward rect, so the whole half-plane behind the boss is safe; take the
    // point in it nearest center.
    private IAiMove DodgeEdict()
    {
        var boss = state.ScenarioObjects.Chaos;
        if (boss is null) return StackCentre();

        var bossPos = new Vector2(boss.Position.X, boss.Position.Z);
        var fwd = new Vector2(MathF.Sin(boss.Rotation), MathF.Cos(boss.Rotation));
        const float margin = 3f;   // clearance behind the boss (the rect's back edge)

        // Nearest point to center in the safe half-plane (P - bossPos)·fwd <= -margin.
        var s = margin - Vector2.Dot(bossPos, fwd);
        var target = s > 0f ? -fwd * s : Vector2.Zero;
        AnoMech.Core.DiagnosticLog.Info(
            $"[DmuBlackHoleAi] DodgeEdict: boss at ({bossPos.X:F1},{bossPos.Y:F1}) rot={boss.Rotation:F3} -> target ({target.X:F1},{target.Y:F1}).");
        return AiMove.All(target);
    }

    // Damning Edict (rect 60x80 projected from the boss) and Look Upon Me and Despair
    // (rect 100x16 along the KefkaPosition[2] axis through center) snapshot only ~1.4s
    // apart — too tight to dodge in two hops. Hold one spot safe from both: behind the
    // edict boss and clear of the Look-Upon corridor.
    private IAiMove DodgeEdictAndLookUpon()
    {
        var theta = state.KefkaPosition[2].RadiansFromNorth;
        var axis = new Vector2(-MathF.Sin(theta), MathF.Cos(theta));     // Look-Upon line direction
        var lookRight = new Vector2(MathF.Cos(theta), MathF.Sin(theta)); // perpendicular to it
        const float lookSafe = 11f;   // past the 8y half-width, with margin
        const float behind = 3f;      // distance to stand behind the boss

        var boss = state.ScenarioObjects.Chaos;
        if (boss is null) return AiMove.All(lookRight * lookSafe);

        var bossPos = new Vector2(boss.Position.X, boss.Position.Z);
        var fwd = new Vector2(MathF.Sin(boss.Rotation), MathF.Cos(boss.Rotation));
        var denom = Vector2.Dot(axis, fwd);

        float Fwd(Vector2 p) => Vector2.Dot(p - bossPos, fwd);   // < 0 = behind the boss

        // A corridor edge offset by sign*lookSafe (always clear of Look-Upon), slid along
        // the line only as far as needed to sit at least `behind` the boss. The slide is
        // capped at the arena wall: with the boss facing nearly across the line it would
        // otherwise run tens of yards out.
        Vector2 Seat(float sign)
        {
            var edge = lookRight * (sign * lookSafe);
            var f = Fwd(edge);
            if (f <= -behind || MathF.Abs(denom) < 0.1f) return edge;
            var maxSlide = MathF.Sqrt((ArenaRadius - 1f) * (ArenaRadius - 1f) - lookSafe * lookSafe);
            var t = Math.Clamp((-behind - f) / denom, -maxSlide, maxSlide);
            return edge + axis * t;
        }

        var a = Seat(1f);
        var b = Seat(-1f);
        bool aOk = Fwd(a) < -1f, bOk = Fwd(b) < -1f;
        var seat = aOk == bOk ? (a.LengthSquared() <= b.LengthSquared() ? a : b) : (aOk ? a : b);

        bool Safe(Vector2 p) => Fwd(p) < -1f && MathF.Abs(Vector2.Dot(p, lookRight)) >= LookUponHalfWidth + 0.5f;
        var tankSpot = new[] { seat, lookRight * TankReach, -lookRight * TankReach }
                       .Select(p => TankHold(bossPos, p))
                       .FirstOrDefault(Safe, seat);
        return EveryoneButTanks(seat, tankSpot);
    }

    private const float LookUponHalfWidth = 8f;
    private const float TankReach = DmuBlackHoleScenario.BossHoldRadius - 1f;

    private Vector2 TankHold(Vector2 chaos, Vector2 spot)
    {
        var away = spot - chaos;
        return away.Length() <= TankReach ? spot : chaos + Vector2.Normalize(away) * TankReach;
    }

    private IAiMove EveryoneButTanks(Vector2 spot, Vector2 tankSpot)
    {
        var coords = Enumerable.Repeat<Vector2?>(spot, 8).ToArray();
        coords[(int)state.ChaosTank] = tankSpot;
        coords[(int)state.ExdeathTank] = tankSpot;
        return AiMove.Create(coords).NaturalOrder();
    }

    // Implosion fires two +-45deg Shockwave cones from Chaos, the axis rotating 90deg between
    // the two shockwaves, so the only bearings safe from both are the four diagonals at 45deg
    // to the cone axis. Each role takes the point on any diagonal, clear of the slap circles,
    // nearest its own DodgeSlap spot: the slap-dodge follows with under 2s to get there. Each
    // shockwave then leans a few degrees off the diagonal toward the perpendicular of its own
    // cone so neither dodge stands on the (hit-counting) cone edge.
    private const float SideTieTolerance = 1e-3f;
    private const float ArenaRadius = 20f;             // ~outer Black Hole ring (z=-17), tune in-game
    private const float ImplosionBorderInset = 1f;
    private const float ImplosionMinChaosDistance = 4f; // closer in, the lean clears the cone edge by too little
    private const float ImplosionConeLean = 0.18f;     // ~10deg off the cone edge
    private const float SlapRadius = 13f;
    private const float SlapClearance = 1.5f;

    // Chaos resumes chasing the MT once the cast ends, but the shockwave helpers keep the
    // placement they copied, so both dodges read Chaos once.
    private (Vector2 Centre, float Rotation)? implosionChaos;
    private (int Diagonal, float Distance)[]? implosionSpots;

    private IAiMove DodgeImplosion(int shockwaveIndex, int slapIndex, int slapKefkaIndex)
    {
        var boss = state.ScenarioObjects.Chaos;
        if (boss is null) return StackCentre();

        if (shockwaveIndex == 0 || implosionChaos is null)
            implosionChaos = (new Vector2(boss.Position.X, boss.Position.Z), boss.Rotation);
        var (c, rotation) = implosionChaos.Value;
        var baseAxis = rotation + (state.ImplosionAttack == ActionId.LongitudinalImplosion ? 0f : MathF.PI / 2f);

        if (shockwaveIndex == 0 || implosionSpots is null)
            implosionSpots = PickImplosionSpots(c, baseAxis, slapIndex, slapKefkaIndex);

        var coneAxisAngle = baseAxis + shockwaveIndex * (MathF.PI / 2f);
        var coords = new Vector2?[8];
        for (var i = 0; i < 8; i++)
        {
            var (diagonal, distance) = implosionSpots[i];
            coords[i] = ImplosionSpot(c, baseAxis, coneAxisAngle, diagonal, distance);
        }
        return AiMove.Create(coords).NaturalOrder();
    }

    private (int Diagonal, float Distance)[] PickImplosionSpots(Vector2 c, float baseAxis, int slapIndex, int slapKefkaIndex)
    {
        var slapSpots = SlapSpots(slapIndex, slapKefkaIndex);
        var slapCentres = SlapCentres(slapIndex, slapKefkaIndex);
        var spots = new (int, float)[8];
        for (var i = 0; i < 8; i++)
        {
            var goal = slapSpots[i] ?? Vector2.Zero;
            var bestCost = float.MaxValue;
            for (var k = 0; k < 4; k++)
            {
                var d = Diagonal(baseAxis, k);
                var maxDistance = MathF.Min(RayToArenaBorder(c, RotateVec(d, ImplosionConeLean)),
                                            RayToArenaBorder(c, RotateVec(d, -ImplosionConeLean))) - ImplosionBorderInset;
                if (i == (int)state.ChaosTank || i == (int)state.ExdeathTank) maxDistance = MathF.Min(maxDistance, TankReach);
                for (var t = ImplosionMinChaosDistance; t <= maxDistance; t += 0.25f)
                {
                    var first = ImplosionSpot(c, baseAxis, baseAxis, k, t);
                    var second = ImplosionSpot(c, baseAxis, baseAxis + MathF.PI / 2f, k, t);
                    var clearance = MathF.Min(SlapClearanceAt(first, slapCentres), SlapClearanceAt(second, slapCentres));
                    var cost = Vector2.Distance(second, goal) + MathF.Max(0f, -clearance) * 100f;
                    if (cost < bestCost) { bestCost = cost; spots[i] = (k, t); }
                }
            }
        }
        return spots;
    }

    private static Vector2 Diagonal(float baseAxis, int k)
    {
        var theta = baseAxis + MathF.PI / 4f + k * (MathF.PI / 2f);
        return new Vector2(MathF.Sin(theta), MathF.Cos(theta));
    }

    private static Vector2 ImplosionSpot(Vector2 c, float baseAxis, float coneAxisAngle, int diagonal, float distance)
    {
        var dir = Diagonal(baseAxis, diagonal);
        var coneAxis = new Vector2(MathF.Sin(coneAxisAngle), MathF.Cos(coneAxisAngle));
        var perp = RotateVec(coneAxis, MathF.PI / 2f);
        if (Vector2.Dot(perp, dir) < 0f) perp = -perp;
        var lean = MathF.Sign(dir.X * perp.Y - dir.Y * perp.X) * ImplosionConeLean;
        return c + RotateVec(dir, lean) * distance;
    }

    private Vector2[] SlapCentres(int slapIndex, int kefkaIndex)
    {
        var mul = state.SlapAttacks[slapIndex] == ActionId.SlapHappy_Left ? -1f : 1f;
        return Enumerable.Range(0, 3)
                         .Select(row => state.KefkaPosition[kefkaIndex].Apply(new Vector3(10f * mul, 0f, -10f + row * 10f)))
                         .Select(p => new Vector2(p.X, p.Z))
                         .ToArray();
    }

    private static float SlapClearanceAt(Vector2 p, Vector2[] slapCentres) =>
        slapCentres.Min(centre => Vector2.Distance(p, centre)) - SlapRadius - SlapClearance;

    // Distance from `from` (inside the arena) along unit `dir` to the arena-circle border.
    private static float RayToArenaBorder(Vector2 from, Vector2 dir)
    {
        var proj = Vector2.Dot(from, dir);
        return -proj + MathF.Sqrt(proj * proj + ArenaRadius * ArenaRadius - from.LengthSquared());
    }

    // Rotate an XZ vector by `radians` (CCW in the X->Z plane).
    private static Vector2 RotateVec(Vector2 v, float radians)
    {
        var cos = MathF.Cos(radians);
        var sin = MathF.Sin(radians);
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }

    // Park the Chaos tank 45 degrees clockwise from Kefka's facing (Kefka sits centre, oriented
    // to KefkaPosition[kefkaIndex]) so Chaos, held on the centre, turns to that known angle
    // before the implosion cast locks in its cone axis.
    private void AnchorMtForImplosion(int kefkaIndex)
    {
        var mt = world.Party.Get(state.ChaosTank);
        if (mt is null) return;
        var spot = state.KefkaPosition[kefkaIndex].Rotate(1).Apply(new Vector3(0f, 0f, -5f));
        mt.MoveTo(spot);
    }

    private void ReturnToMiddle(int playerIndex)
    {
        if (state.Roles.Get(TetherSeat(playerIndex)) is not { } player) return;
        (player as ISimPartyMember)?.UseSprint(player.Position.Length() / AiManager.SprintSpeed + 1f);
        world.BotMovement.Move(player, Vector3.Zero, speed: AiManager.SprintSpeed, reaction: BotReaction.None);
    }

    private int NewTetherNearest(int playerIndex)
    {
        var player = state.Roles.Get(TetherSeat(playerIndex));
        var newSet = state.ScenarioObjects.Tethers.Take(2).ToList();
        if (player is null || newSet.Count < 2 || newSet.Any(t => t.A is null)) return 0;
        return Vector3.Distance(newSet[0].A!.Position, player.Position) <= Vector3.Distance(newSet[1].A!.Position, player.Position) ? 0 : 1;
    }

    // Look Upon (rect along the KefkaPosition[lookKefkaIndex] axis through centre, 16y
    // wide) split. The tether holder rides the last black hole's tether out to the arena
    // edge, but the hole's bearing may sit in the Look-Upon corridor; nudge it ±45° to the
    // side that clears the line and send the holder there. The rest take the opposite edge
    // (180°), which the centre-symmetric corridor leaves equally clear.
    private Vector3 LookUponHolderSpot(int holderSeat, int lookKefkaIndex)
    {
        var theta = state.KefkaPosition[lookKefkaIndex].RadiansFromNorth;   // Look-Upon line bearing

        // Bearing centre→black hole the holder is tethered to. Falls back to the line's
        // perpendicular (always clear) if no active tether is readable.
        var holder = state.Roles.Get(holderSeat);
        var blackHole = (TetherHeldBy(holder) ?? state.ScenarioObjects.Tethers.FirstOrDefault())?.A;
        var alpha = blackHole is { } bh
                        ? MathF.Atan2(bh.Position.X, -bh.Position.Z)
                        : theta + MathF.PI / 2f;

        // Of alpha±45°, at least one clears the 8y half-width corridor (edge perpendicular
        // = edge·|sin(β-θ)|, ≥ 12.7y even with the hole on the line). Take the side farther
        // from the line — the larger |sin(β-θ)| — which is always the safe one. A hole on the
        // line or square to it ties, and the tie goes to `plus` on every client: a peer's copy
        // of the hole stands a float rounding away from the host's.
        var plus = alpha + MathF.PI / 4f;
        var minus = alpha - MathF.PI / 4f;
        var beta = MathF.Abs(MathF.Sin(minus - theta)) > MathF.Abs(MathF.Sin(plus - theta)) + SideTieTolerance ? minus : plus;

        const float edge = 18f;   // ride out to the arena edge, past the hole's r=17 ring
        return new Vector3(edge * MathF.Sin(beta), 0f, -edge * MathF.Cos(beta));
    }

    // Both trips sprint against a 3.67s deadline. tetherPlayerIndex is a slot into state.Roles,
    // not a PartyRole ordinal.
    private IAiMove DodgeLookUponSplitHolder(int tetherPlayerIndex, int lookKefkaIndex, bool leaveWithoutTether)
    {
        var holderSeat = TetherSeat(tetherPlayerIndex);
        var coords = new Vector2?[8];
        if (!leaveWithoutTether && TetherHeldBy(state.Roles.Get(holderSeat)) is null)
            return AiMove.Create(coords).NaturalOrder();
        var holderSpot = LookUponHolderSpot(holderSeat, lookKefkaIndex);
        var holderRole = state.Roles[holderSeat];
        coords[(int)holderRole] = new Vector2(holderSpot.X, holderSpot.Z);
        return AiMove.Create(coords).NaturalOrder();
    }

    private IAiMove DodgeLookUponSplitOthers(int tetherPlayerIndex, int lookKefkaIndex)
    {
        var holderSeat = TetherSeat(tetherPlayerIndex);
        var holderSpot = LookUponHolderSpot(holderSeat, lookKefkaIndex);
        var holderRole = state.Roles[holderSeat];
        var others = new Vector2(-holderSpot.X, -holderSpot.Z);
        var theta = state.KefkaPosition[lookKefkaIndex].RadiansFromNorth;
        var lookRight = new Vector2(MathF.Cos(theta), MathF.Sin(theta));
        var coords = new Vector2?[8];
        for (int i = 0; i < 8; i++)
            if ((PartyRole)i != holderRole)
                coords[i] = others;
        if (state.ChaosTank != holderRole)
            coords[(int)state.ChaosTank] = lookRight * (MathF.Sign(Vector2.Dot(others, lookRight)) * TankReach);
        if (state.ExdeathTank != holderRole)
            coords[(int)state.ExdeathTank] = lookRight * (MathF.Sign(Vector2.Dot(others, lookRight)) * TankReach);
        return AiMove.Create(coords).NaturalOrder();
    }

    // The hole (tether.A) each player's last GrabTether sent them to. PassableEnd seeds an
    // unrelated hole's tether with a random member, so PullTether must pull on the assigned
    // hole, not whatever tether the player happens to hold. The hole, not the SimTether: a
    // peer recreates its local SimTether on every endpoint change.
    private readonly Dictionary<int, SimCharacter?> assignedHole = new();

    // The hole each new set's grab took, by when that grab was due. The host swaps one set for the
    // next in a frame, but a peer's client shows the swap about a round trip after the clock that
    // times its grab, still showing the last set's tethers until then.
    private readonly Dictionary<SimCharacter, float> setHoles = new();

    private const float NewSetPollSeconds = 0.05f;
    private const float NewSetMaxWaitSeconds = 3f;
    private const float PullAfterGrabSeconds = 2f;

    // A new set's tether, grabbed once this client shows the set: a tether at tetherIndex, and none
    // of a hole an earlier set's grab took.
    private void GrabNewTether(int tetherIndex, int playerIndex) => GrabNewTether(() => tetherIndex, playerIndex);

    private void GrabNewTether(Func<int> pickTether, int playerIndex) => GrabNewTether(pickTether, playerIndex, world.Events.Elapsed, 0f);

    private void GrabNewTether(Func<int> pickTether, int playerIndex, float dueAt, float waited)
    {
        var tethers = state.ScenarioObjects.Tethers;
        var tetherIndex = pickTether();
        var shown = tetherIndex < tethers.Count
                    && !tethers.Any(t => t.A is { } hole && setHoles.TryGetValue(hole, out var at) && at < dueAt);
        if (!shown && waited < NewSetMaxWaitSeconds)
        {
            world.Events.Add(NewSetPollSeconds, () => GrabNewTether(pickTether, playerIndex, dueAt, waited + NewSetPollSeconds));
            return;
        }
        if (waited > 0f)
            AnoMech.Core.DiagnosticLog.Info($"[DmuBlackHoleAi] GrabTether: the new set showed {waited:F2}s after the grab was due{(shown ? "" : " -- gave up waiting")}.");
        if (GrabTether(tetherIndex, playerIndex)?.A is not { } hole) return;
        setHoles.TryAdd(hole, dueAt);
        world.Events.Add(TetherRegrabInterval, () => HoldOnTo(hole, playerIndex, dueAt));
    }

    // Back into the hole's tether line, as a player keeps stepping in, until this client shows the
    // tether on them: over a slow link the walk can end beside a line that has since moved, and a
    // teammate still walking back to the middle can take it over.
    private void HoldOnTo(SimCharacter hole, int playerIndex, float dueAt)
    {
        var player = state.Roles.Get(TetherSeat(playerIndex));
        var tether = state.ScenarioObjects.Tethers.FirstOrDefault(t => ReferenceEquals(t.A, hole));
        if (player is null || tether is null) return;
        var held = ReferenceEquals(tether.B, player);
        if (world.Events.Elapsed >= dueAt + (held ? PullAfterGrabSeconds : NewSetMaxWaitSeconds)) return;
        if (!held && !player.IsIntercepting) player.Intercept(tether, 3f);
        world.Events.Add(TetherRegrabInterval, () => HoldOnTo(hole, playerIndex, dueAt));
    }

    private SimTether? GrabTether(int tetherIndex, int playerIndex, float intercept = 3f)
    {
        var seat = TetherSeat(playerIndex);
        var player = state.Roles.Get(seat);
        var tether = state.ScenarioObjects.Tethers.ElementAtOrDefault(tetherIndex);
        assignedHole[seat] = tether?.A;
        var role = (player as ISimPartyMember)?.Role.ToString() ?? $"player#{seat}";
        if (tether is null)
        {
            AnoMech.Core.DiagnosticLog.Warn($"[DmuBlackHoleAi] GrabTether: tetherIndex {tetherIndex} not found in ScenarioObjects.Tethers ({state.ScenarioObjects.Tethers.Count} known) -- {role} sent nowhere.");
            return null;
        }
        var bh = tether.A is { } a ? new Vector2(a.Position.X, a.Position.Z) : Vector2.Zero;
        var from = player is null ? "(no player)" : $"({player.Position.X:F1},{player.Position.Z:F1})";
        AnoMech.Core.DiagnosticLog.Info($"[DmuBlackHoleAi] GrabTether: {role} intercepting tetherIndex {tetherIndex} (black hole at ({bh.X:F1},{bh.Y:F1})) from {from}, margin={intercept}.");
        player?.Intercept(tether, intercept);
        return tether;
    }

    // Grab only starts the walk, and a black hole can be ~17y out; a Pull that lands before
    // arrival would otherwise no-op and strand the player.
    private const int PullTetherMaxRetries = 4;

    private void PullTether(int playerIndex, bool clockwise = true, int retriesLeft = PullTetherMaxRetries)
    {
        var seat = TetherSeat(playerIndex);
        var player = state.Roles.Get(seat);
        var role = (player as ISimPartyMember)?.Role.ToString() ?? $"player#{seat}";
        // Only the assigned hole's tether counts (see assignedHole); re-resolved each call.
        var hole = assignedHole.GetValueOrDefault(seat);
        var assigned = hole is null ? null : state.ScenarioObjects.Tethers.FirstOrDefault(t => ReferenceEquals(t.A, hole));
        if (assigned is not { A: { } blackHole, B: { } held } || !ReferenceEquals(held, player))
        {
            AnoMech.Core.DiagnosticLog.Warn($"[DmuBlackHoleAi] PullTether: {role} does not hold their assigned tether yet -- pull skipped (still mid-Intercept, grab never happened, or a different hole's random seed briefly gave them someone else's). Current pos ({player?.Position.X:F1},{player?.Position.Z:F1}). Retries left: {retriesLeft}.");
            if (retriesLeft > 0)
                world.Events.Add(1f, () => PullTether(playerIndex, clockwise, retriesLeft - 1));
            return;
        }
        var bhPos = new Vector2(blackHole.Position.X, blackHole.Position.Z);
        var heldPos = new Vector2(held.Position.X, held.Position.Z);
        // Pull spot, then nudged 1.5y farther from the black hole along the bh→player axis.
        var rawSpot = PullSpot(bhPos, clockwise) + Vector2.Normalize(heldPos - bhPos) * 1.5f;
        // The raw spot can coincide with a passive hole's avoid radius (both ~14y out), where
        // ClampOutside and Steer fight and the bot stalls; push it clear up front.
        if ((ReferenceEquals(player, world.Party.Get(state.ChaosTank)) || ReferenceEquals(player, world.Party.Get(state.ExdeathTank))) && rawSpot.Length() > TankReach)
            rawSpot = Vector2.Normalize(rawSpot) * TankReach;
        var spot = world.Obstacles.ClampOutside(rawSpot, margin: 2f);
        AnoMech.Core.DiagnosticLog.Info($"[DmuBlackHoleAi] PullTether: {role} held at ({heldPos.X:F1},{heldPos.Y:F1}), black hole at ({bhPos.X:F1},{bhPos.Y:F1}) -- moving to ({spot.X:F1},{spot.Y:F1}) (dist {Vector2.Distance(heldPos, spot):F1}y){(spot != rawSpot ? $" [nudged from ({rawSpot.X:F1},{rawSpot.Y:F1}) to clear an obstacle]" : "")}.");
        player?.MoveTo(new Vector3(spot.X, 0f, spot.Y));
    }

    // A teammate walking through the beam takes the tether, and Intercept ends once the grab lands.
    private const float TetherRegrabInterval = 0.4f;

    private void ScheduleTetherRegrab(float fromTime, float toTime, int tetherIndex, int playerIndex)
    {
        for (var t = fromTime; t < toTime; t += TetherRegrabInterval)
            ai.Order(t, toTime, () => RegrabTetherIfLost(tetherIndex, playerIndex));
    }

    private void RegrabTetherIfLost(int tetherIndex, int playerIndex)
    {
        var player = state.Roles.Get(TetherSeat(playerIndex));
        if (player is null || player.IsIntercepting || TetherHeldBy(player) is not null) return;
        GrabTether(tetherIndex, playerIndex);
    }

    private SimTether? TetherHeldBy(SimCharacter? player) =>
        player is null
            ? null
            : state.ScenarioObjects.Tethers.FirstOrDefault(t => ReferenceEquals(t.B, player));

    // Non-tether players hold centre for the whole wave, so a pulled hole must clear
    // Nothingness's radius from there; 8y still tagged the stack.
    private const float TetherPullRadius = 14f;

    // Yan: the first tether is pulled counter-clockwise, every later set clockwise.
    private static Vector2 PullSpot(Vector2 cardinal, bool clockwise)
    {
        var dir = Vector2.Normalize(cardinal);
        var c = MathF.Cos(MathF.PI / 3f);
        var s = MathF.Sin(MathF.PI / 3f) * (clockwise ? 1f : -1f);
        return new Vector2(dir.X * c - dir.Y * s, dir.X * s + dir.Y * c) * TetherPullRadius;
    }

    // Stomp a Mole resolves in Kefka's spawn frame (KefkaPosition[4]): the two towers
    // sit ±10 along Kefka's east-west, the spreads/stacks along its north-south. All the
    // formations below are authored in that frame and rotated onto it. Roles split into a
    // support group (0-3) and a DPS group (4-7); within each, even indices are the "west"
    // pair and odd indices the "east" pair, so a role's side is consistent from the
    // preposition through the corner spread to the towers.
    private static readonly int[] SupportGroup = [0, 1, 2, 3];
    private static readonly int[] DpsGroup = [4, 5, 6, 7];
    private const float BlizzardFreezeAt = DmuBlackHoleScenario.BlizzardFreezeAt;
    private const float StompTowerX = 10f;        // tower offset along Kefka's east-west axis
    private const float StompTowerPairGap = 1.5f; // the two soakers straddle the tower centre

    // Whichever group owns the first stack marker (StackTargets[0], always one support +
    // one DPS) stacks first; the other group takes the towers first, then they trade.
    private bool SupportsStackFirst() => !state.StackTargets[0].IsDps();

    // Yan: everyone drops the first spread in the middle.
    private IAiMove PrepositionForStomp() =>
        AiMove.Create(Vector2.Zero, Vector2.Zero, Vector2.Zero, Vector2.Zero,
                    Vector2.Zero, Vector2.Zero, Vector2.Zero, Vector2.Zero)
              .NaturalOrder();

    // First BlizzardIII spreads drop on the prepositioned spots; step out to the four
    // intercardinal corners two-per-corner (supports north, DPS south, west pair vs east).
    // The x=±10 seats are 7.5y from the nearer tower spot: Blizzard's r=6 puddle plus two
    // seats' jitter ruled out the 6.5y a symmetric corner gave.
    private IAiMove StompBlizzardCorners() =>
        AiMove.Create(
                  new(-8f, -10f), new(8f, -10f), new(-10f, -9f), new(10f, -9f),
                  new(-8f, 10f), new(8f, 10f), new(-10f, 9f), new(10f, 9f))
              .NaturalOrder()
              .ApplyPositions(state.KefkaPosition[4].Apply);

    // Second spread has dropped on the corners: the stacking group collapses to centre
    // for the first knockback stack, the other group pairs onto the two towers.
    private IAiMove StompStackAndTowers()
    {
        var coords = new Vector2?[8];
        foreach (var r in SupportsStackFirst() ? SupportGroup : DpsGroup) coords[r] = Vector2.Zero;
        PlaceOnTowers(coords, SupportsStackFirst() ? DpsGroup : SupportGroup);
        return AiMove.Create(coords).NaturalOrder().ApplyPositions(state.KefkaPosition[4].Apply);
    }

    // The swap is staggered by side because the west tower resolves ~1.3s before the east:
    // the west pairs trade the moment the first stack and the west tower are done, the east
    // pairs only once the east tower has resolved (StompSwapEast). Each half sends the old
    // tower pair back to centre for the second stack and the old stack pair out to its tower.
    private IAiMove StompSwapWest() => StompSwapHalf(0, 2, -StompTowerX);
    private IAiMove StompSwapEast() => StompSwapHalf(1, 3, StompTowerX);

    // pairA/pairB are the two group-array indices making up this side's pair; towerX is
    // the tower they trade onto/off of.
    private IAiMove StompSwapHalf(int pairA, int pairB, float towerX)
    {
        var newTower = SupportsStackFirst() ? SupportGroup : DpsGroup; // old stackers now soak
        var newStack = SupportsStackFirst() ? DpsGroup : SupportGroup; // old soakers now stack
        var coords = new Vector2?[8];
        coords[newTower[pairA]] = new Vector2(towerX, -StompTowerPairGap);
        coords[newTower[pairB]] = new Vector2(towerX, StompTowerPairGap);
        coords[newStack[pairA]] = Vector2.Zero;
        coords[newStack[pairB]] = Vector2.Zero;
        return AiMove.Create(coords).NaturalOrder().ApplyPositions(state.KefkaPosition[4].Apply);
    }

    private IAiMove RunFromTheLastStack() => FreezeRun(-6f, 4f, -8f, 6f);
    private IAiMove KeepRunningThroughBlizzard() => FreezeRun(5f, 13f, 3f, 15f);

    // Supports run north of Kefka's east-west axis and DPS south of it. Each pair starts on the side
    // of its own tower: sent across, it would turn back halfway and be there, standing, at the hit.
    private IAiMove FreezeRun(float westA, float eastA, float westB, float eastB) =>
        AiMove.Create(
                  new(westA, -9f), new(eastA, -9f), new(westB, -9.5f), new(eastB, -9.5f),
                  new(westA, 9f), new(eastA, 9f), new(westB, 9.5f), new(eastB, 9.5f))
              .NaturalOrder()
              .ApplyPositions(state.KefkaPosition[4].Apply);

    private static void PlaceOnTowers(Vector2?[] coords, int[] group)
    {
        coords[group[0]] = new Vector2(-StompTowerX, -StompTowerPairGap);
        coords[group[2]] = new Vector2(-StompTowerX, StompTowerPairGap);
        coords[group[1]] = new Vector2(StompTowerX, -StompTowerPairGap);
        coords[group[3]] = new Vector2(StompTowerX, StompTowerPairGap);
    }
}
