using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.FruNative.ParadiseRegained.FruParadiseRegainedState;
using Actions = AnoMech.Scenarios.Fru.FruActions;

namespace AnoMech.Scenarios.FruNative.ParadiseRegained;

public sealed class FruParadiseRegainedScenario : IScenario
{
    public bool SupportsMultiplayer => true;
    public string Name => "Paradise Regained";
    public IPhase Phase => FruZone.P5;
    public float BgmSecondsAtStart => 52.84f;

    public IReadOnlyList<IScenarioAi> AiStrats => [new FruParadiseRegainedAi(), new FruParadiseRegainedElementalAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly FruParadiseRegainedSettingsWindow settingsWindow = new();

    private SimWorld world = null!;
    private FruParadiseRegainedState state = null!;
    public FruParadiseRegainedState? LastState { get; private set; }
    private SimEnemy? pandora;
    internal SimEnemy? SharedPandora { get; set; }
    internal float PolarizingOffset { get; set; }
    // The full phase's second Paradise passes without a word.
    internal bool Silent { get; set; }
    private SimEnemy? busterHelper;
    private SimEnemy? towerHelper;
    private readonly MapEffectTower?[] towers = new MapEffectTower?[3];
    private SimTether? wingTether;
    // Per round: the light line's helper, then the dark one's.
    private readonly SimEnemy?[,] lineHelpers = new SimEnemy?[4, 2];
    private readonly bool[] linesAimed = new bool[4];

    public void Run(SimWorld worldParam, int? selectedAi) => Run(worldParam, selectedAi, false);

    internal void Run(SimWorld worldParam, int? selectedAi, bool polarizingOnly)
    {
        world = worldParam;
        Array.Clear(towers);
        Array.Clear(lineHelpers);
        Array.Clear(linesAimed);
        wingTether = null;
        if (!polarizingOnly && settingsWindow.Overrides.RequireInvulnerability) world.PracticeInvulnerability.Start();
        else world.PracticeInvulnerability.Clear();
        state = LastState = new FruParadiseRegainedState(world.Rng, settingsWindow.Overrides);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            (AiStrats[idx] is FruParadiseRegainedElementalAi
                ? new FruParadiseRegainedElementalAi(polarizingOnly, PolarizingOffset)
                : new FruParadiseRegainedAi(polarizingOnly, PolarizingOffset)).Run(state, world);

        world.Events.Add(0f, SpawnActors);
        world.Events.Add(1f, () => pandora?.SetTarget(world.Party.Get(PartyRole.MainTank), follow: false));
        if (!polarizingOnly)
        {
            world.Events.Add(1.3f, () => pandora?.Cast(ActionId.ParadiseRegained, animationLock: 3.1f));
            world.Events.Add(1.35f, () => KeepFacingTank(PartyRole.MainTank));
            world.Events.Add(TowerShowAt(0), () => ShowTower(0));
            world.Events.Add(7.27f, () => BattleTalk(0x27, RyneBattleTalk));
            world.Events.Add(8.3f, () =>
            {
                pandora?.SetModelState(4);
                TetherWingBait(0);
                pandora?.Cast(state.DarkFirst ? ActionId.WingsDarkThenLight : ActionId.WingsLightThenDark, animationLock: 0.2f);
            });
            world.Events.Add(TowerShowAt(1), () => ShowTower(1));
            world.Events.Add(12.4f, TargetWingBait);
            world.Events.Add(12.4f, () => BattleTalk(0x28, GaiaBattleTalk));
            world.Events.Add(TowerShowAt(2), () => ShowTower(2));
            world.Events.Add(15.5f, () => FaceTank(PartyRole.MainTank));
            world.Events.Add(TowerHitAt(0), () => { ResolveTower(0); WingCleave(0); });
            world.Events.Add(16.5f, () => WingBuster(0));
            world.Events.Add(17f, () => TetherWingBait(1));
            world.Events.Add(TowerHitAt(1), () => ResolveTower(1));
            world.Events.Add(19.4f, () => { FaceTank(PartyRole.OffTank); KeepFacingTank(PartyRole.OffTank); WingCleave(1); });
            world.Events.Add(20.2f, () => { WingBuster(1); pandora?.SetModelState(0); });
            world.Events.Add(20.7f, () => wingTether?.Despawn());
            world.Events.Add(TowerHitAt(2), () => ResolveTower(2));
            world.Events.Add(23.1f, () =>
            {
                world.PracticeInvulnerability.Clear();
                KeepFacingTank(PartyRole.MainTank);
                pandora?.SetTarget(world.Party.Get(PartyRole.MainTank), follow: false);
            });
        }
        var offset = (polarizingOnly ? -29.35f : 0f) + PolarizingOffset;
        // Her heading decides which line is light, so it holds from this cast through the last path.
        world.Events.Add(30.35f + offset, () =>
        {
            pandora?.KeepFacing(null);
            pandora?.Cast(ActionId.PolarizingStrikes, animationLock: 2.1f);
        });
        for (var round = 0; round < 4; round++)
        {
            var r = round;
            world.Events.Add(LinesAt(r) - 0.1f + offset, () => AimLines(r));
            world.Events.Add(LinesAt(r) + offset, () => CastLines(r));
            if (r < 3) world.Events.Add(PathsCastAt(r) + offset, () => pandora?.Cast(ActionId.PolarizingPaths, animationLock: 2.1f));
            world.Events.Add(EchoAt(r) + offset, () => Echo(r));
        }
        world.Events.Add(49.45f + offset, () => BattleTalk(0x29, GaiaBattleTalk));
        world.Events.Add(52.8f + offset, () => KeepFacingTank(PartyRole.MainTank));
        world.Events.Add(54.47f + offset, () => BattleTalk(0x2A, RyneBattleTalk));
    }

    public void Tick(float delta, float elapsed)
    {
        foreach (var tower in towers) tower?.Tick(world.Party);
    }

    private void SpawnActors()
    {
        pandora = SharedPandora ?? world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Pandora,
            NameId: BNpcNameId.Pandora,
            Level: Level,
            Targetable: true,
            EnemyList: EnemyListMode.Always,
            Placement: new Placement(Vector3.Zero, MathF.PI),
            LayoutId: LayoutId.PandoraP5));
        busterHelper = SpawnHelper(Vector3.Zero, MathF.PI);
        towerHelper = SpawnHelper(Vector3.Zero);
        for (var round = 0; round < 4; round++)
            for (var side = 0; side < 2; side++)
                lineHelpers[round, side] = SpawnHelper(Vector3.Zero);
    }

    private SimEnemy? SpawnHelper(Vector3 position, float rotation = 0f) => world.SpawnEnemy(new EnemySpawnConfig(
        BNpcBaseId: AnoMech.Scenarios.FruNative.FruConstants.BNpcBaseId.Helper,
        NameId: BNpcNameId.Pandora,
        Level: 1,
        EnemyList: EnemyListMode.Never,
        Visibility: SpawnVisibility.InvisibleHelper,
        Placement: new Placement(position, rotation)));

    private void ShowTower(int tower)
    {
        var slot = state.TowerSlot(tower);
        world.Map.AddEffect(MapEffect.TowerShow, slot);
        world.Map.AddEffect(MapEffect.TowerBase, (byte)(slot - MapEffect.ParadiseFirstTower + MapEffect.ParadiseFirstTowerBase));
        towers[tower] = new MapEffectTower(world.Map, slot, state.TowerPosition(tower), TowerRadius, MapEffect.TowerOccupied[..2], MapEffect.DarklitTowerEmpty);
    }

    private void BattleTalk(uint line, uint speaker)
    {
        if (!Silent) FruBattleTalk.Say(world, line, speaker);
    }

    private void FaceTank(PartyRole role)
    {
        if (world.Party.Get(role) is not { } tank || !tank.IsAlive()) return;
        pandora?.Face(tank);
    }

    private void KeepFacingTank(PartyRole role) => pandora?.KeepFacing(world.Party.Get(role));

    private void ResolveTower(int tower)
    {
        towers[tower] = null;
        world.Map.AddEffect(MapEffect.TowerHide, state.TowerSlot(tower));
        var position = state.TowerPosition(tower);
        var soakers = world.Party.Find.InsideCircle(position, TowerRadius).Count;
        towerHelper?.SetPosition(new Placement(position, 0f).Face(Vector3.Zero));
        towerHelper?.Cast(soakers == 2 ? Actions.ParadiseTowerExplosion : Actions.ParadiseTowerFailure);
    }

    // The buster goes to whoever the tether holds: the nearest player for dark, the farthest for light.
    private void TetherWingBait(int wing)
    {
        wingTether?.Despawn();
        var cleaveTarget = world.Party.Get(wing == 0 ? PartyRole.MainTank : PartyRole.OffTank);
        wingTether = state.IsDark(wing)
            ? world.Tether(pandora, End.ClosestPlayer(cleaveTarget), TetherId.WingsDark)
            : world.Tether(pandora, End.FarthestPlayer(cleaveTarget), TetherId.WingsLight);
    }

    private void TargetWingBait()
    {
        if (wingTether?.B is { } bait) pandora?.SetTarget(bait, follow: false);
    }

    private void WingCleave(int wing) => pandora?.Cast(PracticeWingAction(state.IsDark(wing) ? FruActions.WingsCleaveDark : FruActions.WingsCleaveLight));

    private void WingBuster(int wing)
    {
        if (wingTether?.B is not { } bait) return;
        busterHelper?.Cast(PracticeWingAction(state.IsDark(wing) ? Actions.WingsBusterDark : Actions.WingsBusterLight), bait);
    }

    private EnemyAction PracticeWingAction(EnemyAction action)
    {
        if (!settingsWindow.Overrides.RequireInvulnerability) return action;
        return action with
        {
            Effects = [.. action.Effects, Resolve(ctx =>
            {
                foreach (var target in ctx.Hits.OfType<ISimPartyMember>().Where(m => m.Role.IsTank()))
                {
                    var tank = (SimCharacter)target;
                    if (ctx.IsKilled(tank)) continue;
                    if (!(ReferenceEquals(tank, ctx.Party.Player) && world.PracticeInvulnerability.Active)
                        && !new ushort[] { 82, 409, 810, 1836 }.Any(tank.HasStatus))
                        ctx.Kill(tank, "invulnerability required by tank practice setting");
                }
            })],
        };
    }

    private void AimLines(int round)
    {
        if (pandora is not { } boss) return;
        var nearest = world.Party.ActiveMembers().OrderBy(m => Vector3.DistanceSquared(m.Position, boss.Position)).ToList();
        if (nearest.Count == 0) return;
        var right = new Vector3(MathF.Cos(boss.Rotation), 0f, -MathF.Sin(boss.Rotation));
        var light = nearest.FirstOrDefault(m => Vector3.Dot(m.Position - boss.Position, right) > 0f) ?? nearest[0];
        var dark = nearest.FirstOrDefault(m => Vector3.Dot(m.Position - boss.Position, right) <= 0f) ?? nearest[0];
        linesAimed[round] = true;
        TurnTo(lineHelpers[round, 0], light);
        TurnTo(lineHelpers[round, 1], dark);
    }

    private static void TurnTo(SimEnemy? helper, SimCharacter bait) => helper?.SetRotation(helper.Placement().Face(bait.Position).Rotation);

    private void CastLines(int round)
    {
        if (!linesAimed[round]) return;
        lineHelpers[round, 0]?.Cast(Actions.CruelPathOfLight);
        lineHelpers[round, 1]?.Cast(Actions.CruelPathOfDarkness);
    }

    // The echo repeats each line where it went, from the same helper, still turned to its bait.
    private void Echo(int round)
    {
        lineHelpers[round, 0]?.Cast(Actions.CruelPathOfLightEcho);
        lineHelpers[round, 1]?.Cast(Actions.CruelPathOfDarknessEcho);
    }
}
