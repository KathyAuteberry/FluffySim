using System.Collections.Generic;
using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.DmuNative.GravenImage3;

public class DmuGravenImage3Ai : IScenarioAi<DmuGravenImage3State>, ILearnTexts
{
    public virtual string Name => "Mana – Yan Flash";
    public virtual string Group => "Mana";

    private static readonly Vector3 AveMariaStatue = new(-5f, 0f, -75f);
    private const float GazeLands = 42.2f;
    private static readonly Vector3 IndolentWillStatue = new(5.25f, 0f, -66f);

    private DmuGravenImage3State state = null!;
    private SimWorld world = null!;

    public void Run(DmuGravenImage3State stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.2f, StartPositions, deadline: 7.5f);
        ai.Move(7.6f, () => DropSpots(early: true), arrivalTime: 14.1f, deadline: 14.3f);
        ai.Move(14.7f, () => DropSpots(early: false), arrivalTime: 17.2f, deadline: 17.3f);
        ai.Move(17.7f, TrapStacks, arrivalTime: 22.4f, deadline: 22.7f);
        ai.Move(24.4f, TeleportSpread, jitter: 0f, sprint: SprintsToTheWills, deadline: 28.3f, previewAt: 20f, reaction: SprintsToTheWills ? BotReaction.Prepared : BotReaction.Read);
        ai.Move(35.3f, FinalMysteryMagic, arrivalTime: 40.6f, deadline: 41f);
        world.Events.Add(41.1f, FaceTheGaze);
        ai.Gaze(35.3f, GazeLands, () => [state.AveMaria ? AveMariaStatue : IndolentWillStatue], lookAway: !state.AveMaria);
    }

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["StartPositions"] = "Start: take your opening spot ({where})",
        ["DropSpots"] = "Drop your Tele-trouncing: {where}",
        ["TrapStacks"] = "Stack for Double-trouble Trap: {where}",
        ["TeleportSpread"] = "Spread for the Wills: {where}",
        ["FinalMysteryMagic"] = "Dodge the last Mystery Magic: {where}",
    };

    public virtual float ReachFor(string label) => label switch
    {
        "FinalMysteryMagic" => 1.25f,
        "TrapStacks" => 0.6f,
        "DropSpots" => 0.5f,
        "TeleportSpread" => 0.4f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    private static IAiMove StartPositions() => AiMove.ByRole(
        (MainTank, new(0f, -6f)), (OffTank, new(-3f, -2f)),
        (RegenHealer, new(-3f, 3f)), (ShieldHealer, new(3f, 3f)),
        (MeleeDpsA, new(-1.5f, 2f)), (MeleeDpsB, new(1.5f, 2f)),
        (PhysRangedDps, new(-3f, 4.5f)), (CasterDps, new(3f, 4.5f)));

    protected virtual (Vector2 Early, Vector2 Late) BoxSpots(ArrowPair pair) => DmuGravenImage3State.DropSpots(pair);
    protected virtual bool SprintsToTheWills => false;
    protected virtual Vector2 WillsSpot(PartyRole role) => SpreadSpot(role);
    protected virtual Vector2 LastMysteryMagicSpot(PartyRole role, ThunderRoll thunder, bool stacks) => FinalSpot(role, thunder, stacks);

    private IAiMove DropSpots(bool early) => AiMove.ByRole(PerRole.All.Select(role =>
    {
        var (first, second) = BoxSpots(state.Arrows8[role]);
        return (role, early ? first : second);
    }).ToArray());

    private bool HoldsTrap(PartyRole role)
        => world.Party.Get(role) is { } member && (member.HasStatus(DmuConstants.StatusId.DoubleTroubleTrap) || member.ShowsStatus(DmuConstants.StatusId.DoubleTroubleTrap));

    private IAiMove TrapStacks() => AiMove.ByRole(PerRole.All.Select(role =>
    {
        var side = role.IsDps() ? 1f : -1f;
        return (role, new Vector2(side * (HoldsTrap(role) ? 8f : 4.5f), 0f));
    }).ToArray());

    internal static Vector2 SpreadSpot(PartyRole role) => role switch
    {
        MainTank => new(-4.2f, -4.6f), OffTank => new(3.7f, -4.6f),
        MeleeDpsA => new(-4.4f, 3.7f), MeleeDpsB => new(3.4f, 3.7f),
        PhysRangedDps => new(-8.5f, -8.5f), CasterDps => new(8.5f, -8.5f),
        RegenHealer => new(-8.5f, 8.5f), _ => new(8.5f, 8.5f),
    };

    private IAiMove TeleportSpread() => AiMove.ByRole(PerRole.All.Select(role => (role, WillsSpot(role))).ToArray());

    protected static Vector2 SpreadAnchor(PartyRole role) => role switch
    {
        MainTank => new(-8f, 7.5f), OffTank => new(7.5f, 7.5f),
        MeleeDpsA => new(-8f, -7.5f), MeleeDpsB => new(7f, -7.5f),
        RegenHealer => new(0f, 18.5f), ShieldHealer => new(18.5f, 0f),
        PhysRangedDps => new(-18.5f, 0f), _ => new(0f, -18.5f),
    };

    internal static Vector2 FinalSpot(PartyRole role, ThunderRoll thunder, bool stacks)
    {
        var anchor = stacks ? role.IsDps() ? new Vector2(-7.5f, -7.5f) : new Vector2(6f, 6f) : SpreadAnchor(role);
        return DmuMysteryMagic.NearestSafe(anchor, p => DmuMysteryMagic.SafeFromThunder(p, thunder, margin: 1.5f), reach: 19f);
    }

    private IAiMove FinalMysteryMagic()
        => AiMove.ByRole(PerRole.All.Select(role => (role, LastMysteryMagicSpot(role, state.Thunder, state.Fire.Stacks))).ToArray());

    private void FaceTheGaze()
    {
        var statue = state.AveMaria ? AveMariaStatue : IndolentWillStatue;
        foreach (var role in PerRole.All)
        {
            if (world.Party.Get(role) is not { } member || !world.Party.IsBotDriven(member)) continue;
            var toward = member.Placement().Face(statue).Rotation;
            member.TurnTo(state.AveMaria ? toward : toward + MathF.PI);
        }
    }
}
