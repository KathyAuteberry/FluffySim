using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.AloaloNative.StaticeDartboard;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative.StaticePinwheel;

// Pinwheeling Dartboard with Fireworks. Pinwheeling Dartboard's cast starts at 2 s.
public sealed class StaticePinwheelScenario : IScenario
{
    private const int HelperCount = 8;
    public const float FirstWallLands = 15.54f;
    public const float WallStep = 1.1f;
    public const float SpreadsMarked = 14.25f;
    public const float ChainsAppear = 18.23f;
    public const float ChainsJudged = 23.32f;
    public const float FireworksLand = 23.33f;
    public const float UncommonGroundAt = 23.85f;
    public const float ChainsBreakAt = StaticePresentBox.StaticePresentBoxScenario.ChainsBreakAt;
    private const float BullsEyeSeconds = 18f;

    public string Name => "Pinwheeling Dartboard";
    public IPhase Phase => AloaloZone.StaticePhase;
    public bool SupportsSolo => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new StaticePinwheelAi()];
    public object SettingsOverrides => Overrides;
    public StaticePinwheelStateOverrides Overrides { get; } = new();
    public StaticePinwheelState? LastState { get; private set; }
    public IReadOnlyList<PartyRole> Scorched => scorched;

    private readonly List<SimEnemy> helpers = [];
    private readonly List<PartyRole> scorched = [];
    private SimWorld world = null!;
    private StaticePinwheelState state = null!;
    private SimEnemy statice = null!;
    private SimEnemy? ball;
    private SimEnemy? homing;
    private SimTether? chains;
    private int nextHelper;

    public static float WallLands(int step) => FirstWallLands + step * WallStep;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new StaticePinwheelState(world.Rng, Overrides);
        LastState = state;
        helpers.Clear();
        scorched.Clear();
        ball = null;
        homing = null;
        chains = null;
        nextHelper = 0;
        if (selectedAi is { } index && index >= 0 && index < AiStrats.Count)
            ((IScenarioAi<StaticePinwheelState>)AiStrats[index]).Run(state, world);

        world.Events.Add(0f, Spawn);
        world.Events.Add(2.00f, () => statice.Cast(StaticeActions.PinwheelingDartboard));
        world.Events.Add(4.68f, () => ball = SpawnAt(BNpcBaseId.BallOfFire, BNpcNameId.BallOfFire, Vector2.Zero));
        world.Events.Add(5.57f, () =>
        {
            world.Map.AddEffect(MapEffect.KetudukeArena, MapEffect.DartboardSlot);
            foreach (var role in state.BullsEyes) world.Party.Get(role)?.AddStatus(StatusId.BullsEye, BullsEyeSeconds);
        });
        world.Events.Add(5.89f, () => homing = SpawnAt(BNpcBaseId.HomingPattern, BNpcNameId.HomingPattern, StaticePinwheelState.HomingSpots[state.Forbidden]));
        world.Events.Add(7.45f, () => ball?.AttachLockonVfx(state.Clockwise ? LockonId.FireClockwise : LockonId.FireCounterClockwise, 6f, persistent: false));
        world.Events.Add(7.54f, () =>
        {
            ball?.Cast(StaticeActions.FireSpread);
            Walls(0);
        });
        for (var step = 1; step < StaticePinwheelState.WallSteps; step++)
        {
            var s = step;
            world.Events.Add(WallLands(s), () => Walls(s));
        }
        world.Events.Add(10.68f, () => statice.Cast(StaticeActions.Fireworks));
        world.Events.Add(SpreadsMarked, () =>
        {
            foreach (var role in state.SpreadPlayers) world.Party.Get(role)?.AttachLockonVfx(LockonId.FireworksSpread, 9f, persistent: false);
        });
        world.Events.Add(15.23f, () => world.Party.Get(state.PairTarget)?.AttachLockonVfx(LockonId.FireworksPair, 8f, persistent: false));
        world.Events.Add(ChainsAppear, Chain);
        world.Events.Add(ChainsJudged, JudgeTheChains);
        world.Events.Add(FireworksLand, Fireworks);
        world.Events.Add(23.77f, () => world.Map.AddEffect(0x08000001, MapEffect.DartboardSlot));
        world.Events.Add(UncommonGroundAt, JudgeTheColours);
        world.Events.Add(26.81f, () =>
        {
            world.Map.AddEffect(0x00080004, MapEffect.DartboardSlot);
            homing?.Despawn();
        });
        world.Events.Add(28.23f, () => ball?.Despawn());
        world.Events.Add(29f, () => DiagnosticLog.Info("[StaticePinwheel] End"));
    }

    public void Tick(float delta, float elapsed)
    {
        if (chains is { IsActive: true, Resolved: false } c && c.StretchGt(ChainsBreakAt)) BreakTheChains();
    }

    private void Spawn()
    {
        statice = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.Statice, BNpcNameId.Statice, Level, Appearance: Looks.Statice, Targetable: true,
            EnemyList: EnemyListMode.Always, Placement: new Placement(Vector3.Zero, float.Pi)))!;
        for (var i = 0; i < HelperCount; i++)
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.Helper, BNpcNameId.Statice, Level, EnemyList: EnemyListMode.Never,
                    Visibility: SpawnVisibility.InvisibleHelper, Placement: new Placement(new Vector3(0f, 0f, -10f), 0f))) is { } helper)
                helpers.Add(helper);
    }

    private SimEnemy Helper(Vector2 at, float facing = 0f)
    {
        var helper = helpers[nextHelper++ % helpers.Count];
        helper.SetPosition(new Placement(new Vector3(at.X, 0f, at.Y), facing));
        return helper;
    }

    private SimEnemy? SpawnAt(uint baseId, uint nameId, Vector2 at) =>
        world.SpawnEnemy(new EnemySpawnConfig(baseId, nameId, Level, EnemyList: EnemyListMode.Never,
            Placement: new Placement(new Vector3(at.X, 0f, at.Y), 0f)));

    private void Walls(int step)
    {
        for (var wall = 0; wall < StaticePinwheelState.Walls; wall++)
        {
            var radians = state.WallDegrees(wall, step) * MathF.PI / 180f;
            var origin = new Vector2(MathF.Sin(radians), MathF.Cos(radians)) * StaticePinwheelState.WallInner;
            Helper(origin, radians).Cast(StaticeActions.FireSpreadWall(step == 0, Scorch));
        }
    }

    private void Scorch(EnemyActionContext ctx)
    {
        foreach (var hit in ctx.Hits.OfType<ISimPartyMember>())
        {
            scorched.Add(hit.Role);
            DiagnosticLog.Warn($"[StaticePinwheel] {hit.Role} walked into a fire wall at ({((SimCharacter)hit).Position.X:F1}, {((SimCharacter)hit).Position.Z:F1}) t={world.Events.Elapsed:F2}.");
        }
    }

    private void Chain()
    {
        var pair = state.SpreadPlayers.Select(r => world.Party.Get(r)).OfType<SimCharacter>().ToList();
        if (pair.Count < 2) return;
        foreach (var member in pair)
        {
            member.AttachLockonVfx(LockonId.BurningChains, 5f, persistent: false);
            member.AddStatus(StatusId.BurningChains, ChainsJudged - ChainsAppear);
        }
        chains = world.Tether(pair[0], pair[1], TetherId.BurningChains);
    }

    private void BreakTheChains()
    {
        if (chains is null) return;
        chains.Despawn();
        chains.Resolved = true;
        foreach (var role in state.SpreadPlayers) world.Party.Get(role)?.RemoveStatus(StatusId.BurningChains);
    }

    private void JudgeTheChains()
    {
        if (chains is not { Resolved: false }) return;
        chains.Despawn();
        chains.Resolved = true;
        var pair = state.SpreadPlayers.Select(r => world.Party.Get(r)).OfType<SimCharacter>().Where(m => m.IsAlive()).ToList();
        foreach (var member in pair) member.RemoveStatus(StatusId.BurningChains);
        if (pair.Count > 0) Helper(Vector2.Zero).Cast(StaticeActions.BurningChainsFail(pair));
    }

    private void Fireworks()
    {
        foreach (var role in state.SpreadPlayers)
            if (world.Party.Get(role) is { } member && member.IsAlive())
                Helper(new Vector2(member.Position.X, member.Position.Z)).Cast(StaticeActions.FireworksSpread, member);
        var pairTarget = world.Party.Get(state.PairTarget) is { } t && t.IsAlive() ? t
            : state.NonSpreadPlayers.Select(r => world.Party.Get(r)).OfType<SimCharacter>().FirstOrDefault(m => m.IsAlive());
        if (pairTarget is not null)
            world.Events.Add(0.03f, () => Helper(new Vector2(pairTarget.Position.X, pairTarget.Position.Z)).Cast(StaticeActions.FireworksPair, pairTarget));
    }

    // Uncommon Ground holds if the Bull's-eye players stand on two colours, neither the cancelled one.
    private void JudgeTheColours()
    {
        var bullsEyes = state.BullsEyes.Select(r => world.Party.Get(r)).OfType<SimCharacter>().Where(m => m.IsAlive()).ToList();
        var colours = bullsEyes.Select(m => StaticeDartboardState.Colour(new Vector2(m.Position.X, m.Position.Z))).ToList();
        if (colours.Distinct().Count() == colours.Count && !colours.Contains(state.Forbidden)) Helper(Vector2.Zero).Cast(StaticeActions.UncommonGround);
        else Helper(Vector2.Zero).Cast(StaticeActions.UncommonGroundFail(() => bullsEyes));
    }
}
