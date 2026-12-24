using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.FruNative.UltimateRelativity;

public class FruUltimateRelativityAi : IScenarioAi<FruUltimateRelativityState>, ILearnTexts
{
    public virtual string Name => "Mana – 大 (local markers)";
    public virtual string Group => "Mana";
    protected FruUltimateRelativityState state = null!;
    private SimWorld world = null!;
    public void Run(FruUltimateRelativityState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);
        if (MarksThePartyLocally) world.Events.Add(13.83f, MarkEveryAssignment);
        ai.Order(0.2f, 20.6f, () => StandOnYourClock(BotReaction.Read));
        ai.Order(20.7f, 24.6f, () => RunYourFireOut(1));
        ai.Order(20.7f, 24.6f, () => WaitInTheMiddleForFire(1));
        ai.Order(24.99f, 29.7f, () => BaitYourHourglassLaser(1));
        ai.Order(24.99f, 29.7f, () => SaveYourReturnSpot(1));
        ai.Order(30.14f, 32.9f, () => RunYourFireOut(2, intermediate: true));
        ai.Order(30.14f, 32.9f, () => WaitInTheMiddleForFire(2, intermediate: true));
        ai.Order(32.8f, 34.6f, () => RunYourFireOut(2));
        ai.Order(32.8f, 34.6f, () => WaitInTheMiddleForFire(2));
        ai.Order(35.0f, 39.7f, () => BaitYourHourglassLaser(2));
        ai.Order(35.0f, 39.7f, () => SaveYourReturnSpot(2));
        ai.Order(35.0f, 39.7f, () => WaitInTheMiddleForLasers(2));
        ai.Order(40.2f, 44.6f, () => RunYourFireOut(3));
        ai.Order(40.2f, 44.6f, () => WaitInTheMiddleForFire(3));
        ai.Order(45.0f, 50.8f, () => BaitYourHourglassLaser(3));
        ai.Order(45.0f, 50.8f, () => WaitInTheMiddleForLasers(3));
        ai.Order(51.2f, 53.7f, () => StandOnYourClock(BotReaction.Tight));
        world.Events.Add(55.5f, FaceOut);
        ai.Gaze(49f, ShadoweyeAt, ShadoweyeSources, lookAway: true);
        ai.Order(57.95f, 61f, () => GatherForShellCrusher());
    }

    private const float ShadoweyeAt = 56.9f;
    protected virtual bool MarksThePartyLocally => true;

    private void MarkEveryAssignment()
    {
        foreach (var role in state.Roles)
            if (state.Marker(role) is { } marker && world.Party.Get(role) is { } member)
                world.Party.Mark(marker, member);
    }

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["StandOnYourClock"] = "Stand on your clock spot next to the boss ({where})",
        ["RunYourFireOut"] = "Your Fire goes off now: run out ({where})",
        ["WaitInTheMiddleForFire"] = "Others run their Fire out: stay in the middle ({where})",
        ["BaitYourHourglassLaser"] = "Bait your hourglass's laser: stand exactly on the small circle beside it ({where})",
        ["SaveYourReturnSpot"] = "Save your Return spot: stand exactly on the small circle ({where})",
        ["WaitInTheMiddleForLasers"] = "Others bait their lasers: stay in the middle ({where})",
        ["GatherForShellCrusher"] = "Stack in the middle for Shell Crusher ({where})",
    };

    private const float BaitFromHourglass = 2f;
    private const float BaitDegreesFromOutward = 75f;
    internal const float BaitReach = 0.45f;
    internal const float ReturnReach = 0.5f;
    internal const float MiddleReach = 0.8f;

    public float ReachFor(string label) => label switch
    {
        "BaitYourHourglassLaser" => BaitReach,
        "SaveYourReturnSpot" => ReturnReach,
        "WaitInTheMiddleForFire" or "WaitInTheMiddleForLasers" => MiddleReach,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    private IReadOnlyList<Vector3> ShadoweyeSources()
        => [.. state.Roles.Where(r => state.FinalStatus(r) == 2456).Select(r => RecordPosition(state, r, Clock(r)))];
    protected virtual int Clock(PartyRole role) => state.Clock(role);
    public static Vector3 BaitPosition(FruUltimateRelativityState state, PartyRole role) => BaitPosition(state, state.Clock(role));
    private static Vector3 BaitPosition(FruUltimateRelativityState state, int clock)
    {
        var d = state.Direction(clock);
        var heading = MathF.Atan2(d.X, d.Z);
        var turn = BaitDegreesFromOutward * MathF.PI / 180f;
        var offset = heading + (state.Clockwise(clock) ? turn : -turn);
        return state.Hourglass(clock) + new Vector3(MathF.Sin(offset), 0f, MathF.Cos(offset)) * BaitFromHourglass;
    }
    public static Vector3 RecordPosition(FruUltimateRelativityState state, PartyRole role) => RecordPosition(state, role, state.Clock(role));
    private static Vector3 RecordPosition(FruUltimateRelativityState state, PartyRole role, int clock) =>
        state.Direction(clock) * (state.FinalStatus(role) switch { 2460 => state.Assignment(role) == RelativityAssignment.MidSupport ? 8.7f : 9f, 2456 => 2f, _ => 1f });
    private void StandOnYourClock(BotReaction reaction)
    {
        foreach (var role in state.Roles) Move(role, state.Direction(Clock(role)), reaction: reaction);
    }
    private void GatherForShellCrusher() => StandOnYourClock(BotReaction.Read);

    private void RunYourFireOut(int order, bool intermediate = false)
    {
        foreach (var role in state.Roles.Where(r => state.FireOrder(r) == order))
            Move(role, state.Direction(Clock(role)) * (intermediate ? 9f : 14.5f), FireDeadline(order, intermediate), FireReaction(order, intermediate));
    }

    private void WaitInTheMiddleForFire(int order, bool intermediate = false)
    {
        foreach (var role in state.Roles.Where(r => state.FireOrder(r) != order))
            Move(role, state.Direction(Clock(role)), FireDeadline(order, intermediate), FireReaction(order, intermediate));
    }

    private static float? FireDeadline(int order, bool intermediate) => intermediate || order == 3 ? null : order == 1 ? 24.6f : 34.6f;

    private static BotReaction FireReaction(int order, bool intermediate) => intermediate || order == 3 ? BotReaction.Prepared : BotReaction.Read;

    private void BaitYourHourglassLaser(int wave)
    {
        foreach (var role in state.Roles.Where(r => state.LaserOrder(r) == wave))
            Move(role, BaitPosition(state, Clock(role)));
    }

    private void SaveYourReturnSpot(int wave)
    {
        foreach (var role in state.Roles.Where(r => state.ReturnOrder(r) == wave))
            Move(role, RecordPosition(state, role, Clock(role)));
    }

    private void WaitInTheMiddleForLasers(int wave)
    {
        foreach (var role in state.Roles.Where(r => state.LaserOrder(r) != wave && state.ReturnOrder(r) != wave))
            Move(role, state.Direction(Clock(role)));
    }

    private void FaceOut()
    {
        foreach (var role in state.Roles)
        {
            var d = state.Direction(Clock(role));
            var member = world.Party.Get(role);
            if (member is null || !world.Party.IsBotDriven(member)) continue;
            member?.SetRotation(MathF.Atan2(d.X, d.Z));
        }
    }
    private void Move(PartyRole role, Vector3 position, float? deadline = null, BotReaction? reaction = null) => world.BotMovement.Move(world.Party.Get(role), position, deadline, reaction: reaction ?? BotReaction.Read);
}
