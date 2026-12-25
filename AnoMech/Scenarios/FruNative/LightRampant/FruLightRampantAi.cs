using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.FruNative.LightRampant;

public class FruLightRampantAi : IScenarioAi<FruLightRampantState>
{
    public virtual string Name => "Mana – 4:4 (east adjust)";
    public virtual string Group => "Mana";
    public static IReadOnlyList<PartyRole> Lineup { get; } =
        [RegenHealer, ShieldHealer, MainTank, OffTank, CasterDps, PhysRangedDps, MeleeDpsB, MeleeDpsA];
    protected virtual IReadOnlyList<PartyRole> Ring => Lineup;
    private FruLightRampantState state = null!;
    private SimWorld world = null!;
    private readonly Dictionary<PartyRole, int> towerFor = [];
    private PartyRole northPuddle;
    private PartyRole southPuddle;
    private const float WalkSpeed = 6f;
    private const float SprintSpeed = 7.8f;
    private const float StackArrival = 24.5f;
    private const float StepClearOfNextPuddle = .5f;

    public void Run(FruLightRampantState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        towerFor.Clear();
        world.Events.Add(0f, Preposition);
        world.Events.Add(9.1f, AssignTowersAndPuddles);
        world.Events.Add(15.91f, () => MovePuddles(1));
        world.Events.Add(17.47f, () => MovePuddles(2));
        world.Events.Add(19.03f, () => MovePuddles(3));
        world.Events.Add(19.35f, LeaveTowersForStacks);
        world.Events.Add(20.59f, () => MovePuddles(4));
        world.Events.Add(22.15f, () =>
        {
            Move(northPuddle, NorthPuddleExit, SprintSpeed);
            Move(southPuddle, -NorthPuddleExit, SprintSpeed);
        });
        world.Events.Add(23.05f, MovePuddleCamps);
        world.Events.Add(27.40f, MoveSecondOrbCamps);
        world.Events.Add(30.45f, MoveCentralTower);
        world.Events.Add(33f, MoveNonSoakersToClocks);
        world.Events.Add(34.00f, MoveBanish);
        world.Events.Add(37.30f, MoveClocks);
    }

    public static Vector3 ClockPosition(PartyRole role) => role switch
    {
        MainTank => new(0f, 0f, -8f), OffTank => new(0f, 0f, 8f),
        RegenHealer => new(-8f, 0f, 0f), ShieldHealer => new(8f, 0f, 0f),
        MeleeDpsA => new(-5.657f, 0f, 5.657f), MeleeDpsB => new(5.657f, 0f, 5.657f),
        PhysRangedDps => new(-5.657f, 0f, -5.657f), CasterDps => new(5.657f, 0f, -5.657f),
        _ => throw new ArgumentOutOfRangeException(nameof(role)),
    };

    public static Vector3 PairPosition(PartyRole role) => ClockPosition(role switch
    {
        MainTank => PhysRangedDps, OffTank => MeleeDpsB,
        RegenHealer => MeleeDpsA, ShieldHealer => CasterDps, _ => role,
    });

    public static IReadOnlyDictionary<PartyRole, int> TowerAssignments(IEnumerable<PartyRole> puddleTargets) =>
        Lineup.Where(r => !puddleTargets.Contains(r)).Select((r, i) => (r, i)).ToDictionary(x => x.r, x => x.i);

    private void Preposition()
    {
        Vector3[] positions =
        [
            new(-8f, 0f, -3f), new(-3f, 0f, -8f), new(3f, 0f, -8f), new(8f, 0f, -3f),
            new(8f, 0f, 3f), new(3f, 0f, 8f), new(-3f, 0f, 8f), new(-8f, 0f, 3f),
        ];
        for (var i = 0; i < 8; i++) Move(Ring[i], positions[i], arriveBy: 8f);
    }

    private void AssignTowersAndPuddles()
    {
        foreach (var (role, tower) in AssignTowers(state.PuddleTargets))
        {
            towerFor[role] = tower;
            MoveAfter(Reaction(role, easy: (1f, 2f)), role, FruLightRampantScenario.OuterTowers[tower], arriveBy: 14.6f);
        }
        (northPuddle, southPuddle) = PuddleSides(state.PuddleTargets);
        foreach (var role in state.PuddleTargets) (world.Party.Get(role) as ISimPartyMember)?.UseSprint(14f);
        MoveAfter(Reaction(northPuddle, easy: (1f, 2f)), northPuddle, NorthPuddleDrop(0), SprintSpeed, arriveBy: 14.6f);
        MoveAfter(Reaction(southPuddle, easy: (1f, 2f)), southPuddle, -NorthPuddleDrop(0), SprintSpeed, arriveBy: 14.6f);
    }

    protected virtual IReadOnlyDictionary<PartyRole, int> AssignTowers(IReadOnlyList<PartyRole> puddleTargets) => TowerAssignments(puddleTargets);

    protected virtual (PartyRole North, PartyRole South) PuddleSides(IReadOnlyList<PartyRole> puddleTargets)
    {
        PartyRole northPuddle, southPuddle;
        var north = puddleTargets.Where(r => !r.IsDps()).ToArray();
        var south = puddleTargets.Where(r => r.IsDps()).ToArray();
        if (north.Length == 1) { northPuddle = south[0]; southPuddle = north[0]; }
        else if (north.Length == 2)
        {
            northPuddle = Lineup.Last(r => north.Contains(r));
            southPuddle = north.Single(r => r != northPuddle);
        }
        else
        {
            southPuddle = Lineup.First(r => south.Contains(r));
            northPuddle = south.Single(r => r != southPuddle);
        }
        return (northPuddle, southPuddle);
    }

    private void MovePuddles(int drop)
    {
        var position = NorthPuddleDrop(drop);
        Move(northPuddle, position, SprintSpeed);
        Move(southPuddle, -position, SprintSpeed);
    }

    protected virtual Vector3 NorthPuddleDrop(int drop)
    {
        float[] angles = [-135f, -135f, -90f, -55f, -23f];
        float[] radii = [4f, 10.5f, 12f, 12f, 10f];
        var angle = angles[drop] * MathF.PI / 180f;
        return new Vector3(MathF.Sin(angle) * radii[drop], 0f, -MathF.Cos(angle) * radii[drop]);
    }

    protected virtual Vector3 NorthPuddleExit => new(0f, 0f, -18f);

    protected Vector3 Camp(bool north, bool first)
    {
        var centerDangerous = north == (state.NorthOrbFirst == first);
        var angle = (centerDangerous ? 40f : 20f) * MathF.PI / 180f;
        var position = new Vector3(MathF.Sin(angle) * 18f, 0f, -MathF.Cos(angle) * 18f);
        return north ? position : -position;
    }

    private void LeaveTowersForStacks()
    {
        foreach (var (role, tower) in towerFor)
        {
            if (world.Party.Get(role) is not { } member) continue;
            var path = RimPathToStack(tower);
            var length = Vector3.Distance(member.Position, path[0]) + path.Zip(path.Skip(1), Vector3.Distance).Sum();
            var available = StackArrival - world.Events.Elapsed;
            var reaction = Reaction(role, easy: (.6f, 1.2f), hard: (1f, 1.7f));
            if (NextPuddleReaches(tower)) reaction = MathF.Min(reaction, StepClearOfNextPuddle);
            var sprints = reaction + length / WalkSpeed > available;
            var speed = sprints ? SprintSpeed : WalkSpeed;
            var leave = Math.Clamp(available - length / speed, 0f, reaction);
            if (sprints) world.Events.Add(leave, () => (member as ISimPartyMember)?.UseSprint(length / SprintSpeed + 1f));
            var from = member.Position;
            foreach (var spot in path)
            {
                MoveAfter(leave, role, spot, speed);
                leave += Vector3.Distance(from, spot) / speed;
                from = spot;
            }
        }
    }

    private bool NextPuddleReaches(int tower)
    {
        var spot = FruLightRampantScenario.OuterTowers[tower];
        return MathF.Min(Vector3.Distance(spot, NorthPuddleDrop(3)), Vector3.Distance(spot, -NorthPuddleDrop(3))) <= FruLightRampantRules.PuddleRadius;
    }

    private static Vector3 RimSpot(float angle, float radius) => new(MathF.Sin(angle) * radius, 0f, -MathF.Cos(angle) * radius);

    private Vector3[] RimPathToStack(int tower)
    {
        var start = FruLightRampantScenario.OuterTowers[tower];
        var end = Camp(tower % 2 == 0, first: true);
        var angle = MathF.Atan2(start.X, -start.Z);
        var turn = MathF.IEEERemainder(MathF.Atan2(end.X, -end.Z) - angle, 2f * MathF.PI);
        return [RimSpot(angle, 19.5f), RimSpot(angle + turn / 3f, 19.5f), RimSpot(angle + turn * 2f / 3f, 19.5f), end];
    }

    private void MovePuddleCamps()
    {
        Move(northPuddle, Camp(true, first: true), SprintSpeed);
        Move(southPuddle, Camp(false, first: true), SprintSpeed);
    }

    private void MoveSecondOrbCamps()
    {
        foreach (var (role, tower) in towerFor) Dodge(role, tower % 2 == 0);
        Dodge(northPuddle, north: true);
        Dodge(southPuddle, north: false);

        void Dodge(PartyRole role, bool north) =>
            MoveAfter(Reaction(role, easy: (.3f, .9f), hard: (.7f, 1.4f)), role, Camp(north, first: false));
    }

    private void MoveCentralTower()
    {
        foreach (var role in Ring.Where(MustSoakCenter)) Move(role, Vector3.Zero);
    }

    private void MoveNonSoakersToClocks()
    {
        foreach (var role in Ring.Where(r => !MustSoakCenter(r))) Move(role, ClockPosition(role), SprintSpeed);
    }

    private bool MustSoakCenter(PartyRole role) =>
        FruLightRampantRules.MustSoakCenter(world.Party.Get(role)?.FindStatus(FruConstants.StatusId.Lightsteeped)?.Stacks ?? 0);

    private void MoveBanish()
    {
        foreach (var role in Ring)
            MoveAfter(Reaction(role, easy: (.3f, .8f), hard: (.6f, 1.1f)), role, state.Spread ? ClockPosition(role) : PairPosition(role), SprintSpeed);
    }

    private void MoveClocks()
    {
        foreach (var role in Ring) MoveAfter(Reaction(role, easy: (.6f, 1.6f)), role, ClockPosition(role), arriveBy: 45.4f);
    }

    private float Reaction(PartyRole role, (float Min, float Max) easy, (float Min, float Max) hard = default)
    {
        var roll = world.Stream("ai-reaction").NextSingle();
        if (world.Party.Get(role) is not { } member || !world.Party.IsBotDriven(member)) return 0f;
        var (min, max) = world.BotDifficulty == BotDifficulty.Hard ? hard : easy;
        return min + (max - min) * roll;
    }

    private void MoveAfter(float delay, PartyRole role, Vector3 position, float speed = WalkSpeed, float? arriveBy = null)
    {
        if (delay <= 0f) Move(role, position, speed, arriveBy);
        else world.Events.Add(delay, () => Move(role, position, speed, arriveBy));
    }

    private void Move(PartyRole role, Vector3 position, float speed = WalkSpeed, float? arriveBy = null) =>
        world.BotMovement.Move(world.Party.Get(role), position, arriveBy, speed);
}
