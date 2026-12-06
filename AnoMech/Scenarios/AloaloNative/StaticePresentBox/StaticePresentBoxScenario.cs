using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.AloaloNative.StaticeTrickReload;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative.StaticePresentBox;

// Ring a Ring o' Explosions into Present Box and Fireworks. Ring a Ring o' Explosions' cast starts at 2 s.
public sealed class StaticePresentBoxScenario : IScenario
{
    private const int HelperCount = 8;
    public const float AddsSpawn = 11.08f;
    public const float TethersAppear = 11.70f;
    public const float ClawsWalk = 15.90f;
    public const float ChainsAppear = 19.79f;
    public const float MissilesWalk = 19.90f;
    public const float FireworksLand = 24.88f;
    public const float ChainsJudged = 24.89f;
    public const float BurstsLand = 25.17f;
    public const float RingsLand = 25.34f;
    public const float AddsVanish = 26.80f;
    public const float ClawSpeed = 2.9f;
    public const float MissileSpeed = 3.9f;
    // UNVERIFIED: how close an add has to come; retail catches came about a second after a claw was 3 y away.
    public const float ClawReach = 1.2f;
    public const float MissileReach = 1.0f;
    // UNVERIFIED: retail chains broke with the pair 36–39 y apart; two failures reached 37 y.
    public const float ChainsBreakAt = 37f;

    public string Name => "Present Box and Fireworks";
    public IPhase Phase => AloaloZone.StaticePhase;
    public bool SupportsSolo => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new StaticePresentBoxAi()];
    public object SettingsOverrides => Overrides;
    public StaticePresentBoxStateOverrides Overrides { get; } = new();
    public StaticePresentBoxState? LastState { get; private set; }

    private sealed class Chaser(SimEnemy add, SimCharacter target, float speed, float reach, bool claw)
    {
        public SimEnemy Add { get; } = add;
        public SimCharacter Target { get; } = target;
        public float Speed { get; } = speed;
        public float Reach { get; } = reach;
        public bool Claw { get; } = claw;
        public bool Walking { get; set; }
        public bool Done { get; set; }
    }

    private readonly List<SimEnemy> helpers = [];
    private readonly List<SimEnemy> bombs = [];
    private readonly List<SimEnemy> staffs = [];
    private readonly List<Chaser> chasers = [];
    private SimWorld world = null!;
    private StaticePresentBoxState state = null!;
    private SimEnemy statice = null!;
    private SimTether? chains;
    private int nextHelper;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new StaticePresentBoxState(world.Rng, Overrides);
        LastState = state;
        helpers.Clear();
        bombs.Clear();
        staffs.Clear();
        chasers.Clear();
        chains = null;
        nextHelper = 0;
        if (selectedAi is { } index && index >= 0 && index < AiStrats.Count)
            ((IScenarioAi<StaticePresentBoxState>)AiStrats[index]).Run(state, world);

        world.Events.Add(0f, Spawn);
        world.Events.Add(2.00f, () => statice.Cast(StaticeActions.RingARingOExplosions));
        world.Events.Add(5.83f, SpawnBombs);
        world.Events.Add(7.10f, () => statice.Cast(StaticeActions.PresentBox));
        world.Events.Add(7.55f, () => { if (bombs.Count > state.LitBomb) bombs[state.LitBomb].SetAnimationState(0, 1); });
        world.Events.Add(AddsSpawn, SpawnAdds);
        world.Events.Add(TethersAppear, TetherAdds);
        world.Events.Add(12.24f, () => statice.Cast(StaticeActions.Fireworks));
        world.Events.Add(14.34f, () => staffs.ForEach(s => s.Cast(StaticeActions.FaerieRing)));
        world.Events.Add(15.81f, () =>
        {
            foreach (var role in state.MissilePlayers) world.Party.Get(role)?.AttachLockonVfx(LockonId.FireworksSpread, 9f, persistent: false);
        });
        world.Events.Add(ClawsWalk, () => chasers.Where(c => c.Claw).ToList().ForEach(c => c.Walking = true));
        world.Events.Add(16.80f, () => world.Party.Get(state.PairTarget)?.AttachLockonVfx(LockonId.FireworksPair, 8f, persistent: false));
        world.Events.Add(ChainsAppear, Chain);
        world.Events.Add(MissilesWalk, () => chasers.Where(c => !c.Claw).ToList().ForEach(c => c.Walking = true));
        world.Events.Add(23.67f, () =>
        {
            foreach (var bomb in state.Bursting) if (bomb < bombs.Count) bombs[bomb].Cast(StaticeActions.Burst);
        });
        world.Events.Add(FireworksLand, Fireworks);
        world.Events.Add(ChainsJudged, JudgeTheChains);
        world.Events.Add(25.60f, () => bombs.ForEach(b => b.Despawn()));
        world.Events.Add(AddsVanish, () =>
        {
            foreach (var chaser in chasers)
            {
                chaser.Done = true;
                chaser.Add.Despawn();
            }
        });
        world.Events.Add(28.10f, () => staffs.ForEach(s => s.Despawn()));
        world.Events.Add(28.5f, () => DiagnosticLog.Info("[StaticePresentBox] End"));
    }

    public void Tick(float delta, float elapsed)
    {
        foreach (var chaser in chasers.Where(c => c.Walking && !c.Done))
        {
            if (!chaser.Target.IsAlive())
            {
                chaser.Done = true;
                chaser.Add.StopMoving();
                continue;
            }
            if (Vector3.Distance(chaser.Add.Position, chaser.Target.Position) <= chaser.Reach)
            {
                chaser.Done = true;
                chaser.Add.StopMoving();
                chaser.Add.Cast(chaser.Claw ? StaticeActions.DeathByClaw(chaser.Target) : StaticeActions.MissileBurst(chaser.Target));
                continue;
            }
            chaser.Add.MoveTo(chaser.Target.Position, chaser.Speed);
        }
        if (chains is { IsActive: true } c && c.StretchGt(ChainsBreakAt)) BreakTheChains();
    }

    private void Spawn()
    {
        statice = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.Statice, BNpcNameId.Statice, Level, Appearance: Looks.Statice, Targetable: false,
            EnemyList: EnemyListMode.Always, Placement: new Placement(Vector3.Zero, float.Pi)))!;
        for (var i = 0; i < HelperCount; i++)
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.Helper, BNpcNameId.Statice, Level, EnemyList: EnemyListMode.Never,
                    Visibility: SpawnVisibility.InvisibleHelper, Placement: new Placement(new Vector3(0f, 0f, -10f), 0f))) is { } helper)
                helpers.Add(helper);
    }

    private SimEnemy Helper(Vector2 at)
    {
        var helper = helpers[nextHelper++ % helpers.Count];
        helper.SetPosition(new Placement(new Vector3(at.X, 0f, at.Y), 0f));
        return helper;
    }

    private SimEnemy? SpawnAt(uint baseId, uint nameId, Vector2 at, float facing) =>
        world.SpawnEnemy(new EnemySpawnConfig(baseId, nameId, Level, EnemyList: EnemyListMode.Never,
            Placement: new Placement(new Vector3(at.X, 0f, at.Y), facing)));

    private void SpawnBombs()
    {
        foreach (var at in StaticeTrickReloadState.Bombs)
            if (SpawnAt(BNpcBaseId.Bomb, BNpcNameId.Bomb, at, 0f) is { } bomb) bombs.Add(bomb);
        if (bombs.Count < StaticeTrickReloadState.Bombs.Length) return;
        foreach (var triangle in state.Triangles)
            for (var i = 0; i < 3; i++)
                world.Tether(bombs[triangle[i]], bombs[triangle[(i + 1) % 3]], TetherId.BombsLink);
    }

    private void SpawnAdds()
    {
        foreach (var at in StaticePresentBoxState.Staffs)
            if (SpawnAt(BNpcBaseId.SurprisingStaff, BNpcNameId.SurprisingStaff, at, 0f) is { } staff) staffs.Add(staff);
        for (var i = 0; i < 2; i++)
        {
            Track(SpawnAt(BNpcBaseId.SurprisingClaw, BNpcNameId.SurprisingClaw, state.ClawStart(i), 0f), state.ClawPlayers[i], ClawSpeed, ClawReach, claw: true);
            Track(SpawnAt(BNpcBaseId.SurprisingMissile, BNpcNameId.SurprisingMissile, state.MissileStart(i), 0f), state.MissilePlayers[i], MissileSpeed, MissileReach, claw: false);
        }
    }

    private void Track(SimEnemy? add, PartyRole role, float speed, float reach, bool claw)
    {
        if (add is not null && world.Party.Get(role) is { } target) chasers.Add(new Chaser(add, target, speed, reach, claw));
    }

    private void TetherAdds()
    {
        foreach (var chaser in chasers) world.Tether(chaser.Add, chaser.Target, TetherId.Follow);
    }

    private void Chain()
    {
        var pair = state.MissilePlayers.Select(r => world.Party.Get(r)).OfType<SimCharacter>().ToList();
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
        foreach (var role in state.MissilePlayers) world.Party.Get(role)?.RemoveStatus(StatusId.BurningChains);
    }

    private void JudgeTheChains()
    {
        if (chains is not { Resolved: false }) return;
        chains.Despawn();
        chains.Resolved = true;
        var pair = state.MissilePlayers.Select(r => world.Party.Get(r)).OfType<SimCharacter>().Where(m => m.IsAlive()).ToList();
        foreach (var member in pair) member.RemoveStatus(StatusId.BurningChains);
        if (pair.Count > 0) Helper(Vector2.Zero).Cast(StaticeActions.BurningChainsFail(pair));
    }

    private void Fireworks()
    {
        foreach (var role in state.MissilePlayers)
            if (world.Party.Get(role) is { } member && member.IsAlive())
                Helper(new Vector2(member.Position.X, member.Position.Z)).Cast(StaticeActions.FireworksSpread, member);
        var pairTarget = world.Party.Get(state.PairTarget) is { } t && t.IsAlive() ? t
            : state.ClawPlayers.Select(r => world.Party.Get(r)).OfType<SimCharacter>().FirstOrDefault(m => m.IsAlive());
        if (pairTarget is not null)
            world.Events.Add(0.05f, () => Helper(new Vector2(pairTarget.Position.X, pairTarget.Position.Z)).Cast(StaticeActions.FireworksPair, pairTarget));
    }
}
