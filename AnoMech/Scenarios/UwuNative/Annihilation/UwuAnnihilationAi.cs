using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using Scenario = AnoMech.Scenarios.UwuNative.Annihilation.UwuAnnihilationScenario;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UwuNative.Annihilation;

public sealed class UwuAnnihilationAi : IScenarioAi<UwuAnnihilationState>
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";

    private static readonly PartyRole[] NorthDps = [MeleeDpsA, MeleeDpsB, CasterDps];
    private const PartyRole MesohighDps = PhysRangedDps;

    private UwuAnnihilationState state = null!;
    private SimWorld world = null!;

    public void Run(UwuAnnihilationState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world, BotReaction.Read);

        ai.Move(0.5f, () => Everyone(StackSouthWestOfUltima), jitter: 0.3f);
        ai.Move(Scenario.WeightsAt[0] + 0.4f, () => Everyone(StackSouthEastOfUltima), jitter: 0.3f, reaction: BotReaction.Prepared);
        ai.Move(Scenario.WeightsAt[1] + 0.3f, () => Everyone(StackForFlamingCrush), jitter: 0.3f, arrivalTime: Scenario.FlamingCrushAt - 0.3f, reaction: BotReaction.Prepared);
        ai.Move(Scenario.WeightsAt[2] + 0.1f, Split, jitter: 0.3f, sprint: true);
        ai.Move(Scenario.WeightsAt[2] + 0.1f, () => Only(MesohighDps, SouthWithTheTether), jitter: 0f, sprint: true, reaction: BotReaction.None);
        HoldMesohigh(MesohighDps, Scenario.WeightsAt[2] + 1.0f, Scenario.MesohighAt[0], SouthWithTheTether);
        ai.Move(Scenario.OrbsAt[0] + 1.7f, () => Tanks(ClearOfTheOrb), jitter: 0.2f, reaction: BotReaction.Prepared);
        ai.Move(Scenario.MesohighAt[0] + 1.2f, BeforeTheFirstFeatherRain, jitter: 0.3f, reaction: BotReaction.Prepared);
        ai.Move(Scenario.FeatherRainTargetAt[0] + 0.2f, AfterTheFirstFeatherRainTargets, jitter: 0.3f, sprint: true, reaction: BotReaction.Quick);
        ai.Move(Scenario.OrbsAt[1] + 1.0f, () => Tanks(NorthBehindUltima), jitter: 0.3f, sprint: true);
        ai.Move(Scenario.LandslideAt[0] + 2.3f, SecondLandslides, jitter: 0.3f, sprint: true, reaction: BotReaction.Quick);
        ai.Move(Scenario.LandslideAt[1] + 2.1f, EyeOfTheStormAndOrbs, jitter: 0.3f, sprint: true, reaction: BotReaction.None);
        HoldMesohigh(state.SearingWindHealer, Scenario.MesohighTetherAt[1] + 0.6f, Scenario.MesohighAt[1], SouthOutOfTheTanksReach);
        ai.Move(Scenario.FeatherRainTargetAt[1] + 0.2f, AfterTheSecondFeatherRainTargets, jitter: 0.3f, reaction: BotReaction.Prepared);
        ai.Move(Scenario.FeatherRainAt[1] + 1.5f, ForHomingLasers, jitter: 0.3f);
    }

    private PartyRole OtherHealer => state.SearingWindHealer == RegenHealer ? ShieldHealer : RegenHealer;

    // The retail party takes the same spots whichever corner Titan is in; only the Searing Wind
    // healer's dodge goes to Ifrit's side.
    private Vector2 IfritSide(Vector2 titanWest) => new(titanWest.X * state.Side, titanWest.Y);

    private static readonly Vector2 StackSouthWestOfUltima = new(-4.5f, -5f);
    private static readonly Vector2 StackSouthEastOfUltima = new(3f, -5.2f);
    private static readonly Vector2 StackForFlamingCrush = new(-5.5f, -3f);
    private static readonly Vector2 OnTheOrb = new(2.5f, -4.6f);
    private static readonly Vector2 NorthBehindUltima = new(0f, -16.6f);
    private static readonly Vector2 SouthWithTheTether = new(-3f, 6f);
    private static readonly Vector2 InsideTheEye = new(-7.5f, -7.8f);
    private static readonly Vector2 ClearOfTheOrb = new(6f, -9.5f);
    private static readonly Vector2 SouthOutOfTheTanksReach = new(-2f, 11f);

    private static IAiMove Everyone(Vector2 spot) => AiMove.All(spot);

    private IAiMove Only(PartyRole role, Vector2 at) => AiMove.Single(role, at);

    private static IAiMove Tanks(Vector2 spot)
    {
        var coords = new Vector2?[8];
        coords[(int)MainTank] = coords[(int)OffTank] = spot;
        return AiMove.Create(coords).NaturalOrder();
    }

    private IAiMove Split()
    {
        var coords = new Vector2?[8];
        coords[(int)MainTank] = coords[(int)OffTank] = OnTheOrb;
        coords[(int)RegenHealer] = coords[(int)ShieldHealer] = new Vector2(-13f, -4f);
        foreach (var dps in NorthDps) coords[(int)dps] = new Vector2(-7f, -11f);
        return AiMove.Create(coords).NaturalOrder();
    }

    private IAiMove BeforeTheFirstFeatherRain()
    {
        var coords = new Vector2?[8];
        coords[(int)MainTank] = coords[(int)OffTank] = ClearOfTheOrb;
        coords[(int)state.SearingWindHealer] = new Vector2(-12f, 2f);
        coords[(int)OtherHealer] = new Vector2(-12f, -9f);
        foreach (var dps in NorthDps.Append(MesohighDps)) coords[(int)dps] = new Vector2(-6f, -12f);
        return AiMove.Create(coords).NaturalOrder();
    }

    private IAiMove AfterTheFirstFeatherRainTargets()
    {
        var coords = new Vector2?[8];
        coords[(int)MainTank] = coords[(int)OffTank] = OnTheOrb;
        coords[(int)state.SearingWindHealer] = new Vector2(1f, 18f);
        coords[(int)OtherHealer] = NorthBehindUltima;
        foreach (var dps in NorthDps.Append(MesohighDps)) coords[(int)dps] = NorthBehindUltima;
        return AiMove.Create(coords).NaturalOrder();
    }

    // Tuufless: the MT clockwise, the rest anti-clockwise, the Searing Wind healer into Ifrit's corner.
    private IAiMove SecondLandslides()
    {
        var coords = new Vector2?[8];
        foreach (var role in PerRole.All) coords[(int)role] = new Vector2(-11f, -12f);
        coords[(int)MainTank] = new Vector2(11.5f, -12f);
        coords[(int)state.SearingWindHealer] = IfritSide(new Vector2(9f, 15f));
        return AiMove.Create(coords).NaturalOrder();
    }

    private IAiMove EyeOfTheStormAndOrbs()
    {
        var coords = new Vector2?[8];
        foreach (var role in PerRole.All) coords[(int)role] = InsideTheEye;
        coords[(int)MainTank] = OnTheOrb;
        coords[(int)state.SearingWindHealer] = SouthOutOfTheTanksReach;
        return AiMove.Create(coords).NaturalOrder();
    }

    private IAiMove AfterTheSecondFeatherRainTargets()
    {
        var coords = new Vector2?[8];
        foreach (var role in PerRole.All) coords[(int)role] = new Vector2(-7f, -11.5f);
        coords[(int)MainTank] = new Vector2(6.5f, -8.5f);
        coords[(int)state.SearingWindHealer] = new Vector2(3f, 11f);
        return AiMove.Create(coords).NaturalOrder();
    }

    private IAiMove ForHomingLasers()
    {
        var coords = new Vector2?[8];
        foreach (var role in PerRole.All) coords[(int)role] = new Vector2(-7f, -7f);
        coords[(int)MainTank] = new Vector2(0f, -9.5f);
        coords[(int)OffTank] = new Vector2(6f, -5f);
        coords[(int)state.SearingWindHealer] = SouthOutOfTheTanksReach;
        return AiMove.Create(coords).NaturalOrder();
    }

    // Steps into the tether until it holds it, then carries it to its spot; re-checked until it resolves.
    private void HoldMesohigh(PartyRole role, float from, float until, Vector2 spot)
    {
        for (var t = from; t < until - 0.1f; t += 0.4f)
            world.Events.Add(t, () =>
            {
                var tether = world.Children.OfType<SimTether>().FirstOrDefault(x => x.TetherId == UwuConstants.TetherId.Mesohigh && x.IsActive && !x.Resolved);
                if (tether is null || world.Party.Get(role) is not { } member || !member.IsAlive() || !world.Party.IsBotDriven(member)) return;
                if (!ReferenceEquals(tether.B, member))
                {
                    if (!member.IsIntercepting) member.Intercept(tether, 1.5f);
                    return;
                }
                if (Vector2.Distance(new Vector2(member.Position.X, member.Position.Z), spot) > 0.5f)
                    member.MoveTo(new Vector3(spot.X, 0f, spot.Y));
            });
    }
}
