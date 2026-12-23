using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UcobNative.NaelLines.UcobNaelLinesScenario;

namespace AnoMech.Scenarios.UcobNative.NaelLines;

public sealed class UcobNaelLinesAi : IScenarioAi<UcobNaelLinesState>, ILearnTexts
{
    public string Name => "Elemental – Tuufless";
    public string Group => "Elemental";

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["OpenAroundNael"] = "Main tank north, everyone else behind Nael ({where})",
        ["ThundersLeftAndRightInsideTheFirstDynamo"] = "Stay close for Dynamo, Thunders step out left and right ({where})",
        ["ResolveTheFirstLine"] = "Follow the rest of Nael's line with the party ({where})",
        ["StackForTheFirstFireWhileDodgingWings"] = "Stack for the first Fireball and leave the Wings, Dooms cleanse in the puddles they leave ({where})",
        ["TakeTheSecondFireAlone"] = "Second Fireball: its target goes north alone, everyone else stacks ({where})",
        ["ThundersLeaveTheSecondStack"] = "Thunders leave the stack left and right ({where})",
        ["StackForTheBeamThenResolveTheSecondLine"] = "Stack for the beam, then follow the rest of the line ({where})",
        ["DodgeThreeWingsAndCleanseTheSecondDooms"] = "Leave all three Wings together, Dooms cleanse in the puddles they leave ({where})",
        ["StackForTheThirdFireWithoutTheSecondFirePlayer"] = "Back under Nael, main tank north ({where})",
        ["SpreadForRavenDive"] = "Spread around Nael for Raven Dive ({where})",
        ["ResolveTheThirdLine"] = "Follow the rest of Nael's line with the party ({where})",
        ["DodgeThreeWingsAndCleanseTheThirdDooms"] = "Leave all three Wings together, Dooms cleanse in the puddles they leave ({where})",
        ["RecentreNaelForRavensbeak"] = "Back around Nael for Ravensbeak, main tank north ({where})",
    };

    public float ReachFor(string label) => label switch
    {
        nameof(SpreadForRavenDive) or nameof(ResolveTheThirdLine) => 0.6f,
        nameof(ThundersLeftAndRightInsideTheFirstDynamo) => 0.8f,
        nameof(ResolveTheFirstLine) or nameof(StackForTheBeamThenResolveTheSecondLine) or nameof(DodgeThreeWingsAndCleanseTheSecondDooms)
            or nameof(DodgeThreeWingsAndCleanseTheThirdDooms) => 1f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    private const float WingStep = 6.4f;
    private const float ClearOfWing = 5.4f;
    private const float ThunderReach = 8.5f;
    private const float SpreadRadius = 6f;

    private static readonly Vector2 Middle = new(0f, 3f);
    private static readonly Vector2 OutsideTheChariot = new(0f, 11f);

    private AiManager ai = null!;
    private UcobNaelLinesState state = null!;
    private readonly List<(float At, PartyRole? Role, Func<IAiMove> Move, float Jitter, string Label)> orders = [];

    public void Run(UcobNaelLinesState stateParam, SimWorld world)
    {
        state = stateParam;
        ai = new AiManager(world, BotReaction.Read);
        orders.Clear();
        OpenAroundNael();
        ThundersLeftAndRightInsideTheFirstDynamo();
        ResolveTheFirstLine();
        StackForTheFirstFireWhileDodgingWings();
        TakeTheSecondFireAlone();
        ThundersLeaveTheSecondStack();
        StackForTheBeamThenResolveTheSecondLine();
        DodgeThreeWingsAndCleanseTheSecondDooms();
        StackForTheThirdFireWithoutTheSecondFirePlayer();
        SpreadForRavenDive();
        ResolveTheThirdLine();
        DodgeThreeWingsAndCleanseTheThirdDooms();
        RecentreNaelForRavensbeak();
        ScheduleOrdersDueByTheNextOne(world.Party.PlayerRole);
    }

    private void ScheduleOrdersDueByTheNextOne(PartyRole player)
    {
        foreach (var order in orders)
        {
            var next = orders.Where(o => o.At > order.At && (o.Role is null || o.Role == player)).Select(o => o.At).DefaultIfEmpty(RavensbeakAt + 0.1f).Min();
            var deadline = next - order.At > 1f ? next - 0.1f : next + 0.05f;
            ai.Move(order.At, order.Move, jitter: order.Jitter, deadline: deadline, order: order.Label,
                previewAt: order.Label == nameof(RecentreNaelForRavensbeak) ? order.At - 2.5f : null, reaction: order.Label switch
            {
                nameof(ResolveTheFirstLine) or nameof(ResolveTheThirdLine) => BotReaction.Tight,
                nameof(StackForTheFirstFireWhileDodgingWings) or nameof(DodgeThreeWingsAndCleanseTheSecondDooms)
                    or nameof(DodgeThreeWingsAndCleanseTheThirdDooms) => BotReaction.Quick,
                _ => null,
            });
        }
    }

    private void All(float at, Func<Vector2> spot, Func<PartyRole, Vector2?>? except = null, [CallerMemberName] string label = "")
        => orders.Add((at, null, () => AiMove.ByRole(PerRole.All.Select(r => (r, except?.Invoke(r) ?? spot())).ToArray()), 0.2f, label));

    private void Each(float at, Func<PartyRole, Vector2> spot, [CallerMemberName] string label = "")
        => orders.Add((at, null, () => AiMove.ByRole(PerRole.All.Select(r => (r, spot(r))).ToArray()), 0.2f, label));

    private void One(float at, PartyRole role, Func<Vector2> spot, [CallerMemberName] string label = "")
        => orders.Add((at, role, () => AiMove.ByRole((role, spot())), 0f, label));

    private Vector2 Wing(int index) => state.WingSpots.Count > index ? state.WingSpots[index] : Middle;

    private Vector2 ClearOf(int wing, Vector2 spot)
    {
        var from = spot - Wing(wing);
        return from.Length() >= ClearOfWing ? spot : Wing(wing) + (from.Length() < 0.1f ? Vector2.UnitX : Vector2.Normalize(from)) * ClearOfWing;
    }

    private void OpenAroundNael() => Each(0f, AroundNael);

    private static Vector2 AroundNael(PartyRole r) => r == MainTank ? new Vector2(0f, -4.5f) : UcobNativeSpawn.Polar2(110f + 20f * (int)r, 5f);

    private static int PriorityIndex(IReadOnlyList<PartyRole> pair, PartyRole role) => pair.OrderBy(r => (int)r).ToList().IndexOf(role);

    private Vector2? ThunderSpot(int set, PartyRole role, Vector2 left, Vector2 right) => PriorityIndex(state.Lightnings[set], role) switch
    {
        0 => left,
        1 => right,
        _ => null,
    };

    private void ThundersLeftAndRightInsideTheFirstDynamo()
        => All(FirstQuoteAt + 0.8f, () => new Vector2(0f, 4.8f), r => ThunderSpot(0, r, new(-5f, 0f), new(5f, 0f)));

    private Vector2 FirstStack => state.FirstLineChariot ? OutsideTheChariot : Middle;
    private Vector2 SecondStack => state.SecondLineChariot ? OutsideTheChariot : Middle;

    private void ResolveTheFirstLine() => All(DynamoAt + 0.1f, () => FirstStack);

    private static Vector2 Corner(Vector2 start, int step, Vector2 along, Vector2 across) => step switch
    {
        1 => start + along * WingStep,
        2 => start + along * WingStep + across * WingStep,
        3 => start + across * WingStep,
        _ => start,
    };

    private static readonly Vector2 East = Vector2.UnitX;
    private static readonly Vector2 North = -Vector2.UnitY;

    private void StackForTheFirstFireWhileDodgingWings()
    {
        All(WingsAt[0][0] + 0.15f, () => ClearOf(0, Corner(FirstStack, 1, East, North)));
        var dooms = state.Dooms[0];
        All(WingsAt[0][1] + 0.15f, () => ClearOf(1, Corner(FirstStack, 2, East, North)), r => r == dooms[0] ? Wing(0) : null);
        One(WingsAt[0][1] + 1.5f, dooms[0], () => Corner(FirstStack, 3, East, North));
        One(WingsAt[0][1] + SalvationAppearsAfter + 0.1f, dooms[1], () => Wing(1));
    }

    private void TakeTheSecondFireAlone()
        => All(TetherAt[1] + 0.3f, () => Middle, r => r == state.Fires[1] ? new Vector2(0f, -11f) : null);

    private void ThundersLeaveTheSecondStack()
        => All(FireAt[1] + 0.3f, () => Middle, r => ThunderSpot(1, r, new(-9f, 0f), new(9f, 0f)));

    private void StackForTheBeamThenResolveTheSecondLine()
    {
        All(LightningHitsAt[1] + 0.2f, () => Middle);
        All(BeamAt + 0.1f, () => SecondStack);
    }

    private void DodgeThreeWingsAndCleanseTheSecondDooms()
    {
        var at = WingsAt[1];
        var dooms = state.Dooms[1];
        All(at[0] + 0.15f, () => ClearOf(2, Corner(SecondStack, 1, East, North)));
        All(at[1] + 0.15f, () => ClearOf(3, Corner(SecondStack, 2, East, North)), r => r == dooms[0] ? Wing(2) : null);
        One(at[1] + 1.5f, dooms[0], () => Corner(SecondStack, 3, East, North));
        One(at[1] + 2.7f, dooms[0], () => Corner(SecondStack, 2, East, North));
        var gather = Corner(SecondStack, 3, East, North);
        All(at[2] + 0.15f, () => ClearOf(4, gather), r => r == dooms[1] ? Wing(3)
            : LastDoomNearestTheWings(r, gather));
        All(LightningHitsAt[2] + 0.2f, () => gather, r => r == state.Fires[1] ? gather + new Vector2(-11f, 0f) : null);
        One(LightningHitsAt[2] + 0.25f, dooms[2], () => Wing(4));
        One(LightningHitsAt[2] + 2.25f, dooms[2], () => dooms[2] == state.Fires[1] ? Wing(4) : gather);
    }

    private Vector2? LastDoomNearestTheWings(PartyRole role, Vector2 gather)
    {
        if (!state.Lightnings[2].Contains(role)) return null;
        var near = state.Lightnings[2].Contains(state.Dooms[1][2]) ? role == state.Dooms[1][2] : PriorityIndex(state.Lightnings[2], role) == 1;
        return gather + (near ? new Vector2(0f, -ThunderReach) : new Vector2(-ThunderReach, 0f));
    }

    private void StackForTheThirdFireWithoutTheSecondFirePlayer()
        => All(FireAt[2] + 0.5f, () => Middle, r => r == MainTank ? new Vector2(0f, -4.5f) : null);

    private static Vector2 SpreadSpot(PartyRole role) => UcobNativeSpawn.Polar2(role switch
    {
        MainTank => 0f, OffTank => 45f, ShieldHealer => 90f, MeleeDpsB => 135f,
        CasterDps => 180f, PhysRangedDps => 225f, MeleeDpsA => 270f, _ => 315f,
    }, SpreadRadius);

    private void SpreadForRavenDive() => Each(ThirdQuoteAt + 0.5f, SpreadSpot);

    private Vector2 Outward => Vector2.Normalize(SpreadSpot(state.RavenDive));
    private Vector2 Sideways => new(-Outward.Y, Outward.X);
    private Vector2 ThirdStack => state.ThirdLineChariot ? Outward * -7f : Outward * 2f;
    private Vector2 Across => state.ThirdLineChariot ? Outward : -Outward;

    private void ResolveTheThirdLine() => All(RavenDiveAt + 0.25f, () => ThirdStack);

    private void DodgeThreeWingsAndCleanseTheThirdDooms()
    {
        var at = WingsAt[2];
        var dooms = state.Dooms[2];
        var second = Corner(ThirdStack, 1, Sideways, Across);
        var third = Corner(ThirdStack, 2, Sideways, Across);
        var fourth = Corner(ThirdStack, 3, Sideways, Across);
        All(at[0] + 0.15f, () => ClearOf(5, second), r => ThunderSpot(3, r, second + Sideways * ThunderReach, second - Across * ThunderReach));
        All(LightningHitsAt[3] + 0.1f, () => second);
        All(at[1] + 0.15f, () => ClearOf(6, third), r => r == dooms[0] ? Wing(5) : null);
        One(at[1] + 1.5f, dooms[0], () => fourth);
        One(at[1] + 2.7f, dooms[0], () => third);
        All(at[2] + 0.15f, () => ClearOf(7, fourth), r => r == dooms[1] ? Wing(6) : null);
        One(at[2] + SalvationAppearsAfter + 0.15f, dooms[2], () => Wing(7));
        One(at[2] + SalvationAppearsAfter + 2f, dooms[2], () => fourth);
    }

    private void RecentreNaelForRavensbeak() => Each(RavensbeakAt - 2f, AroundNael);
}
