using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UwuNative.Predation;

public sealed class UwuPredationAi : IScenarioAi<UwuPredationState>
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";

    private const float RimRadius = 18f;
    private const float AfterburnHalfWidth = 5f;
    private const float SecondSetSidestep = 6f;
    private const float AwayFromTitan = 10f;
    private const float AwayFromUltima = 15f;

    private UwuPredationState state = null!;

    public void Run(UwuPredationState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world, BotReaction.Read);
        var cardinal = CardinalOppositeGarudaAwayFromTitan();
        var firstSet = DodgeIfritsDashAndTitansFirstLandslides(cardinal);
        var secondSet = SecondSetSpot();

        ai.Move(15f, () => AiMove.All(cardinal.Position2), jitter: 0.25f, sprint: true, reaction: BotReaction.Tight);
        ai.Move(18.8f, () => AiMove.All(firstSet.Position2), jitter: 0.05f, sprint: true, reaction: BotReaction.Quick);
        ai.Move(21f, () => AiMove.All(secondSet.Position2), jitter: 0, sprint: true, reaction: BotReaction.Quick);
        ai.Move(25.4f, MeleeAndSupportsNorthD3D4South, jitter: 0.25f, reaction: BotReaction.Prepared);
        ai.Move(37.5f, () => EruptionBaits(new(-4, 15), new(4, 15)), jitter: 0.25f);
        ai.Move(39.25f, () => EruptionBaits(new(-10.5f, 8.5f), new(10.5f, 8.5f)), jitter: 0.25f, reaction: BotReaction.Tight);
        ai.Move(41.45f, () => EruptionBaits(new(-15, -1), new(15, -1)), jitter: 0.25f, reaction: BotReaction.Tight);
        ai.Move(43.25f, () => EruptionBaits(new(-13, -8.5f), new(13, -8.5f)), jitter: 0.25f, reaction: BotReaction.Tight);
        ai.Move(45.35f, () => AiMove.All(new(0, -8.9f)), jitter: 0.25f, sprint: true, reaction: BotReaction.Quick);
        ai.Move(54f, () => AiMove.All(new(0, -18)), jitter: 0.25f, reaction: BotReaction.Tight);
        ai.Move(55.75f, StepAsideFromUltimasLandslideTowardsTitan, jitter: 0.05f, reaction: BotReaction.Quick);
        ai.Move(58f, () => AiMove.All(new(0, -18)), jitter: 0.25f);
        ai.Move(60f, () => MainTankClockwiseOfTheParty(-12f, -14f), jitter: 0.25f);
        ai.Move(72.6f, () => MainTankClockwiseOfTheParty(-7.5f, -7.5f), jitter: 0.5f, reaction: BotReaction.Prepared);
        ai.Move(76.2f, () => MainTankClockwiseOfTheParty(-12f, -14f), jitter: 0.25f, reaction: BotReaction.Prepared);
    }

    internal Placement SecondSetSpot(UwuPredationState stateParam)
    {
        state = stateParam;
        return SecondSetSpot();
    }

    private Placement SecondSetSpot()
    {
        var cardinal = CardinalOppositeGarudaAwayFromTitan();
        return BetweenTheRunesInTheAfterburn(cardinal) ?? DodgeEverySecondSetAoe(cardinal);
    }

    internal static bool TakesTheAfterburn(Placement spot) => InTheAfterburn(spot);

    private static readonly Placement[] Cardinals =
    [
        new(new(0, 0, -RimRadius), Geometry.LookAtCenterRotation[DirectionEnum.N]),
        new(new(RimRadius, 0, 0), Geometry.LookAtCenterRotation[DirectionEnum.E]),
        new(new(0, 0, RimRadius), Geometry.LookAtCenterRotation[DirectionEnum.S]),
        new(new(-RimRadius, 0, 0), Geometry.LookAtCenterRotation[DirectionEnum.W]),
    ];

    private Placement CardinalOppositeGarudaAwayFromTitan()
    {
        var clear = Cardinals.Where(c =>
            Vector2.Distance(c.Position2, state.GarudaPlacement.Position2) > Geometry.WickedTornadoOuterRadius
            && Vector2.Distance(c.Position2, state.TitanPlacement.Position2) > AwayFromTitan).ToList();
        var candidates = clear.Count > 0 ? clear : [.. Cardinals];
        return candidates.OrderByDescending(c => Vector2.Distance(c.Position2, state.TitanPlacement.Position2)).First();
    }

    private Placement DodgeIfritsDashAndTitansFirstLandslides(Placement cardinal) =>
        FarthestFromDanger(cardinal, SecondSetSidestep, HitByFirstSet) ?? cardinal;

    private Placement? BetweenTheRunesInTheAfterburn(Placement cardinal) =>
        FarthestFromDanger(cardinal, AfterburnHalfWidth - 0.5f, p => HitBySecondSetBesidesTheAfterburn(p));

    private Placement DodgeEverySecondSetAoe(Placement cardinal) =>
        FarthestFromDanger(cardinal, SecondSetSidestep, p => HitBySecondSetBesidesTheAfterburn(p) || InTheAfterburn(p)) ?? cardinal;

    private static Placement? FarthestFromDanger(Placement cardinal, float reach, System.Func<Placement, bool> hit)
    {
        const int Steps = 40;
        var offsets = Enumerable.Range(-Steps, 2 * Steps + 1).Select(i => reach * i / Steps).ToArray();
        var unsafeOffsets = offsets.Where(o => hit(AlongTheRim(cardinal, o))).ToArray();
        var safeOffsets = offsets.Where(o => !unsafeOffsets.Contains(o)).ToArray();
        if (safeOffsets.Length == 0) return null;
        float Clearance(float o) => unsafeOffsets.Length == 0 ? float.MaxValue : unsafeOffsets.Min(u => System.MathF.Abs(u - o));
        var best = safeOffsets.OrderByDescending(o => System.MathF.Min(Clearance(o), reach)).ThenBy(System.MathF.Abs).First();
        return AlongTheRim(cardinal, best);
    }

    private static Placement AlongTheRim(Placement cardinal, float distance) => cardinal.RotateAroundOrigin(distance / RimRadius);

    private bool HitByFirstSet(Placement spot)
    {
        var finder = new CharacterFind<Spot>([new Spot(spot.Position)]);
        if (finder.InsideActionAoe(ActionId.CrimsonCyclone, state.IfritPlacement).Count > 0) return true;
        foreach (var rotation in Geometry.TitanLandslideOffsets)
            if (finder.InsideActionAoe(ActionId.LandslideLine, new(state.TitanPlacement.Position, state.TitanPlacement.Rotation + rotation)).Count > 0)
                return true;
        return false;
    }

    private bool HitBySecondSetBesidesTheAfterburn(Placement spot)
    {
        if (Vector2.Distance(spot.Position2, state.UltimaPlacement.Position2) < AwayFromUltima) return true;
        var finder = new CharacterFind<Spot>([new Spot(spot.Position)]);
        foreach (var rotation in Geometry.TitanLandslideAwakenOffsets)
            if (finder.InsideActionAoe(ActionId.LandslideAwaken, new(state.TitanPlacement.Position, state.TitanPlacement.Rotation + rotation)).Count > 0)
                return true;
        return false;
    }

    private static bool InTheAfterburn(Placement spot)
    {
        var finder = new CharacterFind<Spot>([new Spot(spot.Position)]);
        foreach (var line in Geometry.CrimsonCycloneAwakenPlacements)
            if (finder.InsideActionAoe(ActionId.CrimsonCycloneAwaken, line).Count > 0) return true;
        return false;
    }

    private static IAiMove MeleeAndSupportsNorthD3D4South() => AiMove.Create(
        new(-1.5f, -10), new(0, -8), new(0, -8), new(0, -8), new(0, -8), new(0, -8), new(0, 8), new(0, 8)).NaturalOrder();

    private static IAiMove EruptionBaits(Vector2 d3, Vector2 d4) => AiMove.Create(null, null, null, null, null, null, d3, d4).NaturalOrder();

    private IAiMove StepAsideFromUltimasLandslideTowardsTitan()
    {
        var titan = state.ScenarioObjects.Titan;
        Vector2[] sides = [new(-3.75f, -17.5f), new(3.75f, -17.5f)];
        if (titan == null) return AiMove.All(sides[0]);
        var titanAt = new Vector2(titan.Position.X, titan.Position.Z);
        return AiMove.All(sides.OrderBy(s => Vector2.DistanceSquared(s, titanAt)).First());
    }

    private static IAiMove MainTankClockwiseOfTheParty(float mainTankZ, float partyZ) => AiMove.Create(
        new(5, mainTankZ), new(-5, partyZ), new(-5, partyZ), new(-5, partyZ), new(-5, partyZ), new(-5, partyZ), new(-5, partyZ), new(-5, partyZ)).NaturalOrder();

    private sealed class Spot(Vector3 position) : IPositioned
    {
        public Vector3 Position { get; } = position;
        public float Rotation => 0f;
    }
}
