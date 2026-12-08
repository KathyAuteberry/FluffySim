using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.FruNative.CrystallizeTime.FruCrystallizeTimeRoutes;
using static AnoMech.Scenarios.FruNative.CrystallizeTime.FruCrystallizeTimeState;

namespace AnoMech.Scenarios.FruNative.CrystallizeTime;

internal enum CrystallizeTimeAssignment { AeroWest, IceWest, Eruption, Ice, Darkness, Water, AeroEast, IceEast }

public class FruCrystallizeTimeAi : IScenarioAi<FruCrystallizeTimeState>
{
    public virtual string Name => "Mana – Nukemaru (7-1 Akh Morn, ST solo)";
    public virtual string Group => "Mana";

    private const float RunSpeed = 6f;
    private const float SpreadClearance = 6f;
    private const float AeroKnockbackEndsAt = 27.45f;
    private const float StopCleansingAt = 41.1f;
    private const float ArrivalMargin = 0.25f;
    private const uint SprintActionId = 3;
    private const float FirstHourglassesExplodeAt = 23f;
    private const float InterceptMargin = 0.4f;
    private const float SprintSeconds = 10f;
    private const float LonelyPuddleInset = 2f;

    protected virtual IReadOnlyList<PartyRole> Priority => ManaPriority;
    protected virtual bool UsesNumberMarkers => true;
    protected virtual Vector3? FixedSpreadSpot(PartyRole role) => ManaSpreadSpot(role);
    protected virtual bool TanksWaitAtTheRecordingArms => true;
    protected virtual bool BotsAreKnockbackImmuneForTheRewind => true;
    protected virtual bool LonelyIceSprintsForTheDragon => true;

    internal static readonly PartyRole[] ManaPriority =
        [PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA,
         PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer];

    private static readonly Vector3[] SpreadCandidates = CreateSpreadCandidates();

    protected FruCrystallizeTimeState state = null!;
    private SimWorld world = null!;
    private readonly Dictionary<PartyRole, CrystallizeTimeAssignment> assignments = new();
    private readonly Dictionary<PartyRole, CrystallizeTimeAssignment> puddleTargets = new();
    private readonly Dictionary<PartyRole, Vector3> spreadSpots = new();
    private readonly HashSet<PartyRole> knockedByAero = [];
    private readonly HashSet<PartyRole> holdingClaw = [];
    private readonly HashSet<PartyRole> holdingFang = [];
    private readonly Dictionary<PartyRole, int> moveOrders = new();
    private readonly Dictionary<PartyRole, ObstacleField> puddleAvoidance = new();
    private readonly Dictionary<(PartyRole Walker, PartyRole Catcher), CircleObstacle> puddleObstacles = new();
    private float elapsed;

    public void Run(FruCrystallizeTimeState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        elapsed = 0f;
        puddleTargets.Clear();
        puddleOrders.Clear();
        puddleAvoidance.Clear();
        puddleObstacles.Clear();
        spreadSpots.Clear();
        knockedByAero.Clear();
        holdingClaw.Clear();
        holdingFang.Clear();
        moveOrders.Clear();
        AssignSidesByPriority();

        ai = new AiManager(world);
        var player = world.Party.PlayerRole;

        world.Events.Add(48.6f, ApplyPartyWingMitigation);
        world.Events.Add(53.3f, HealAndShieldWings);
        world.Events.Add(57.3f, HealAndShieldWings);
        ai.Order(15.5f, 22.7f, () => SetUpForTheFirstHourglasses());
        if (LonelyIceSprintsForTheDragon)
        {
            if (world.Guidance is not null && RoleOf(LonelyIce) == player) ai.UseAction(FirstHourglassesExplodeAt, player, SprintActionId);
            ai.Order(FirstHourglassesExplodeAt, DragonInterceptTime() + InterceptMargin, () => SprintNorthToMeetTheDragon());
        }
        ai.Order(23.3f, 25.9f, () => MoveOnAfterTheFirstHourglasses());
        world.Events.Add(25.9f, RememberWhoAeroKnocksBack);
        ai.Order(26f, 26.75f, () => DodgeTheDarkWaterPuddles());
        ai.Order(26.7f, 28.45f, () => RegroupAfterTheAeroKnockback());
        ai.Order(28.5f, 29.75f, () => MoveOnAfterTheSecondHourglasses());
        if (UsesNumberMarkers)
        {
            world.Events.Add(DebuffsAt, MarkCleanseNumbers);
            world.Events.Add(29.7f, AssignNumberedCleansingRoutes);
        }
        ai.Order(29.8f, 31.5f, () => MoveOnAfterUnholyDarkness());
        ai.Order(31.5f, 33.55f, () => MoveOnAfterTheEarlySoak());
        ai.Order(33.6f, 34.55f, () => MoveOnAfterTheThirdHourglasses());
        ai.Order(34.6f, 36.1f, () => DodgeTheSecondTidalLight());
        ai.Order(36.5f, 38.5f, () => DodgeTheThirdTidalLight());
        ai.Order(38.9f, 40.5f, () => DodgeTheLastTidalLight());
        if (TanksWaitAtTheRecordingArms) ai.Order(40.55f, 42.5f, () => MoveTanksToRecordingArms());
        ai.Order(StopCleansingAt, 42.5f, () => TakeYourRewindSpot());
        world.Events.Add(45.9f, spreadSpots.Clear);
        if (BotsAreKnockbackImmuneForTheRewind)
        {
            world.Events.Add(50.5f, () =>
            {
                foreach (var bot in Bots()) bot.AddStatus(1209, 6f);
            });
            if (world.Guidance is not null) ai.UseAction(50.5f, player, KnockbackImmunity.ActionId);
        }
        if (world.Guidance is not null && player.IsTank()) ai.UseAction(50.5f, player, FortyPercentMitigation);
        ai.Order(61.7f, 68.9f, () => TakeYourAkhMornSpot());
        ai.Order(73f, 79.5f, () => BackToTheMiddle());
    }

    private AiManager ai = null!;

    private void SetUpForTheFirstHourglasses()
        => FollowRoute((state.SlowNorthwest ? PRE_HG_1_NW : PRE_HG_1_NE)
            .Select(kv => LonelyIceSprintsForTheDragon && kv.Key == LonelyIce ? KeyValuePair.Create(kv.Key, LonelyIceWaitingSpot) : kv), arriveBy: 22.7f);

    private CrystallizeTimeAssignment LonelyIce => state.SlowNorthwest ? CrystallizeTimeAssignment.IceEast : CrystallizeTimeAssignment.IceWest;

    private CrystallizeTimeDestination LonelyIceWaitingSpot => JustNorthOfTheWaymark(east: state.SlowNorthwest);

    private float DragonInterceptTime()
    {
        var from = LonelyIceWaitingSpot.Position;
        var t = FirstHourglassesExplodeAt;
        while (t < DragonsReachSouthAt && Planar(from, DragonPosition(LonelyIceSide, t)) > AiManager.SprintSpeed * (t - FirstHourglassesExplodeAt))
            t += 0.05f;
        return t;
    }

    private int LonelyIceSide => state.SlowNorthwest ? 1 : 0;

    private void SprintNorthToMeetTheDragon()
    {
        var role = RoleOf(LonelyIce);
        if (world.Party.Get(role) is not { } bot || !bot.IsAlive() || !bot.HasStatus(StatusId.Wyrmclaw) || !(world.Party.IsBotDriven(bot) || bot is SimPlayer)) return;
        CancelPendingMove(role);
        var meet = DragonPosition(LonelyIceSide, DragonInterceptTime());
        if (bot is ISimPartyMember member) member.UseSprint(SprintSeconds);
        bot.MoveTo(meet, AiManager.SprintSpeed);
    }

    private static uint FortyPercentMitigation(byte job) => TankMitigationPractice.ActionsForJob(job) is [var fortyPercent, ..] ? fortyPercent : 0u;

    private static float Planar(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));

    private void MoveOnAfterTheFirstHourglasses() => FollowRoute(state.SlowNorthwest ? POST_HG_1_NW : POST_HG_1_NE, arriveBy: 25.9f);
    private void DodgeTheDarkWaterPuddles() => FollowRoute(PUDDLE_DODGE);
    private void RegroupAfterTheAeroKnockback() => FollowRoute(state.SlowNorthwest ? POST_KB_NW : POST_KB_NE, arriveBy: 28.2f);
    private void MoveOnAfterTheSecondHourglasses() => FollowRoute(state.SlowNorthwest ? POST_HG_2_NW : POST_HG_2_NE, arriveBy: 28.8f);
    private void MoveOnAfterUnholyDarkness() => FollowRoute(state.East ? POST_UD_E : POST_UD_W, arriveBy: 31.5f);
    private void MoveOnAfterTheEarlySoak() => FollowRoute(state.East ? POST_EARLY_SOAK_E : POST_EARLY_SOAK_W, arriveBy: 32f);
    private void MoveOnAfterTheThirdHourglasses() => FollowRoute(state.East ? POST_HG_3_E : POST_HG_3_W, arriveBy: 34.1f);
    private void DodgeTheSecondTidalLight() => FollowRoute(state.East ? POST_EXA_2_E : POST_EXA_2_W, arriveBy: 36.1f);

    private void DodgeTheThirdTidalLight() => FollowRoute(state.Corner switch
    {
        CrystallizeCorner.NW => POST_EXA_3_NW,
        CrystallizeCorner.NE => POST_EXA_3_NE,
        CrystallizeCorner.SE => POST_EXA_3_SE,
        _ => POST_EXA_3_SW,
    }, arriveBy: 38.1f);

    private void DodgeTheLastTidalLight() => FollowRoute(state.Corner switch
    {
        CrystallizeCorner.NW => POST_EXA_4_NW,
        CrystallizeCorner.NE => POST_EXA_4_NE,
        CrystallizeCorner.SE => POST_EXA_4_SE,
        _ => POST_EXA_4_SW,
    }, arriveBy: 40.5f);

    private void TakeYourRewindSpot() => MoveEveryBot(RewindSpot, arriveBy: 42.5f);
    private void TakeYourAkhMornSpot() => MoveEveryBot(AkhMornSpot, arriveBy: 68.9f);
    private void BackToTheMiddle() => MoveEveryBot(_ => Vector3.Zero, arriveBy: 79.5f);

    public void Tick(FruCrystallizeTimeState stateParam, SimWorld worldParam, float delta)
    {
        elapsed += delta;
        foreach (var bot in Movers())
        {
            var role = ((ISimPartyMember)bot).Role;
            ReactToClawCaught(bot, role);
            ReactToFangCleansed(bot, role);
        }
        RefreshPuddleAvoidance();
        ChasePuddles();
        if (elapsed is >= 45.9f and < 48.3f)
        {
            if (FixedSpreadSpot(PartyRole.MainTank) is not null) ai.Guide("SpreadForSpiritTaker", 48.3f, () => MoveEveryBot(role => FixedSpreadSpot(role)!.Value, arriveBy: 48.3f));
            else SpreadAwayFromPlayersForSpiritTaker();
        }
    }

    private void AssignSidesByPriority()
    {
        assignments.Clear();
        foreach (var role in Enum.GetValues<PartyRole>())
            assignments[role] = state.Debuff(role) switch
            {
                CrystallizeDebuff.RedAero => IsWestOfPair(role) ? CrystallizeTimeAssignment.AeroWest : CrystallizeTimeAssignment.AeroEast,
                CrystallizeDebuff.RedIce => IsWestOfPair(role) ? CrystallizeTimeAssignment.IceWest : CrystallizeTimeAssignment.IceEast,
                CrystallizeDebuff.BlueEruption => CrystallizeTimeAssignment.Eruption,
                CrystallizeDebuff.BlueIce => CrystallizeTimeAssignment.Ice,
                CrystallizeDebuff.BlueDarkness => CrystallizeTimeAssignment.Darkness,
                _ => CrystallizeTimeAssignment.Water,
            };
    }

    private void AssignNumberedCleansingRoutes()
    {
        foreach (var (role, number) in state.CleanseNumbers)
            assignments[role] = number switch
            {
                1 => CrystallizeTimeAssignment.Darkness,
                2 => CrystallizeTimeAssignment.Water,
                3 => CrystallizeTimeAssignment.Ice,
                _ => CrystallizeTimeAssignment.Eruption,
            };
    }

    private void MarkCleanseNumbers()
    {
        foreach (var (role, number) in state.CleanseNumbers)
            if (world.Party.Get(role) is { } member && member.IsAlive())
                world.SoftMarkers.Set((Sign)(number - 1), member);
    }

    private void ApplyPartyWingMitigation()
    {
        foreach (var (role, status, duration) in new (PartyRole, ushort, float)[]
        {
            (PartyRole.RegenHealer, 3985, 20f),
            (PartyRole.ShieldHealer, 2711, 20f),
            (PartyRole.PhysRangedDps, 1934, 15f),
        })
        {
            if (world.Party.Get(role) is not { } caster || !caster.IsAlive()) continue;
            var applied = status == 1934 ? (JobId)(caster.Proxy?.ClassJob ?? 0) switch { JobId.Machinist => (ushort)1951, JobId.Dancer => (ushort)1826, _ => status } : status;
            foreach (var member in world.Party.ActiveMembers())
                if (Vector3.Distance(caster.Position, member.Position) <= 30f + member.HitboxRadius)
                    member.AddStatus(applied, duration);
        }
        foreach (var role in new[] { PartyRole.MainTank, PartyRole.OffTank })
        {
            if (world.Party.Get(role) is not { } tank || !tank.IsAlive()) continue;
            ushort status = (JobId)(tank.Proxy?.ClassJob ?? 0) switch { JobId.Paladin => 1362, JobId.DarkKnight => 1894, JobId.Gunbreaker => 1839, _ => 1457 };
            foreach (var member in world.Party.ActiveMembers())
                if (Vector3.Distance(tank.Position, member.Position) <= 30f + member.HitboxRadius)
                    member.AddStatus(status, status is 1362 or 1457 ? 30f : 15f);
        }
    }

    private void HealAndShieldWings()
    {
        foreach (var member in world.Party.ActiveMembers())
        {
            if (!member.IsAlive()) continue;
            if (world.Party.ActiveMembers().Any(h => h is ISimPartyMember { Role: PartyRole.RegenHealer or PartyRole.ShieldHealer }
                && h.IsAlive() && Vector3.Distance(h.Position, member.Position) <= 30f + member.HitboxRadius))
                member.RestoreHealth();
            if (world.Party.Get(PartyRole.ShieldHealer) is { } healer && healer.IsAlive()
                && Vector3.Distance(healer.Position, member.Position) <= 30f + member.HitboxRadius)
            {
                member.RemoveStatus(297);
                member.AddStatus(297, 4f);
            }
        }
    }

    private bool IsWestOfPair(PartyRole role) => Priority.First(r => state.Debuff(r) == state.Debuff(role)) == role;

    private PartyRole RoleOf(CrystallizeTimeAssignment assignment) => assignments.First(a => a.Value == assignment).Key;

    private IEnumerable<SimCharacter> Bots() => world.Party.ActiveMembers().Where(world.Party.IsBotDriven).ToList();

    private IEnumerable<SimCharacter> Movers() => world.Party.ActiveMembers().Where(m => world.Party.IsBotDriven(m) || m is SimPlayer).ToList();

    private readonly Dictionary<PartyRole, GuidedOrder?> puddleOrders = new();

    private void FollowRoute(IEnumerable<KeyValuePair<CrystallizeTimeAssignment, CrystallizeTimeDestination>> route, float? arriveBy = null)
    {
        foreach (var (assignment, destination) in route)
        {
            var role = RoleOf(assignment);
            puddleTargets.Remove(role);
            if (world.Party.Get(role) is not { } bot || !bot.IsAlive() || !(world.Party.IsBotDriven(bot) || bot is SimPlayer)) continue;
            if (destination.Puddle is { } source)
            {
                CancelPendingMove(role);
                puddleTargets[role] = source;
                puddleOrders.Remove(role);
            }
            else
            {
                var leaveNoSoonerThan = knockedByAero.Contains(role) ? AeroKnockbackEndsAt : 0f;
                MoveLeavingAsLateAsPossible(bot, role, destination.Position, arriveBy, leaveNoSoonerThan);
            }
        }
    }

    private void MoveTanksToRecordingArms()
    {
        foreach (var bot in Movers())
        {
            var role = ((ISimPartyMember)bot).Role;
            if (!role.IsTank()) continue;
            puddleTargets.Remove(role);
            CancelPendingMove(role);
            bot.MoveTo(RewindSpot(role), RunSpeed);
        }
    }

    private void MoveEveryBot(Func<PartyRole, Vector3> spot, float arriveBy)
    {
        puddleTargets.Clear();
        foreach (var bot in Movers())
        {
            var role = ((ISimPartyMember)bot).Role;
            MoveLeavingAsLateAsPossible(bot, role, spot(role), arriveBy);
        }
    }

    private void MoveLeavingAsLateAsPossible(SimCharacter bot, PartyRole role, Vector3 destination, float? arriveBy, float leaveNoSoonerThan = 0f)
    {
        var walk = Vector2.Distance(new Vector2(bot.Position.X, bot.Position.Z), new Vector2(destination.X, destination.Z)) / RunSpeed;
        var margin = elapsed >= StopCleansingAt && world.BotDifficulty == BotDifficulty.Easy ? 0.75f : ArrivalMargin;
        var leaveAt = MathF.Max(leaveNoSoonerThan, arriveBy is { } deadline ? deadline - margin - walk : 0f);
        var order = CancelPendingMove(role);
        var arrival = MathF.Max(leaveAt, elapsed) + walk + ArrivalMargin;
        var guided = ai.CurrentOrder is { Deadline: { } due } current && arrival > due ? current with { Deadline = arrival } : ai.CurrentOrder;
        ai.Under(guided, () =>
        {
            if (leaveAt <= elapsed)
            {
                bot.MoveTo(destination, RunSpeed);
                return;
            }
            ai.Announce(bot, destination);
            ai.Later(leaveAt - elapsed, () =>
            {
                if (moveOrders[role] == order && bot.IsAlive()) bot.MoveTo(destination, RunSpeed);
            });
        });
    }

    private void MoveNow(SimCharacter bot, PartyRole role, Vector3 destination)
    {
        CancelPendingMove(role);
        bot.MoveTo(destination, RunSpeed);
    }

    private static float TravelTime(SimCharacter bot, Vector3 to)
        => Vector2.Distance(new Vector2(bot.Position.X, bot.Position.Z), new Vector2(to.X, to.Z)) / RunSpeed + 1f;

    private int CancelPendingMove(PartyRole role) => moveOrders[role] = moveOrders.GetValueOrDefault(role) + 1;

    private void RememberWhoAeroKnocksBack()
    {
        var aeros = state.Holders(CrystallizeDebuff.RedAero).Select(world.Party.Get).OfType<SimCharacter>().ToList();
        foreach (var member in world.Party.ActiveMembers())
            if (member is ISimPartyMember slot && aeros.Any(a => a != member && Vector3.Distance(a.Position, member.Position) <= 15f))
                knockedByAero.Add(slot.Role);
    }

    private void ReactToClawCaught(SimCharacter bot, PartyRole role)
    {
        var holds = bot.HasStatus(StatusId.Wyrmclaw);
        if (holds) { holdingClaw.Add(role); return; }
        if (!holdingClaw.Remove(role)) return;
        if (LonelyIceSprintsForTheDragon && assignments[role] == LonelyIce && elapsed < AeroKnockbackEndsAt)
        {
            var clear = PUDDLE_DODGE[LonelyIce].Position;
            ai.Guide("StepOutOfTheDragonsPath", elapsed + TravelTime(bot, clear), () => MoveNow(bot, role, clear));
            return;
        }
        if (state.Debuff(role) != CrystallizeDebuff.RedAero) return;
        var escape = (state.East ? POST_EARLY_SOAK_E : POST_EARLY_SOAK_W)[assignments[role]].Position;
        ai.Guide("EscapeAfterTheClaw", elapsed + TravelTime(bot, escape), () => MoveNow(bot, role, escape));
    }

    private void ReactToFangCleansed(SimCharacter bot, PartyRole role)
    {
        var holds = bot.HasStatus(StatusId.Wyrmfang);
        if (holds) { holdingFang.Add(role); return; }
        if (!holdingFang.Remove(role) || elapsed >= StopCleansingAt) return;
        var cleansedInTheLonelyPuddle = puddleTargets.TryGetValue(role, out var source) && LonelyIceSprintsForTheDragon && source == LonelyIce;
        puddleTargets.Remove(role);
        if (AfterCleanse.TryGetValue(assignments[role], out var next))
            ai.Guide("MoveOnAfterCleansing", elapsed + TravelTime(bot, next.Position), () => MoveNow(bot, role, next.Position));
        else if (cleansedInTheLonelyPuddle)
        {
            var waymark = PRE_HG_1_NW[LonelyIce].Position;
            ai.Guide("WaitAtTheWaymark", elapsed + TravelTime(bot, waymark), () => MoveNow(bot, role, waymark));
        }
    }

    private IReadOnlyDictionary<CrystallizeTimeAssignment, CrystallizeTimeDestination> AfterCleanse => state.Corner switch
    {
        CrystallizeCorner.NW => POST_SOAK_TARGET_NW,
        CrystallizeCorner.NE => POST_SOAK_TARGET_NE,
        CrystallizeCorner.SE => POST_SOAK_TARGET_SE,
        _ => POST_SOAK_TARGET_SW,
    };

    private void RefreshPuddleAvoidance()
    {
        foreach (var bot in Bots())
        {
            var role = ((ISimPartyMember)bot).Role;
            if (state.DragonPuddles.Count == 0)
            {
                bot.SetMovementObstacles(null);
                continue;
            }
            if (!puddleAvoidance.TryGetValue(role, out var field))
                puddleAvoidance[role] = field = new ObstacleField();
            field.Clear();
            foreach (var obstacle in world.Obstacles.All) field.Add(obstacle);
            foreach (var (catcher, position) in state.DragonPuddles)
            {
                if (catcher == role) continue;
                if (bot.HasStatus(StatusId.Wyrmfang) && puddleTargets.TryGetValue(role, out var target) && RoleOf(target) == catcher) continue;
                var key = (role, catcher);
                if (!puddleObstacles.TryGetValue(key, out var obstacle))
                    puddleObstacles[key] = obstacle = new CircleObstacle(new Vector2(position.X, position.Z), 1.6f);
                (obstacle.Center, obstacle.Radius) = PuddleObstacle(catcher, new Vector2(position.X, position.Z));
                field.Add(obstacle);
            }
            bot.SetMovementObstacles(field);
        }
    }

    private (Vector2 Center, float Radius) PuddleObstacle(PartyRole catcher, Vector2 puddle)
    {
        if (!LonelyIceSprintsForTheDragon || assignments[catcher] != LonelyIce || puddle.Length() < 1f) return (puddle, 1.6f);
        return (puddle - Vector2.Normalize(puddle) * LonelyPuddleInset, 1.6f + LonelyPuddleInset);
    }

    private void ChasePuddles()
    {
        foreach (var (role, source) in puddleTargets)
            if (world.Party.Get(role) is { } bot && bot.IsAlive()
                && state.DragonPuddles.TryGetValue(RoleOf(source), out var puddle))
                if (bot.MoveDestination is not { } destination || Vector3.DistanceSquared(destination, puddle) > .001f)
                {
                    if (!puddleOrders.TryGetValue(role, out var order))
                        puddleOrders[role] = order = new GuidedOrder("StepInTheDragonPuddle", elapsed + TravelTime(bot, puddle));
                    ai.Under(order, () => bot.MoveTo(puddle, RunSpeed));
                }
    }

    protected static bool InGroupOne(PartyRole role)
        => role is PartyRole.MainTank or PartyRole.RegenHealer or PartyRole.MeleeDpsA or PartyRole.PhysRangedDps;

    protected virtual Vector3 RewindSpot(PartyRole role) => ManaRewindSpot(role, state.East, state.North);

    protected virtual Vector3 AkhMornSpot(PartyRole role)
        => role == PartyRole.OffTank ? new Vector3(9.3f, 0, 0) : Vector3.Zero;

    internal static Vector3 ManaRewindSpot(PartyRole role, bool east, bool north)
    {
        var relativeNorth = north ? -1f : 1f;
        if (role.IsTank())
            return new Vector3((role == PartyRole.MainTank ? -12f : 12f) * (north ? 1f : -1f), 0, 14.5f * relativeNorth);
        var rank = (int)role - 2;
        var offset = (rank - 2.5f) * 0.12f;
        return new Vector3(offset * (east ? 1f : -1f), 0, (1.5f - offset) * relativeNorth);
    }

    private Vector3 ManaSpreadSpot(PartyRole role)
    {
        var spot = role switch
        {
            PartyRole.MainTank => new Vector3(-13, 0, -13),
            PartyRole.OffTank => new Vector3(13, 0, -13),
            PartyRole.RegenHealer => new Vector3(-10, 0, 0),
            PartyRole.ShieldHealer => new Vector3(10, 0, 0),
            PartyRole.MeleeDpsA => new Vector3(-9, 0, 9),
            PartyRole.MeleeDpsB => new Vector3(9, 0, 9),
            PartyRole.PhysRangedDps => new Vector3(-9, 0, -7),
            _ => new Vector3(9, 0, -7),
        };
        return state.North ? spot : -spot;
    }

    private static Vector3[] CreateSpreadCandidates()
    {
        var spots = new List<Vector3>();
        for (var x = -18; x <= 18; x += 6)
            for (var z = -18; z <= 18; z += 6)
            {
                var spot = new Vector3(x, 0, z);
                if (spot.Length() <= 18.5f && Vector3.Distance(spot, FragmentPosition) >= SpreadClearance) spots.Add(spot);
            }
        return spots.ToArray();
    }

    private void SpreadAwayFromPlayersForSpiritTaker()
    {
        var players = world.Party.ActiveMembers().Where(member => !world.Party.IsBotDriven(member)).ToArray();
        foreach (var bot in Bots().OrderBy(b => ((ISimPartyMember)b).Role))
        {
            var role = ((ISimPartyMember)bot).Role;
            bool Clear(Vector3 spot) =>
                players.All(player => Vector3.Distance(spot, player.Position) >= SpreadClearance)
                && spreadSpots.All(s => s.Key == role || Vector3.Distance(spot, s.Value) >= SpreadClearance);
            if (spreadSpots.TryGetValue(role, out var current) && Clear(current)) continue;
            var spot = SpreadCandidates.Where(Clear).OrderBy(c => Vector3.DistanceSquared(bot.Position, c)).Cast<Vector3?>().FirstOrDefault();
            if (spot is not { } chosen) continue;
            spreadSpots[role] = chosen;
            bot.MoveTo(chosen, RunSpeed);
        }
    }
}
