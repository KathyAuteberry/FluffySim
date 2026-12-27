using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.AloaloNative.KetudukeFlukeGale;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative.KetudukeRoar;

// Hydrobullet through Roar, Bubble Net and Hundred Lashings. Hydrobullet's cast starts at 2 s.
public sealed class KetudukeRoarScenario : IScenario
{
    private const int HelperCount = 12;
    private const float CrystalLineReach = 38f;
    private const ushort MovementLock = 2304;
    private const float LiftedSeconds = 6f;

    public string Name => "Roar and Hundred Lashings";
    public IPhase Phase => AloaloZone.KetudukePhase;
    public bool SupportsSolo => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new KetudukeRoarAi()];
    public object SettingsOverrides => Overrides;
    public KetudukeRoarStateOverrides Overrides { get; } = new();
    public KetudukeRoarState? LastState { get; private set; }

    private readonly List<SimEnemy> helpers = [];
    private readonly List<SimEnemy> zaratans = [];
    private readonly List<SimEnemy> crystals = [];
    private SimWorld world = null!;
    private KetudukeRoarState state = null!;
    private SimEnemy ketuduke = null!;
    private int nextHelper;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new KetudukeRoarState(world.Rng, Overrides);
        LastState = state;
        helpers.Clear();
        zaratans.Clear();
        crystals.Clear();
        nextHelper = 0;
        if (selectedAi is { } index && index >= 0 && index < AiStrats.Count)
            ((IScenarioAi<KetudukeRoarState>)AiStrats[index]).Run(state, world);

        world.Events.Add(0f, Spawn);
        world.Events.Add(2.00f, () => ketuduke.Cast(KetudukeActions.Hydrobullet));
        world.Events.Add(6.77f, () => world.Party.ActiveMembers().ToList().ForEach(m => m.AddStatus(StatusId.HydrobulletTarget, 33f)));
        world.Events.Add(9.12f, () => ketuduke.Cast(KetudukeActions.Roar));
        world.Events.Add(13.40f, SpawnZaratans);
        world.Events.Add(14.78f, () => ketuduke.Cast(KetudukeActions.SpringCrystals));
        world.Events.Add(15.00f, SpawnCrystals);
        world.Events.Add(17.94f, () => crystals.ForEach(c => c.Cast(KetudukeActions.CrystalAppear)));
        world.Events.Add(22.92f, () =>
        {
            ketuduke.Cast(KetudukeActions.BubbleNetSecond);
            Helper(Vector2.Zero).Cast(KetudukeActions.BubbleNetSecondHit);
        });
        world.Events.Add(28.39f, WeaveBubblesAndFetters);
        world.Events.Add(39.10f, FireCrystals);
        world.Events.Add(39.41f, ResolveSpreads);
        world.Events.Add(41.14f, () =>
        {
            ketuduke.Cast(KetudukeActions.Updraft);
            Helper(Vector2.Zero).Cast(KetudukeActions.UpdraftHit);
        });
        world.Events.Add(42.39f, LiftAndBind);
        world.Events.Add(44.69f, Lash);
        world.Events.Add(48.40f, Release);
        world.Events.Add(50f, () => DiagnosticLog.Info("[KetudukeRoar] End"));
    }

    private void Spawn()
    {
        ketuduke = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.Ketuduke, BNpcNameId.Ketuduke, Level, Targetable: true,
            EnemyList: EnemyListMode.Always, Placement: new Placement(Vector3.Zero, float.Pi)))!;
        for (var i = 0; i < HelperCount; i++)
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.Helper, BNpcNameId.Ketuduke, Level, EnemyList: EnemyListMode.Never,
                    Visibility: SpawnVisibility.InvisibleHelper, Placement: new Placement(new Vector3(0f, 0f, -10f), 0f))) is { } helper)
                helpers.Add(helper);
    }

    private SimEnemy Helper(Vector2 at, float facing = 0f)
    {
        var helper = helpers[nextHelper++ % helpers.Count];
        helper.SetPosition(new Placement(new Vector3(at.X, 0f, at.Y), facing));
        return helper;
    }

    private void SpawnZaratans()
    {
        foreach (var at in KetudukeRoarState.Zaratans)
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.Zaratan, BNpcNameId.Zaratan, Level, Targetable: true, EnemyList: EnemyListMode.Always,
                    Placement: new Placement(new Vector3(at.X, 0f, at.Y), System.MathF.Atan2(at.X, at.Y)))) is { } zaratan)
                zaratans.Add(zaratan);
    }

    private void SpawnCrystals()
    {
        foreach (var crystal in state.Crystals)
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.SpringCrystalRect, BNpcNameId.SpringCrystalRect, Level,
                    EnemyList: EnemyListMode.Never, Placement: new Placement(new Vector3(crystal.Tile.X, 0f, crystal.Tile.Y), crystal.Facing))) is { } actor)
                crystals.Add(actor);
    }

    private void WeaveBubblesAndFetters()
    {
        foreach (var role in state.Bubbles) world.Party.Get(role)?.AddStatus(StatusId.BubbleWeave, 14f);
        foreach (var role in state.Fetters) world.Party.Get(role)?.AddStatus(StatusId.FoamyFetters, 14f);
        foreach (var i in state.BubbledZaratans) zaratans[i].AddStatus(StatusId.CrystalBubble, statusParam: 200);
    }

    private void FireCrystals()
    {
        foreach (var crystal in state.Crystals)
        {
            var forward = new Vector2(System.MathF.Sin(crystal.Facing), System.MathF.Cos(crystal.Facing));
            Helper(crystal.Tile - forward * CrystalLineReach, crystal.Facing).Cast(KetudukeActions.Saturate);
        }
    }

    private void ResolveSpreads()
    {
        foreach (var member in world.Party.ActiveMembers().Where(m => m.HasStatus(StatusId.HydrobulletTarget)).ToList())
        {
            member.RemoveStatus(StatusId.HydrobulletTarget);
            if (member.IsAlive()) Helper(new Vector2(member.Position.X, member.Position.Z)).Cast(KetudukeActions.HydrobulletHit, member);
        }
    }

    // By role: the debuffs run out at this very moment, so some frame rates have already ended them.
    private void LiftAndBind()
    {
        foreach (var role in state.Bubbles) Hold(role, StatusId.BubbleWeave, StatusId.BubbleNet);
        foreach (var role in state.Fetters) Hold(role, StatusId.FoamyFetters, StatusId.Bind);
    }

    private void Hold(PartyRole role, ushort from, ushort to)
    {
        if (world.Party.Get(role) is not { } member || !member.IsAlive()) return;
        member.RemoveStatus(from);
        member.AddStatus(to, LiftedSeconds);
        member.AddHiddenStatus(MovementLock, LiftedSeconds);
    }

    // Each zaratan turns to the player closest to it; a bubbled one is lifted and a helper cleaves for it.
    private void Lash()
    {
        for (var i = 0; i < zaratans.Count; i++)
        {
            var zaratan = zaratans[i];
            var closest = world.Party.ActiveMembers().Where(m => m.IsAlive())
                .OrderBy(m => Vector3.DistanceSquared(m.Position, zaratan.Position)).FirstOrDefault();
            if (closest is null) continue;
            if (state.BubbledZaratans.Contains(i))
            {
                zaratan.Cast(KetudukeActions.HundredLashingsLifted);
                Helper(new Vector2(zaratan.Position.X, zaratan.Position.Z)).Cast(KetudukeActions.HundredLashings(ActionId.HundredLashingsLiftedHit), closest);
            }
            else zaratan.Cast(KetudukeActions.HundredLashings(ActionId.HundredLashings), closest);
        }
    }

    private void Release()
    {
        foreach (var member in world.Party.ActiveMembers())
        {
            member.RemoveStatus(StatusId.BubbleNet);
            member.RemoveStatus(StatusId.Bind);
            member.RemoveStatus(MovementLock);
        }
    }
}
