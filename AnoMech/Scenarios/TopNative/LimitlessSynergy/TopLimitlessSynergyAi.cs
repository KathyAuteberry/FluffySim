using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.TopNative.LimitlessSynergy.TopLimitlessSynergyScenario;

namespace AnoMech.Scenarios.TopNative.LimitlessSynergy;

public sealed class TopLimitlessSynergyAi : IScenarioAi<TopLimitlessSynergyState>, ILearnTexts
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";

    private static readonly Vector2 TrueSouthStack = new(0f, 6.5f);
    private const float ArrowClearance = 6.8f;
    private const float TetherLead = 56f;
    private const float TetherGrabShare = 0.3f;
    private const float TetherGrabbedBy = TethersAt + 1.7f;
    private const float TwiceComeRuinShowsAfterJump = 0.7f;

    private TopLimitlessSynergyState state = null!;
    private SimWorld world = null!;
    private AiManager ai = null!;

    public void Run(TopLimitlessSynergyState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.5f, () => GatherTrueSouth(), jitter: 0.3f, deadline: TethersAt);
        TankTakesATetherClockwise(PartyRole.MainTank);
        TankTakesATetherClockwise(PartyRole.OffTank);
        TanksTakeStolenTethersBack();
        ai.Move(SagittariusCast + 1.0f, () => StepClearOfTheArrow(), jitter: 0.2f, deadline: BladedanceHit - 0.2f);
        ai.Move(BladedanceHit + 0.6f, () => TanksBaitTheJumpAroundTheMiddle(), jitter: 0.2f, deadline: BeyondDefenseJump - 0.3f);
        world.Events.Add(BeyondDefenseJump + TwiceComeRuinShowsAfterJump, JumpedTankLeavesOtherTankStacks);
    }

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["GatherTrueSouth"] = "Gather true south: {where}",
        ["GrabYourBladedanceTether"] = "Grab your Bladedance tether: {where}",
        ["TakeTheTetherClockwise"] = "Take the tether out clockwise, cone away from the party: {where}",
        ["StepClearOfTheArrow"] = "Step clear of the arrow line: {where}",
        ["TanksBaitTheJumpAroundTheMiddle"] = "Tanks either side, everyone else in the middle: {where}",
        ["JumpedTankLeavesTheStack"] = "Jumped tank leaves, the other tank shares the middle: {where}",
    };

    public float ReachFor(string label) => label switch
    {
        "GatherTrueSouth" or "TakeTheTetherClockwise" or "TanksBaitTheJumpAroundTheMiddle" => 0.8f,
        "StepClearOfTheArrow" => 0.6f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    private IAiMove GatherTrueSouth() => AiMove.All(TrueSouthStack);
    private IAiMove StepClearOfTheArrow() => NonTanks(ClearOfArrow());

    private static Vector2 Polar(float bearing, float radius)
    {
        var p = TopNativeConstants.Polar(bearing, radius);
        return new Vector2(p.X, p.Z);
    }

    private void TankTakesATetherClockwise(PartyRole tank)
    {
        ai.Move(TethersAt + 0.3f, () => GrabYourBladedanceTether(tank, OnTheTether(TetherFor(tank))), jitter: 0f, deadline: TetherGrabbedBy, reaction: BotReaction.Tight);
        ai.Move(TetherGrabbedBy + 0.05f, () => TakeTheTetherClockwise(tank, TetherSpot(TetherFor(tank))), jitter: 0f, deadline: BladedanceHit - 0.2f, reaction: BotReaction.Quick);
    }

    private void TanksTakeStolenTethersBack()
        => ai.KeepTethers(new TetherDuty(TopNativeConstants.TetherId.OptimizedBladedance, TethersAt, BladedanceHit)
        {
            Holders = () => [PartyRole.MainTank, PartyRole.OffTank],
            GrabbedBy = TetherGrabbedBy + 0.5f,
            Spot = (_, tether) => TetherSpot(TetherFrom(tether.Anchor!)),
            StillWorksAt = (tether, spot) => TetherWorksAt(TetherFrom(tether.Anchor!), spot),
        });

    private int TetherFrom(SimCharacter clone) => Enumerable.Range(0, 2).MinBy(i => Vector2.Distance(new(clone.Position.X, clone.Position.Z), CloneSpot(i)));

    private int TetherFor(PartyRole tank)
    {
        var own = tank == PartyRole.MainTank ? 0 : 1;
        var otherTank = tank == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;
        return Holds(tank, 1 - own) || Holds(otherTank, own) ? 1 - own : own;
    }

    private bool Holds(PartyRole role, int tether) => HolderOfTheTetherFrom(CloneSpot(tether)) is { } holder && ReferenceEquals(holder, world.Party.Get(role));

    private float CloneBearing(int tether) => tether == 0 ? state.BladedanceNorthBearing : state.BladedanceSouthBearing;
    private Vector2 CloneSpot(int tether) => Polar(CloneBearing(tether), CloneRadius);

    private Vector2 OnTheTether(int tether)
    {
        var clone = CloneSpot(tether);
        var holder = (HolderOfTheTetherFrom(clone) ?? world.Party.Get(state.TetherSeeds[tether]))?.Position is { } p ? new Vector2(p.X, p.Z) : TrueSouthStack;
        return Vector2.Lerp(holder, clone, TetherGrabShare);
    }

    private SimCharacter? HolderOfTheTetherFrom(Vector2 clone) => world.Children.OfType<SimTether>()
        .FirstOrDefault(t => t.IsActive && t.A is { } from && Vector2.Distance(new(from.Position.X, from.Position.Z), clone) < 1f)?.B;

    private static IAiMove GrabYourBladedanceTether(PartyRole tank, Vector2 grab) => AiMove.Single(tank, grab);
    private static IAiMove TakeTheTetherClockwise(PartyRole tank, Vector2 spot) => AiMove.Single(tank, spot);

    private Vector2 TetherSpot(int tether)
    {
        var cloneBearing = CloneBearing(tether);
        foreach (var lead in new[] { TetherLead, 46f, 66f, 40f, 72f, 34f, 78f })
        foreach (var radius in new[] { 19f, 17f })
        {
            var spot = Polar(cloneBearing + lead, radius);
            if (TetherWorksAt(tether, spot)) return spot;
        }
        return Polar(cloneBearing + TetherLead, 19f);
    }

    private bool TetherWorksAt(int tether, Vector2 spot)
        => spot.Length() <= 19.5f && ArrowDistance(spot) >= 6.5f
           && ConeMisses(CloneSpot(tether), spot, ClearOfArrow()) && ConeMisses(CloneSpot(tether), spot, Vector2.Zero);

    private static bool ConeMisses(Vector2 clone, Vector2 tank, Vector2 point)
    {
        var axis = Vector2.Normalize(tank - clone);
        var toPoint = Vector2.Normalize(point - clone);
        return Vector2.Dot(axis, toPoint) < MathF.Cos(MathF.PI / 180f * 38f);
    }

    private float ArrowDistance(Vector2 point)
    {
        var origin = Polar(state.SagittariusBearing, CloneRadius);
        var axis = Vector2.Normalize(TrueSouthStack - origin);
        var rel = point - origin;
        return Vector2.Dot(rel, axis) < 0 ? float.MaxValue : MathF.Abs(rel.X * axis.Y - rel.Y * axis.X);
    }

    private Vector2 ClearOfArrow()
    {
        var origin = Polar(state.SagittariusBearing, CloneRadius);
        var axis = Vector2.Normalize(TrueSouthStack - origin);
        var normal = new Vector2(-axis.Y, axis.X);
        var offset = Vector2.Dot(-origin, normal);
        var away = offset >= 0 ? normal : -normal;
        return away * MathF.Max(0f, ArrowClearance - MathF.Abs(offset));
    }

    private static IAiMove NonTanks(Vector2 spot)
    {
        var coords = new Vector2?[8];
        foreach (var role in Enum.GetValues<PartyRole>().Where(r => !r.IsTank())) coords[(int)role] = spot;
        return AiMove.Create(coords).NaturalOrder();
    }

    private IAiMove TanksBaitTheJumpAroundTheMiddle()
    {
        var coords = new Vector2?[8];
        foreach (var role in Enum.GetValues<PartyRole>()) coords[(int)role] = Vector2.Zero;
        coords[(int)PartyRole.MainTank] = Polar(state.BeyondDefenseBearing - 20f, 9f);
        coords[(int)PartyRole.OffTank] = Polar(state.BeyondDefenseBearing + 20f, 9f);
        return AiMove.Create(coords).NaturalOrder();
    }

    private static IAiMove JumpedTankLeavesTheStack(PartyRole tank, Vector2 to) => AiMove.Single(tank, to);

    private void JumpedTankLeavesOtherTankStacks()
    {
        foreach (var tank in new[] { PartyRole.MainTank, PartyRole.OffTank })
        {
            if (world.Party.Get(tank) is not { } member || !member.IsAlive()) continue;
            var hit = member.ShowsStatus(TopNativeConstants.StatusId.TwiceComeRuin);
            var side = tank == PartyRole.MainTank ? -1f : 1f;
            var to = hit ? Polar(state.BeyondDefenseBearing + side * 100f, 10f) : Vector2.Zero;
            ai.Move(0.05f, () => JumpedTankLeavesTheStack(tank, to), jitter: 0f, deadline: PilePitchAt - 0.3f, reaction: BotReaction.Quick);
        }
    }
}
