using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;

namespace AnoMech.Scenarios.FruNative.Apocalypse;

public class ApocalypseManaAssignments
{
    protected readonly FruApocalypseState state;
    private readonly bool[] swapped;
    private static readonly int[] Priority = [4, 5, 0, 1, 6, 2, 7, 3];
    public ApocalypseManaAssignments(FruApocalypseState state) { this.state = state; swapped = FruApocalypseState.Swappers(state.Water); }
    public bool Swapped(PartyRole role) => swapped[(int)role];
    public int Group(PartyRole role) => ((int)role < 4 ? 0 : 1) ^ (swapped[(int)role] ? 1 : 0);
    public int Position(PartyRole role) => Array.IndexOf(Priority.Where(i => Group((PartyRole)i) == Group(role)).ToArray(), (int)role);
    private float Reference => (state.Axis < 2 ? state.Axis : state.Axis + 4) * MathF.PI / 4;
    protected float ManaSafe => Reference - (state.Clockwise ? 1 : -1) * MathF.PI / 4;
    protected virtual float Safe => ManaSafe;
    protected virtual float HomeRotation => 0f;
    public Vector3 Spread(PartyRole role)
    {
        var slot = Position(role); var half = Group(role) * MathF.PI;
        var angle = Safe + half;
        if (slot < 2) angle += (state.Clockwise ? slot == 0 ? 0 : -1 : slot == 0 ? 1 : 0) * MathF.PI / 4;
        else angle += (slot == 2 ? 1 : -1) * MathF.Atan2(8, 44);
        return FruApocalypseState.Direction(angle) * (slot < 2 ? 9.8f : 18.95f);
    }
    public Vector3 Box(PartyRole role, bool initial = false)
    {
        var group = initial ? (int)role < 4 ? 0 : 1 : Group(role);
        var slot = initial ? (int)role % 4 : Position(role);
        Vector3[] positions = [new(-.22f, 0, -7.34f), new(-5.04f, 0, -5.34f), new(-2.29f, 0, -12.42f), new(-7.17f, 0, -10.40f)];
        return Planar.Rotate(positions[slot], HomeRotation) * (group == 0 ? 1 : -1);
    }
    private const float SpiritTakerSpread = 1.2f;
    public Vector3 SpiritTakerSpot(PartyRole role) => Vector3.Lerp(FirstStack(role), Box(role), SpiritTakerSpread);
    public Vector3 FirstStack(PartyRole role) => Planar.Rotate(new Vector3(-3.5f, 0, -8), HomeRotation) * (Group(role) == 0 ? 1 : -1);
    public Vector3 Corridor(PartyRole role) => FruApocalypseState.Direction(Safe + Group(role) * MathF.PI) * (Position(role) < 2 ? 4.2f : 14f);
    private const float SecondStackRadius = 4.3f;
    public Vector3 SecondStack(PartyRole role) => FruApocalypseState.Direction(Safe + Group(role) * MathF.PI) * SecondStackRadius;
    public Vector3 BaitSideOfTheStack() => BaitDirection * SecondStackRadius;
    public Vector3 DanceBait() => BaitDirection * 18f;
    private Vector3 BaitDirection => FruApocalypseState.Direction(Safe + (state.Clockwise ? -1 : 1) * MathF.PI / 4 + Group(state.BaitTank) * MathF.PI);
    public Vector3 BehindBoss(PartyRole role, Vector3 boss, float distance)
    {
        var axis = MathF.Atan2(boss.X, -boss.Z);
        return boss - FruApocalypseState.Direction(axis + (Group(role) == 0 ? MathF.PI / 6 : -MathF.PI / 6)) * distance;
    }
}

public class FruApocalypseAi : IScenarioAi<FruApocalypseState>, ILearnTexts
{
    public virtual string Name => "Mana – Permaswap (coloured Apocalypse)";
    public virtual string Group => "JP";
    public string WaymarkPreset => Group == "JP" ? "Mana" : Group;
    protected virtual ApocalypseManaAssignments Assignments(FruApocalypseState state) => new(state);

    private FruApocalypseState state = null!;
    private ApocalypseManaAssignments assignments = null!;
    private SimWorld world = null!;

    public void Run(FruApocalypseState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        assignments = Assignments(state);
        var ai = new AiManager(world);
        ai.Order(.5f, 12f, () => StandInYourStartingBox());
        ai.Order(14f, 19f, () => SwapIntoYourWaterGroupBox());
        ai.Order(19.6f, 22.8f, () => StackForTheFirstWater());
        ai.Order(22.96f, 24.9f, () => BackToYourBoxForSpiritTaker());
        ai.Order(26f, 31f, () => SpreadInTheSafeLane());
        ai.Order(36.12f, 41.8f, () => ThroughTheBurntCorridorToTheSecondWaterStack());
        world.Events.Add(37f, () => ai.Under(SecondStackOrder, () => Move(assignments.SecondStack, reaction: BotReaction.None)));
        ai.Order(38.7f, 41.8f, () => BaitTankTurnsToTheBaitSideInsideTheStack());
        ai.Preview(38.7f, state.BaitTank, BaitOrder, assignments.DanceBait);
        world.Events.Add(39f, () => BaitTankSprintsAheadInTheStack());
        if (world.Guidance is not null && world.Party.PlayerRole == state.BaitTank)
            ai.UseAction(40.86f, state.BaitTank, JobActions.Sprint, warning: 3.86f, label: "SprintForTheBait");
        ai.Order(39.1f, 44f, () => RemindTheBaiterToInvuln());
        ai.Order(41.87f, 44f, () => TankBaitsDarkestDance());
        world.Events.Add(43.7f, () => BaitTankGoesInvulnerable());
        ai.Preview(44.15f, state.BaitTank, TuckOrder, () => TuckSpot(state.BaitTank));
        ai.Order(44.65f, 46.8f, () => TuckBehindTheBossForTheKnockback());
        world.Events.Add(45.2f, () => ai.Under(TuckOrder, () => BaitTankTucksInOnceTheBossHasLanded()));
        ai.Order(47.7f, 50.8f, () => SpreadBehindTheBossForTheThirdWater());
    }

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["StandInYourStartingBox"] = "Stand in your starting light party box ({where})",
        ["SwapIntoYourWaterGroupBox"] = "Swap if your water matches your partner's, then take your group's box ({where})",
        ["StackForTheFirstWater"] = "Stack with your group for the first Water ({where})",
        ["BackToYourBoxForSpiritTaker"] = "Spread back into your box for Spirit Taker ({where})",
        ["SpreadInTheSafeLane"] = "Spread on the lane the lights leave safe ({where})",
        ["ThroughTheBurntCorridorToTheSecondWaterStack"] = "Cut through the lane the first lights burnt, then stack with your group for the second Water ({where})",
        ["SprintForTheBait"] = "Press Sprint now, in the stack: you bait the jump next",
        ["BaitTankTurnsToTheBaitSideInsideTheStack"] = "Turn towards your bait side, but stay inside the Water stack ({where})",
        ["RemindTheBaiterToInvuln"] = "Invuln the jump: use {action}",
        ["TankBaitsDarkestDance"] = "Go straight out alone now and invuln: you bait the jump ({where})",
        ["TuckBehindTheBossForTheKnockback"] = "Tuck in behind the boss, on your group's side ({where})",
        ["SpreadBehindTheBossForTheThirdWater"] = "Ride the knockback, then stack with your group for the third Water ({where})",
    };

    public float ReachFor(string label) => label switch
    {
        "StackForTheFirstWater" or "SpreadBehindTheBossForTheThirdWater" => 1.5f,
        "TuckBehindTheBossForTheKnockback" => 1f,
        "BackToYourBoxForSpiritTaker" => 0.6f,
        "SpreadInTheSafeLane" or "ThroughTheBurntCorridorToTheSecondWaterStack"
            or "BaitTankTurnsToTheBaitSideInsideTheStack" => 0.5f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    private void Move(Func<PartyRole, Vector3> position, float? deadline = null, BotReaction? reaction = null, float speed = 6f)
    {
        foreach (var role in FruApocalypseState.Roles) world.BotMovement.Move(world.Party.Get(role), position(role), deadline, speed, reaction: reaction ?? BotReaction.Read);
    }

    private void StandInYourStartingBox() => Move(r => assignments.Box(r, true), 12f);
    private void SwapIntoYourWaterGroupBox() => Move(r => assignments.Box(r), 19f);
    private void StackForTheFirstWater() => Move(assignments.FirstStack);
    private void BackToYourBoxForSpiritTaker() => Move(assignments.SpiritTakerSpot, 24.8f, BotReaction.Prepared);
    private void SpreadInTheSafeLane() => Move(assignments.Spread, 30.1f);
    private static readonly GuidedOrder SecondStackOrder = new("ThroughTheBurntCorridorToTheSecondWaterStack", 41.8f);
    private void ThroughTheBurntCorridorToTheSecondWaterStack() => Move(assignments.Corridor, reaction: BotReaction.Quick, speed: AiManager.SprintSpeed);

    private static readonly GuidedOrder BaitOrder = new(nameof(TankBaitsDarkestDance), 44f);

    private void BaitTankSprintsAheadInTheStack()
    {
        var member = world.Party.Get(state.BaitTank)!;
        if (world.Party.IsBotDriven(member)) ((ISimPartyMember)member).UseSprint(10);
    }

    private void BaitTankTurnsToTheBaitSideInsideTheStack() =>
        world.BotMovement.Move(world.Party.Get(state.BaitTank), assignments.BaitSideOfTheStack(), speed: 6f, reaction: BotReaction.None);

    private void TankBaitsDarkestDance()
    {
        var member = world.Party.Get(state.BaitTank)!;
        world.BotMovement.Move(member, assignments.DanceBait(), speed: 7.8f, reaction: BotReaction.None);
    }

    private void RemindTheBaiterToInvuln() => BotActions.ExpectInvulnerability(world, state.BaitTank);

    private void BaitTankGoesInvulnerable()
    {
        var member = world.Party.Get(state.BaitTank)!;
        if (!world.Party.IsBotDriven(member)) return;
        var job = member.Proxy?.ClassJob;
        var (action, status) = job switch { 19 => (30u, (ushort)82), 21 => (43u, (ushort)409), 32 => (3638u, (ushort)810), _ => (16152u, (ushort)1836) };
        if (member is SimPartyNpc npc) npc.PlayAction(action);
        member.AddStatus(status, 10);
    }

    private Vector3 Boss => ((FruApocalypseScenario)Plugin.Game.ActiveScenario!).BossPosition;
    private static readonly GuidedOrder TuckOrder = new("TuckBehindTheBossForTheKnockback", 46.8f);

    private void TuckBehindTheBossForTheKnockback()
    {
        foreach (var role in FruApocalypseState.Roles)
            if (role != state.BaitTank) Tuck(role, 6f);
    }

    private void BaitTankTucksInOnceTheBossHasLanded() => Tuck(state.BaitTank, 7.8f);

    private Vector3 TuckSpot(PartyRole role) => assignments.BehindBoss(role, Boss, 4.65f);

    private void Tuck(PartyRole role, float speed) =>
        world.BotMovement.Move(world.Party.Get(role), TuckSpot(role), 46.8f, speed, reaction: BotReaction.Tight);

    private void SpreadBehindTheBossForTheThirdWater() => Move(r => assignments.BehindBoss(r, Boss, 10.6f), reaction: BotReaction.Tight);
}
