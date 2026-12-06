using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative.StaticeTrickReload;

// Aero IV through the first Trick Reload: Trapshooting, Trigger Happy and Ring a Ring o' Explosions.
// Aero IV's cast starts at 2 s.
public sealed class StaticeTrickReloadScenario : IScenario
{
    private const int HelperCount = 12;
    public const float FirstLoad = 18.73f;
    public const float LoadStep = 1.07f;
    public const float FirstTrapshootingLands = 35.41f;
    public const float ConesLand = 42.43f;
    public const float BombsSpawn = 50.61f;
    public const float SecondTrapshootingLands = 67.86f;

    public string Name => "Trick Reload and Trigger Happy";
    public IPhase Phase => AloaloZone.StaticePhase;
    public bool SupportsSolo => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new StaticeTrickReloadAi()];
    public object SettingsOverrides => Overrides;
    public StaticeTrickReloadStateOverrides Overrides { get; } = new();
    public StaticeTrickReloadState? LastState { get; private set; }

    private readonly List<SimEnemy> helpers = [];
    private readonly List<SimEnemy> slices = [];
    private readonly List<SimEnemy> bombs = [];
    private SimWorld world = null!;
    private StaticeTrickReloadState state = null!;
    private SimEnemy statice = null!;
    private int nextHelper;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new StaticeTrickReloadState(world.Rng, Overrides);
        LastState = state;
        helpers.Clear();
        slices.Clear();
        bombs.Clear();
        nextHelper = 0;
        if (selectedAi is { } index && index >= 0 && index < AiStrats.Count)
            ((IScenarioAi<StaticeTrickReloadState>)AiStrats[index]).Run(state, world);

        world.Events.Add(0f, Spawn);
        world.Events.Add(2.00f, () => statice.Cast(StaticeActions.AeroIV));
        world.Events.Add(7.56f, () => world.Map.AddEffect(MapEffect.KetudukeArena, MapEffect.StaticeArenaSlot));
        world.Events.Add(12.67f, () => statice.Cast(StaticeActions.TrickReload));
        for (var load = 0; load < StaticeTrickReloadState.Loads; load++)
        {
            var misload = state.Misloads[load];
            world.Events.Add(FirstLoad + load * LoadStep, () => statice.Cast(StaticeActions.Load(misload)));
        }
        world.Events.Add(27.34f, () => statice.Cast(StaticeActions.Trapshooting(first: true)));
        world.Events.Add(FirstTrapshootingLands, () => Trapshoot(state.StackFirst));
        world.Events.Add(37.37f, () =>
        {
            for (var i = 0; i < slices.Count; i++) slices[i].AttachLockonVfx(LockonId.SliceOrderFirst + (uint)i, 6f, persistent: false);
        });
        world.Events.Add(37.46f, () =>
        {
            statice.Cast(StaticeActions.TriggerHappy);
            for (var slice = 1; slice <= 6; slice++)
                Helper(Vector2.Zero, StaticeTrickReloadState.SliceFacing(slice))
                    .Cast(slice == state.SafeSlice ? StaticeActions.TriggerHappyFake : StaticeActions.TriggerHappyCone);
        });
        world.Events.Add(46.62f, () => statice.Cast(StaticeActions.RingARingOExplosions));
        world.Events.Add(BombsSpawn, SpawnBombs);
        world.Events.Add(59.77f, () => statice.Cast(StaticeActions.Trapshooting(first: false)));
        world.Events.Add(66.30f, () =>
        {
            foreach (var bomb in state.Bursting) bombs[bomb].Cast(StaticeActions.Burst);
        });
        world.Events.Add(SecondTrapshootingLands, () => Trapshoot(!state.StackFirst));
        world.Events.Add(69f, () => DiagnosticLog.Info("[StaticeTrickReload] End"));
    }

    private void Spawn()
    {
        statice = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.Statice, BNpcNameId.Statice, Level, Appearance: Looks.Statice, Targetable: true,
            EnemyList: EnemyListMode.Always, Placement: new Placement(Vector3.Zero, float.Pi)))!;
        for (var slice = 1; slice <= 6; slice++)
        {
            var at = StaticeTrickReloadState.SliceAt(slice);
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.ConeSlice, BNpcNameId.ConeSlice, Level, EnemyList: EnemyListMode.Never,
                    Placement: new Placement(new Vector3(at.X, 0f, at.Y), 0f))) is { } marker)
                slices.Add(marker);
        }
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

    // UNVERIFIED: that animation state 0 = 1 is what lights the bomb; retail's spawn packet carries it.
    private void SpawnBombs()
    {
        foreach (var at in StaticeTrickReloadState.Bombs)
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.Bomb, BNpcNameId.Bomb, Level, EnemyList: EnemyListMode.Never,
                    Placement: new Placement(new Vector3(at.X, 0f, at.Y), 0f))) is { } bomb)
                bombs.Add(bomb);
        if (bombs.Count < StaticeTrickReloadState.Bombs.Length) return;
        foreach (var triangle in state.Triangles)
            for (var i = 0; i < 3; i++)
                world.Tether(bombs[triangle[i]], bombs[triangle[(i + 1) % 3]], TetherId.BombsLink);
        bombs[state.LitBomb].SetAnimationState(0, 1);
    }

    private void Trapshoot(bool stack)
    {
        var alive = world.Party.ActiveMembers().Where(m => m.IsAlive()).ToList();
        if (stack)
        {
            if ((world.Party.Get(state.StackTarget) is { } target && target.IsAlive() ? target : alive.FirstOrDefault()) is { } t)
                Helper(new Vector2(t.Position.X, t.Position.Z)).Cast(StaticeActions.TrapshootingStack, t);
            return;
        }
        foreach (var member in alive) Helper(new Vector2(member.Position.X, member.Position.Z)).Cast(StaticeActions.TrapshootingSpread, member);
    }
}
