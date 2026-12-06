using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative.KetudukeFlukeGale;

// From the pull to the first Fluke Gale's crystal lines. Tidal Roar's cast starts at 2 s.
public sealed class KetudukeFlukeGaleScenario : IScenario
{
    private const int HelperCount = 12;
    private const float CrystalLineReach = 38f;
    // Floating Fetters: the core's own movement lock, for the bound and the floating.
    private const ushort MovementLock = 2304;

    public string Name => "Spring Crystals to Fluke Gale";
    public IPhase Phase => AloaloZone.KetudukePhase;
    public bool SupportsSolo => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new KetudukeFlukeGaleAi()];
    public object SettingsOverrides => Overrides;
    public KetudukeFlukeGaleStateOverrides Overrides { get; } = new();
    public KetudukeFlukeGaleState? LastState { get; private set; }
    public bool Completed { get; private set; }

    private readonly List<SimEnemy> helpers = [];
    private readonly List<(SimEnemy Actor, SpringCrystal Crystal)> crystals = [];
    private SimWorld world = null!;
    private KetudukeFlukeGaleState state = null!;
    private SimEnemy ketuduke = null!;
    private int nextHelper;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new KetudukeFlukeGaleState(world.Rng, Overrides);
        LastState = state;
        helpers.Clear();
        crystals.Clear();
        nextHelper = 0;
        Completed = false;
        if (selectedAi is { } index && index >= 0 && index < AiStrats.Count)
            ((IScenarioAi<KetudukeFlukeGaleState>)AiStrats[index]).Run(state, world);

        world.Events.Add(0f, Spawn);
        world.Events.Add(2.00f, () => ketuduke.Cast(KetudukeActions.TidalRoar));
        world.Events.Add(7.94f, () => world.Map.AddEffect(MapEffect.KetudukeArena, MapEffect.KetudukeArenaSlot));
        world.Events.Add(7.98f, () => Helper(Vector2.Zero).Cast(KetudukeActions.TidalRoarHit));
        world.Events.Add(16.46f, () => ketuduke.Cast(KetudukeActions.SpringCrystals));
        world.Events.Add(16.55f, SpawnCrystals);
        world.Events.Add(19.62f, () => crystals.ForEach(c => c.Actor.Cast(KetudukeActions.CrystalAppear)));
        world.Events.Add(21.58f, () =>
        {
            ketuduke.Cast(KetudukeActions.BubbleNet);
            Helper(Vector2.Zero).Cast(KetudukeActions.BubbleNetHit);
        });
        world.Events.Add(27.05f, WeaveBubblesAndFetters);
        world.Events.Add(28.74f, () => ketuduke.Cast(state.SpreadFirst ? KetudukeActions.Hydrobullet : KetudukeActions.Hydrofall));
        world.Events.Add(33.51f, MarkHydroTargets);
        world.Events.Add(38.89f, () => ketuduke.Cast(KetudukeActions.FlukeGale));
        world.Events.Add(43.99f, CastGales);
        world.Events.Add(51.05f, FloatAndBind);
        world.Events.Add(55.95f, () => crystals.ForEach(c => c.Actor.RemoveStatus(StatusId.CrystalBubble)));
        world.Events.Add(56.03f, FireCrystals);
        world.Events.Add(57.15f, ResolveHydro);
        world.Events.Add(57.27f, Release);
        world.Events.Add(60f, () =>
        {
            Completed = world.Party.ActiveMembers().All(m => m.IsAlive());
            DiagnosticLog.Info($"[KetudukeFlukeGale] End completed={Completed}");
        });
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

    private void SpawnCrystals()
    {
        foreach (var crystal in state.Crystals)
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.SpringCrystalRect, BNpcNameId.SpringCrystalRect, Level,
                    EnemyList: EnemyListMode.Never, Placement: new Placement(new Vector3(crystal.Tile.X, 0f, crystal.Tile.Y), crystal.Facing))) is { } actor)
                crystals.Add((actor, crystal));
    }

    private void WeaveBubblesAndFetters()
    {
        foreach (var role in state.Bubbles) world.Party.Get(role)?.AddStatus(StatusId.BubbleWeave, 24f);
        foreach (var role in state.Fetters) world.Party.Get(role)?.AddStatus(StatusId.FoamyFetters, 24f);
        foreach (var (actor, _) in crystals) actor.AddStatus(StatusId.CrystalBubble, 0f, 200, overrideStacks: true);
    }

    private void MarkHydroTargets()
    {
        if (state.SpreadFirst)
            foreach (var member in world.Party.ActiveMembers()) member.AddStatus(StatusId.HydrobulletTarget, 24f);
        else
            foreach (var role in state.StackTargets) world.Party.Get(role)?.AddStatus(StatusId.HydrofallTarget, 24f);
    }

    private void CastGales()
    {
        foreach (var (gales, lockon, actionId) in new[]
                 {
                     (KetudukeArena.FirstGales, LockonId.GaleFirst, ActionId.FlukeGaleFirst),
                     (KetudukeArena.SecondGales, LockonId.GaleSecond, ActionId.FlukeGaleSecond),
                 })
            foreach (var gale in gales)
            {
                var caster = Helper(gale.Origin, gale.Facing);
                caster.AttachLockonVfx(lockon, 8f, persistent: false);
                caster.Cast(KetudukeActions.FlukeGaleSquare(actionId, _ => Blow(gale)));
            }
    }

    // Everything floating in the square goes 20 y along the gale; the bound stay put.
    private void Blow(Gale gale)
    {
        var heading = gale.Facing;
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive() && m.HasStatus(StatusId.BubbleNet)))
            if (gale.Contains(new Vector2(member.Position.X, member.Position.Z)))
                member.Push(heading, Gale.Push, 0.5f);
        for (var i = 0; i < crystals.Count; i++)
        {
            var (actor, crystal) = crystals[i];
            if (!actor.HasStatus(StatusId.CrystalBubble) || !gale.Contains(crystal.Tile)) continue;
            var moved = crystal with { Tile = crystal.Tile + gale.Forward * Gale.Push };
            actor.MoveTo(new Vector3(moved.Tile.X, 0f, moved.Tile.Y), 40f, crystal.Facing);
            crystals[i] = (actor, moved);
        }
    }

    private void FloatAndBind()
    {
        foreach (var member in world.Party.ActiveMembers())
        {
            if (member.HasStatus(StatusId.BubbleWeave))
            {
                member.RemoveStatus(StatusId.BubbleWeave);
                member.AddStatus(StatusId.BubbleNet, 6.22f);
                member.AddStatus(MovementLock, 6.22f, hidden: true);
            }
            if (member.HasStatus(StatusId.FoamyFetters))
            {
                member.RemoveStatus(StatusId.FoamyFetters);
                member.AddStatus(StatusId.Bind, 6.22f);
                member.AddStatus(MovementLock, 6.22f, hidden: true);
            }
        }
    }

    // Each crystal fires from beyond the arena edge behind it, the whole length of its row or column.
    private void FireCrystals()
    {
        foreach (var (_, crystal) in crystals)
        {
            var forward = new Vector2(System.MathF.Sin(crystal.Facing), System.MathF.Cos(crystal.Facing));
            Helper(crystal.Tile - forward * CrystalLineReach, crystal.Facing).Cast(KetudukeActions.Saturate);
        }
    }

    private void ResolveHydro()
    {
        var status = state.SpreadFirst ? StatusId.HydrobulletTarget : StatusId.HydrofallTarget;
        var action = state.SpreadFirst ? KetudukeActions.HydrobulletHit : KetudukeActions.HydrofallHit;
        foreach (var member in world.Party.ActiveMembers().Where(m => m.HasStatus(status)).ToList())
        {
            member.RemoveStatus(status);
            if (member.IsAlive()) Helper(new Vector2(member.Position.X, member.Position.Z)).Cast(action, member);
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
