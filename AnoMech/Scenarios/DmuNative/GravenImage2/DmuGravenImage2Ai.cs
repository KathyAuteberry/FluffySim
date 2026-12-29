using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.DmuNative.GravenImage2;

public class DmuGravenImage2Ai : IScenarioAi<DmuGravenImage2State>, ILearnTexts
{
    public virtual string Name => "Mana – Yan Flash";
    public virtual string Group => "Mana";

    private const float StackOffAxis = 0.8f;
    private const float StackDepth = 9.2f;
    private const float PassDistance = 13f;
    private const float PassHolderBehind = 1.5f;
    private static readonly Vector2 TowardNorthPuddles = Vector2.Normalize(new(0.5f, -0.866f));
    private static readonly Vector2 TowardSouthPuddles = -TowardNorthPuddles;

    private DmuGravenImage2State state = null!;
    private SimWorld world = null!;

    public void Run(DmuGravenImage2State stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.2f, StartPositions, deadline: 9.4f);
        ai.Move(9.5f, SouthStack, arrivalTime: 14.0f, deadline: 13.95f);
        ai.Move(14.7f, () => SetSpots(1), arrivalTime: 18.1f, deadline: 18.3f);
        ai.Move(18.8f, BehindKefkaForRevoltingRuin, deadline: 23.2f);
        ai.UseAction(22.67f, MainTank, Enmity.ProvokeActionId, () => state.Objects.Kefka);
        ai.Move(23.3f, () => SafeHalf(state.FirstCleaveEast, tanking: OffTank), arrivalTime: 27.6f, deadline: 28.1f);
        ai.Move(28.5f, NorthStack, arrivalTime: 32.5f, deadline: 32.75f);
        ai.Move(33.1f, () => SetSpots(2), arrivalTime: 36.6f, deadline: 36.8f);
        ai.Move(37.2f, () => SafeHalf(state.SecondCleaveEast, tanking: null), arrivalTime: 41.0f, deadline: 41.2f, previewAt: 36.4f);
        ai.Move(41.5f, TrapPass, arrivalTime: 44.9f, deadline: 45.05f);
        ai.Move(46.7f, IntoPuddles, sprint: true, deadline: 48.4f, previewAt: 45.1f);
    }

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["StartPositions"] = "Start: take your opening spot ({where})",
        ["SouthStack"] = "Stack south: {where}",
        ["SetSpots"] = "Take your spot for this set: {where}",
        ["BehindKefkaForRevoltingRuin"] = "Get behind Kefka for Revolting Ruin: {where}",
        ["SafeHalf"] = "Move to the safe half: {where}",
        ["NorthStack"] = "Stack north: {where}",
        ["TrapPass"] = "Pass Double-trouble Trap: {where}",
        ["IntoPuddles"] = "Step into the puddles for Gravity: {where}",
    };

    public float ReachFor(string label) => label switch
    {
        "TrapPass" => 1.5f,
        "NorthStack" => 1.25f,
        "SetSpots" => 0.6f,
        "SouthStack" => 0.5f,
        "SafeHalf" => 0.4f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    private static IAiMove StartPositions() => AiMove.ByRole(
        (OffTank, new(0f, -7f)), (MainTank, new(-4f, 1f)),
        (RegenHealer, new(-3f, 5f)), (ShieldHealer, new(3f, 5f)),
        (MeleeDpsA, new(-2f, 3f)), (MeleeDpsB, new(2f, 3f)),
        (PhysRangedDps, new(-4f, 6f)), (CasterDps, new(4f, 6f)));

    private Vector2 SouthStackSpot => new(state.Ice.RealSouthwestNortheast ? StackOffAxis : -StackOffAxis, StackDepth);
    private static readonly Vector2 NorthStackSpot = new(0f, -StackDepth);

    private IAiMove SouthStack() => AiMove.ByRole(PerRole.All.Select(role => (role, SouthStackSpot)).ToArray());

    private static IAiMove NorthStack() => AiMove.ByRole(PerRole.All.Select(role => (role, NorthStackSpot)).ToArray());

    private IAiMove SetSpots(int set) => AiMove.ByRole(PerRole.All.Select(role =>
        (role, state.SpreadsInSet(role, set) ? SpreadSlot(role, set) : Vector2.Zero)).ToArray());

    internal static Vector2 SpreadSlot(PartyRole role, int set)
    {
        var mirror = set == 1 ? 1f : -1f;
        return role switch
        {
            MainTank or MeleeDpsA => new(-10f, 3f * mirror),
            OffTank or MeleeDpsB => new(10f, 3f * mirror),
            RegenHealer or PhysRangedDps => new(-10f, 16f * mirror),
            _ => new(10f, 16f * mirror),
        };
    }

    private static IAiMove BehindKefkaForRevoltingRuin() => AiMove.ByRole(PerRole.All.Select(role =>
        (role, role == OffTank ? new Vector2(0f, -7f) : role == MainTank ? new Vector2(-3f, 2.5f) : new Vector2(0f, 3f))).ToArray());

    private static IAiMove SafeHalf(bool cleaveEast, PartyRole? tanking)
    {
        var side = cleaveEast ? -1f : 1f;
        return AiMove.ByRole(PerRole.All.Select(role =>
            (role, role == tanking ? new Vector2(side * 2.5f, -6.5f) : new Vector2(side * 5f, role.IsDps() ? 1.5f : 0f))).ToArray());
    }

    private Vector2 SouthPuddles => CentreOfPuddles(south: true) ?? SouthStackSpot;
    private Vector2 NorthPuddles => CentreOfPuddles(south: false) ?? NorthStackSpot;

    private Vector2? CentreOfPuddles(bool south)
    {
        var spots = world.Children.OfType<SimEventObject>()
            .Where(o => o.IsActive && o.EObjRowId == DmuConstants.EObjId.GravitasPuddle && o.Position.Z > 0f == south)
            .Select(o => new Vector2(o.Position.X, o.Position.Z)).ToList();
        return spots.Count == 0 ? null : spots.Aggregate((a, b) => a + b) / spots.Count;
    }

    private bool HoldsTrap(PartyRole role)
        => world.Party.Get(role) is { } member && (member.HasStatus(DmuConstants.StatusId.DoubleTroubleTrap) || member.ShowsStatus(DmuConstants.StatusId.DoubleTroubleTrap));

    private IAiMove TrapPass() => AiMove.ByRole(PerRole.All.Select(role =>
    {
        var (puddles, toward) = role.IsDps() ? (SouthPuddles, TowardSouthPuddles) : (NorthPuddles, TowardNorthPuddles);
        var group = puddles - toward * PassDistance;
        return (role, HoldsTrap(role) ? group - toward * PassHolderBehind : group);
    }).ToArray());

    private IAiMove IntoPuddles() => AiMove.ByRole(PerRole.All.Select(role => (role, role.IsDps() ? SouthPuddles : NorthPuddles)).ToArray());
}
