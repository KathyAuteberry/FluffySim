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
        ai.Order(0.2f, 20.6f, () => StandOnYourClock());
        ai.Order(20.7f, 24.6f, () => FireRunsOutTheRestStayIn(1));
        ai.Order(24.99f, 29.7f, () => BaitYourLaserOrSaveYourReturn(1));
        ai.Order(30.14f, 32.9f, () => FireRunsOutTheRestStayIn(2, intermediate: true));
        ai.Order(32.8f, 34.6f, () => FireRunsOutTheRestStayIn(2));
        ai.Order(35.0f, 39.7f, () => BaitYourLaserOrSaveYourReturn(2));
        ai.Order(40.2f, 44.6f, () => FireRunsOutTheRestStayIn(3));
        ai.Order(45.0f, 50.8f, () => BaitYourLaserOrSaveYourReturn(3));
        ai.Order(51.2f, 53.7f, () => StandOnYourClock());
        world.Events.Add(53f, FaceOut);
        ai.Gaze(49f, ShadoweyeAt, ShadoweyeSources, lookAway: true);
        ai.Order(57.95f, 61f, () => GatherForShellCrusher());
    }

    private const float ShadoweyeAt = 56.9f;
    protected virtual bool MarksThePartyLocally => true;

    private void MarkEveryAssignment()
    {
        foreach (var role in state.Roles)
            if (state.Marker(role) is { } marker && world.Party.Get(role) is { } member)
                world.SoftMarkers.Set(marker, member);
    }

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["StandOnYourClock"] = "Stand on your clock spot next to the boss ({where})",
        ["FireRunsOutTheRestStayIn"] = "Your Fire goes off now: run out ({where}); otherwise stay in the middle",
        ["BaitYourLaserOrSaveYourReturn"] = "Bait your hourglass's laser, or save your Return spot ({where})",
        ["GatherForShellCrusher"] = "Stack in the middle for Shell Crusher ({where})",
    };

    private IReadOnlyList<Vector3> ShadoweyeSources()
        => [.. state.Roles.Where(r => state.FinalStatus(r) == 2456).Select(r => RecordPosition(state, r, Clock(r)))];
    protected virtual int Clock(PartyRole role) => state.Clock(role);
    public static Vector3 BaitPosition(FruUltimateRelativityState state, PartyRole role) => BaitPosition(state, state.Clock(role));
    private static Vector3 BaitPosition(FruUltimateRelativityState state, int clock)
    {
        var d = state.Direction(clock);
        var heading = MathF.Atan2(d.X, d.Z);
        var spin = state.Clockwise(clock) ? -MathF.PI / 12f : MathF.PI / 12f;
        var offset = heading - 4.5f * spin;
        return state.Hourglass(clock) + new Vector3(MathF.Sin(offset), 0f, MathF.Cos(offset)) * 1.5f;
    }
    public static Vector3 RecordPosition(FruUltimateRelativityState state, PartyRole role) => RecordPosition(state, role, state.Clock(role));
    private static Vector3 RecordPosition(FruUltimateRelativityState state, PartyRole role, int clock) =>
        state.Direction(clock) * (state.FinalStatus(role) switch { 2460 => 9f, 2456 => 2f, _ => 1f });
    private void StandOnYourClock()
    {
        foreach (var role in state.Roles) Move(role, state.Direction(Clock(role)));
    }
    private void GatherForShellCrusher() => StandOnYourClock();

    private void FireRunsOutTheRestStayIn(int order, bool intermediate = false)
    {
        foreach (var role in state.Roles)
            Move(role, state.Direction(Clock(role)) * (state.FireOrder(role) == order ? intermediate ? 9f : 14.5f : 1f), intermediate || order == 3 ? null : order == 1 ? 24.6f : 34.6f);
    }
    private void BaitYourLaserOrSaveYourReturn(int wave)
    {
        foreach (var role in state.Roles)
            Move(role, state.LaserOrder(role) == wave ? BaitPosition(state, Clock(role))
                : state.ReturnOrder(role) == wave ? RecordPosition(state, role, Clock(role)) : state.Direction(Clock(role)));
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
    private void Move(PartyRole role, Vector3 position, float? deadline=null) => world.BotMovement.Move(world.Party.Get(role),position,deadline);
}
