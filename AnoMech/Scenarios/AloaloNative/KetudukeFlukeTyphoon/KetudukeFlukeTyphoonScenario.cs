using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative.KetudukeFlukeTyphoon;

// Spring Crystals through Fluke Typhoon and the towers. Spring Crystals' cast starts at 2 s.
public sealed class KetudukeFlukeTyphoonScenario : IScenario
{
    private const int HelperCount = 10;
    private const ushort MovementLock = 2304;
    private static readonly Vector2 TyphoonOrigin = new(-20f, 0f);

    public string Name => "Fluke Typhoon towers";
    public IPhase Phase => AloaloZone.KetudukePhase;
    public bool SupportsSolo => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new KetudukeFlukeTyphoonAi()];
    public KetudukeFlukeTyphoonState? LastState { get; private set; }

    private readonly List<SimEnemy> helpers = [];
    private readonly List<SimEnemy> crystals = [];
    private readonly List<SimEnemy> bubbles = [];
    private readonly Dictionary<SimCharacter, SimEnemy> riders = [];
    private SimWorld world = null!;
    private SimEnemy ketuduke = null!;
    private int nextHelper;
    private bool bubblesCatch;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        var state = new KetudukeFlukeTyphoonState(world.Rng);
        LastState = state;
        helpers.Clear();
        crystals.Clear();
        bubbles.Clear();
        riders.Clear();
        nextHelper = 0;
        bubblesCatch = false;
        if (selectedAi is { } index && index >= 0 && index < AiStrats.Count)
            ((IScenarioAi<KetudukeFlukeTyphoonState>)AiStrats[index]).Run(state, world);

        world.Events.Add(0f, Spawn);
        world.Events.Add(2.00f, () => ketuduke.Cast(KetudukeActions.SpringCrystals));
        world.Events.Add(2.05f, SpawnCrystals);
        world.Events.Add(4.98f, () => crystals.ForEach(c => c.Cast(KetudukeActions.CrystalSphereAppear)));
        world.Events.Add(7.12f, () =>
        {
            ketuduke.Cast(KetudukeActions.BubbleNet);
            Helper(Vector2.Zero).Cast(KetudukeActions.BubbleNetHit);
        });
        world.Events.Add(12.60f, () => KetudukeFlukeTyphoonState.BubbledCrystals.ToList().ForEach(i => crystals[i].AddStatus(StatusId.CrystalBubble, 0f, 200, overrideStacks: true)));
        world.Events.Add(12.87f, SpawnBubbles);
        world.Events.Add(14.20f, () => Slots(0x00020001, 1, 3, 4, 5));
        world.Events.Add(14.30f, () => ketuduke.Cast(KetudukeActions.FlukeTyphoon));
        world.Events.Add(18.38f, () => Helper(TyphoonOrigin, System.MathF.PI / 2f).Cast(KetudukeActions.FlukeTyphoonHit(_ => Blow())));
        world.Events.Add(20.21f, () => { Slots(0x00080004, 1, 3, 4, 5); Slots(0x00020001, 7, 9, 10, 11); });
        world.Events.Add(20.34f, () => Slots(0x00200010, 10));
        world.Events.Add(21.02f, () => Slots(0x00400001, 10));
        world.Events.Add(23.90f, Release);
        world.Events.Add(24.53f, () => Slots(0x00200010, 11));
        world.Events.Add(24.98f, BurstCrystals);
        world.Events.Add(26.04f, () => Slots(0x00200010, 7));
        world.Events.Add(26.84f, () => Slots(0x00200010, 10));
        world.Events.Add(27.11f, () => Slots(0x00200010, 9));
        world.Events.Add(28.22f, () => Slots(0x00080004, 7, 9, 10, 11));
        world.Events.Add(28.31f, BurstTowers);
        world.Events.Add(30.40f, () => Slots(0x00400001, 12));
        world.Events.Add(32f, () => DiagnosticLog.Info("[KetudukeFlukeTyphoon] End"));
    }

    public void Tick(float delta, float elapsed)
    {
        if (!bubblesCatch) return;
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive() && !riders.ContainsKey(m)).ToList())
        {
            var at = new Vector2(member.Position.X, member.Position.Z);
            if (bubbles.Where(b => !riders.ContainsValue(b)).FirstOrDefault(b => Vector2.Distance(at, new Vector2(b.Position.X, b.Position.Z)) < KetudukeFlukeTyphoonState.BubbleTouch) is not { } bubble) continue;
            riders[member] = bubble;
            bubble.Cast(KetudukeActions.Riptide, member);
            member.CarryTo(bubble.Position);
            member.AddStatus(StatusId.BubbleNet, 0f);
            member.AddStatus(MovementLock, 0f, hidden: true);
        }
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

    private void Slots(uint state, params byte[] slots)
    {
        foreach (var slot in slots) world.Map.AddEffect(state, slot);
    }

    private void SpawnCrystals()
    {
        foreach (var at in KetudukeFlukeTyphoonState.Crystals)
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.SpringCrystalSphere, BNpcNameId.SpringCrystalSphere, Level,
                    EnemyList: EnemyListMode.Never, Placement: new Placement(new Vector3(at.X, 0f, at.Y), 0f))) is { } actor)
                crystals.Add(actor);
    }

    private void SpawnBubbles()
    {
        foreach (var at in KetudukeFlukeTyphoonState.Bubbles)
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.TyphoonBubble, BNpcNameId.TyphoonBubble, Level, EnemyList: EnemyListMode.Never,
                    Placement: new Placement(new Vector3(at.X, 0f, at.Y), 0f))) is { } bubble)
                bubbles.Add(bubble);
        bubblesCatch = true;
    }

    private void Blow()
    {
        var east = new Vector3(KetudukeFlukeTyphoonState.Push, 0f, 0f);
        foreach (var crystal in crystals.Where(c => c.HasStatus(StatusId.CrystalBubble)))
            crystal.MoveTo(crystal.Position + east, 40f, 0f);
        foreach (var (rider, bubble) in riders)
        {
            if (rider.IsAlive()) rider.Push(System.MathF.PI / 2f, KetudukeFlukeTyphoonState.Push, 0.5f);
            bubble.MoveTo(bubble.Position + east, 40f, 0f);
        }
    }

    private void Release()
    {
        bubblesCatch = false;
        foreach (var (rider, bubble) in riders)
        {
            rider.RemoveStatus(StatusId.BubbleNet);
            rider.RemoveStatus(MovementLock);
            bubble.Despawn();
            bubbles.Remove(bubble);
        }
        riders.Clear();
        crystals.ForEach(c => c.RemoveStatus(StatusId.CrystalBubble));
    }

    private void BurstCrystals()
    {
        foreach (var crystal in crystals) crystal.Cast(KetudukeActions.SaturateSphere);
    }

    // A tower with nobody inside bursts across the whole arena.
    private void BurstTowers()
    {
        foreach (var tower in KetudukeFlukeTyphoonState.Towers)
        {
            var soaked = world.Party.ActiveMembers().Any(m => m.IsAlive()
                && Vector2.Distance(new Vector2(m.Position.X, m.Position.Z), tower) <= KetudukeFlukeTyphoonState.TowerRadius);
            Helper(tower).Cast(soaked ? KetudukeActions.Burst : KetudukeActions.BigBurst);
        }
    }
}
