using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.DmuNative.Elements;

public sealed class DmuElementsAi : IScenarioAi<DmuElementsState>, ILearnTexts
{
    public string Name => "Mana – Yan Flash (TLB3)";
    public string Group => "Mana";

    private const float ChaosHold = 12.5f;
    private const float FrontSafe = 32f;
    private const float SideSafe = 58f;
    private const float ImplosionStackRadius = 6.5f;
    private const float AlreadyThereDegrees = 15f;

    private DmuElementsState state = null!;
    private SimWorld world = null!;

    public void Run(DmuElementsState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.2f, SouthOfKefka, deadline: 7.8f);
        ai.Move(8.0f, HeroSidesBesideTheirBoss, arrivalTime: 11.8f);
        ai.Move(13.0f, TanksHoldBothBossesMid, arrivalTime: 15f, previewAt: 11f);
        ai.Move(34.2f, ChaosTankPullsChaosToTheEdgeBehindTheWindCrystal, deadline: 39.8f);
        ai.Move(34.2f, ExdeathTankPullsExdeathToTheEmptyCorner, deadline: 40.5f);
        ai.Move(34.2f, PartyToTlb3Spots, arrivalTime: 43f);
        ai.Move(40.0f, ChaosTankBackToTheStack, arrivalTime: 42.5f, previewAt: 36.5f);
        ai.Move(44.3f, ExdeathTankBackToTheStack, arrivalTime: 48f, previewAt: 41f);
        ai.Move(52.4f, ExdeathTankTakesTheBusterBeyondExdeath, deadline: 59.5f, reaction: BotReaction.Prepared);
        world.Events.Add(59.6f, ExdeathTankBotInvulnsTheBuster);
        ai.UseAction(59.1f, ExdeathTank, job => PracticeDefensiveActions.TankAction(job), () => world.Party.Get(ExdeathTank) as SimPlayer);
        ai.Move(63.6f, ExdeathTankPullsExdeathUnderChaos, sprint: true, deadline: 68.2f, previewAt: 60.5f);
        ai.Move(69.0f, () => ImplosionSpots(firstWave: true, role => role != ExdeathTank), arrivalTime: 73.4f);
        ai.Move(69.0f, () => ExdeathTankGoesRoundChaosClockwise(quarters: 1), jitter: 0f, deadline: 70.5f, previewAt: 68.3f);
        ai.Move(70.5f, () => ExdeathTankGoesRoundChaosClockwise(quarters: 2), jitter: 0f, deadline: 72.0f, previewAt: 68.3f);
        ai.Move(72.0f, () => ImplosionSpots(firstWave: true, role => role == ExdeathTank), jitter: 0f, arrivalTime: 73.4f, previewAt: 68.3f);
        ai.Move(74.1f, () => ImplosionSpots(firstWave: false, _ => true), arrivalTime: 75.8f, previewAt: 71.5f);
        ai.Move(76.1f, AllToTlb3Spots, arrivalTime: 77.8f, previewAt: 74.2f);
    }

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["SouthOfKefka"] = "Start just south of Kefka ({where})",
        ["HeroSidesBesideTheirBoss"] = "Go to your boss's side: Chaos west, Exdeath east ({where})",
        ["TanksHoldBothBossesMid"] = "Tanks pick up both bosses, everyone else stacks south ({where})",
        ["ChaosTankPullsChaosToTheEdgeBehindTheWindCrystal"] = "Drag Chaos to the edge behind the wind crystal ({where})",
        ["ExdeathTankPullsExdeathToTheEmptyCorner"] = "Drag Exdeath towards the empty corner ({where})",
        ["PartyToTlb3Spots"] = "Go to your TLB3 spot for your element ({where})",
        ["ChaosTankBackToTheStack"] = "Come back to the stack ({where})",
        ["ExdeathTankBackToTheStack"] = "Come back to the stack ({where})",
        ["ExdeathTankTakesTheBusterBeyondExdeath"] = "Take the Thunder III buster out past Exdeath and invuln ({where})",
        ["ExdeathTankPullsExdeathUnderChaos"] = "Run through Chaos to D1 and D2's place, so Exdeath ends up on top of Chaos ({where})",
        ["ExdeathTankGoesRoundChaosClockwise"] = "Go back to the stack clockwise around Chaos ({where})",
        ["ImplosionSpots"] = "Dodge Chaos's Implosion halves ({where})",
        ["AllToTlb3Spots"] = "Back to your TLB3 spot for the second elements ({where})",
    };

    public float ReachFor(string label) => label switch
    {
        "PartyToTlb3Spots" or "AllToTlb3Spots" => 1.5f,
        "ExdeathTankPullsExdeathToTheEmptyCorner" => 1.25f,
        "ImplosionSpots" => 0.6f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    private Vector2 Wind => DmuElementsCorners.Direction(state.WindCorner);
    private Vector2 Water => DmuElementsCorners.Direction(state.WaterCorner);

    private Vector2 Spot(float towardWind, float towardWater) => Wind * towardWind + Water * towardWater;
    private Vector2 Tlb3Spot(PartyRole role) => Tlb3Spot(role, Wind, Water);

    private static IAiMove SouthOfKefka() => AiMove.ByRole(PerRole.All.Select(r => (r, new Vector2(0f, 4f))).ToArray());

    private IAiMove HeroSidesBesideTheirBoss() => AiMove.ByRole(
        (ChaosTank, new(-4.5f, 1f)), (ShieldHealer, new(-3.5f, 2.5f)), (MeleeDpsA, new(-4.5f, 2.5f)), (MeleeDpsB, new(-3.5f, 3.5f)),
        (ExdeathTank, new(4.5f, 1f)), (RegenHealer, new(3.5f, 2.5f)), (PhysRangedDps, new(4.5f, 2.5f)), (CasterDps, new(3.5f, 3.5f)));

    private IAiMove TanksHoldBothBossesMid() => AiMove.ByRole(
        (ChaosTank, new(5.5f, -1.5f)), (ExdeathTank, new(-5.5f, -1.5f)),
        (RegenHealer, new(-0.5f, 4f)), (ShieldHealer, new(0.5f, 4f)), (MeleeDpsA, new(-0.5f, 5f)), (MeleeDpsB, new(0.5f, 5f)),
        (PhysRangedDps, new(-0.5f, 6f)), (CasterDps, new(0.5f, 6f)));

    private PartyRole ChaosTank => state.ChaosTank;
    private PartyRole ExdeathTank => state.ExdeathTank;

    private IAiMove ChaosTankPullsChaosToTheEdgeBehindTheWindCrystal() => AiMove.ByRole((ChaosTank, Spot(19.5f, 0f)));

    private IAiMove ExdeathTankPullsExdeathToTheEmptyCorner() => AiMove.ByRole((ExdeathTank, Spot(-15.5f, 0f)));

    internal static Vector2 Tlb3Spot(PartyRole role, Vector2 wind, Vector2 water)
    {
        var (towardWind, towardWater) = role switch
        {
            MainTank => (6f, 0.6f),
            OffTank => (6f, -0.6f),
            RegenHealer => (5.4f, 0.3f),
            ShieldHealer => (5.4f, -0.3f),
            MeleeDpsA => (18f, 0.5f),
            MeleeDpsB => (18f, -0.5f),
            PhysRangedDps => (-6.5f, 17f),
            _ => (6.5f, 15f),
        };
        return wind * towardWind + water * towardWater;
    }

    private IAiMove PartyToTlb3Spots() =>
        AiMove.ByRole(PerRole.All.Where(r => !r.IsTank()).Select(r => (r, Tlb3Spot(r))).ToArray());

    private IAiMove AllToTlb3Spots() => AiMove.ByRole(PerRole.All.Select(r => (r, Tlb3Spot(r))).ToArray());

    private IAiMove ChaosTankBackToTheStack() => AiMove.ByRole((ChaosTank, Tlb3Spot(ChaosTank)));

    private IAiMove ExdeathTankBackToTheStack() => AiMove.ByRole((ExdeathTank, Tlb3Spot(ExdeathTank)));

    private IAiMove ExdeathTankTakesTheBusterBeyondExdeath() => AiMove.ByRole((ExdeathTank, Spot(-12f, 0f)));

    private void ExdeathTankBotInvulnsTheBuster()
    {
        if (world.Party.Get(ExdeathTank) is not SimPlayer) BotActions.UseInvulnerability(world, ExdeathTank);
    }

    private IAiMove ExdeathTankPullsExdeathUnderChaos() => AiMove.ByRole((ExdeathTank, Spot(18f, 0f)));

    private IAiMove ExdeathTankGoesRoundChaosClockwise(int quarters)
    {
        var (origin, _) = ChaosPlacement();
        var stack = ImplosionSpot(ExdeathTank, firstWave: true);
        var spot = DegreesClockwise(Wind, stack - origin) > quarters * 90f + AlreadyThereDegrees
            ? origin + QuarterTurnsClockwise(Wind, quarters) * ImplosionStackRadius
            : stack;
        return AiMove.ByRole((ExdeathTank, spot));
    }

    private static Vector2 QuarterTurnsClockwise(Vector2 direction, int quarters)
        => quarters == 0 ? direction : QuarterTurnsClockwise(new Vector2(-direction.Y, direction.X), quarters - 1);

    private static float DegreesClockwise(Vector2 from, Vector2 to)
    {
        var degrees = (MathF.Atan2(to.Y, to.X) - MathF.Atan2(from.Y, from.X)) * 180f / MathF.PI;
        return degrees < 0f ? degrees + 360f : degrees;
    }

    private IAiMove ImplosionSpots(bool firstWave, Func<PartyRole, bool> includes)
        => AiMove.ByRole(PerRole.All.Where(includes).Select(role => (role, ImplosionSpot(role, firstWave))).ToArray());

    private Vector2 ImplosionSpot(PartyRole role, bool firstWave)
    {
        var (origin, front) = ChaosPlacement();
        var side = new Vector2(-front.Y, front.X);
        if (Vector2.Dot(side, Water) < 0f) side = -side;
        var frontAndBackFirst = !state.Latitudinal;
        var dodgeIntoSides = firstWave == frontAndBackFirst;
        Vector2 Around(float radius, float degrees)
        {
            var rad = degrees * MathF.PI / 180f;
            return origin + (front * MathF.Cos(rad) + side * MathF.Sin(rad)) * radius;
        }
        return role switch
        {
            MeleeDpsA or MeleeDpsB => Around(5.5f, dodgeIntoSides ? 180f - SideSafe : 180f) + side * (role == MeleeDpsA ? 0.5f : -0.5f),
            PhysRangedDps => Around(20f, dodgeIntoSides ? SideSafe : FrontSafe - 6f),
            CasterDps => Around(15f, dodgeIntoSides ? SideSafe + 6f : FrontSafe),
            _ => Around(ImplosionStackRadius, dodgeIntoSides ? SideSafe : 0f) + side * StackOffset(role),
        };
    }

    private static float StackOffset(PartyRole role) => role switch
    {
        MainTank => 0.6f,
        OffTank => -0.6f,
        RegenHealer => 0.3f,
        _ => -0.3f,
    };

    private (Vector2 Origin, Vector2 Front) ChaosPlacement()
    {
        if (world.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == DmuConstants.BNpcBaseId.ChaosP3 && e.IsActive) is { } chaos)
            return (new Vector2(chaos.Position.X, chaos.Position.Z), new Vector2(MathF.Sin(chaos.Rotation), MathF.Cos(chaos.Rotation)));
        return (Wind * ChaosHold, -Wind);
    }
}
