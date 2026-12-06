using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative.KetudukeBlowingBubbles;

// Hydrobullet and Hydrofall through Blowing Bubbles and both Hydrobombs. Hydrobullet's cast starts at 2 s.
public sealed class KetudukeBlowingBubblesScenario : IScenario
{
    private const int HelperCount = 16;
    private const float BubbleRun = 39.2f;
    // UNVERIFIED: what a bubble does to whoever it touches; BossMod reads its Fetters as a bind.
    private const float BubbleBindSeconds = 5f;
    private const ushort MovementLock = 2304;

    public string Name => "Blowing Bubbles and Hydrobomb";
    public IPhase Phase => AloaloZone.KetudukePhase;
    public bool SupportsSolo => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new KetudukeBlowingBubblesAi()];
    public object SettingsOverrides => Overrides;
    public KetudukeBlowingBubblesStateOverrides Overrides { get; } = new();
    public KetudukeBlowingBubblesState? LastState { get; private set; }

    private readonly List<SimEnemy> helpers = [];
    private readonly List<SimEnemy> bubbles = [];
    private SimWorld world = null!;
    private KetudukeBlowingBubblesState state = null!;
    private SimEnemy ketuduke = null!;
    private int nextHelper;
    private bool bubblesRolling;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new KetudukeBlowingBubblesState(world.Rng, Overrides);
        LastState = state;
        helpers.Clear();
        bubbles.Clear();
        nextHelper = 0;
        bubblesRolling = false;
        if (selectedAi is { } index && index >= 0 && index < AiStrats.Count)
            ((IScenarioAi<KetudukeBlowingBubblesState>)AiStrats[index]).Run(state, world);

        world.Events.Add(0f, Spawn);
        world.Events.Add(2.00f, () => ketuduke.Cast(KetudukeActions.Hydrobullet));
        world.Events.Add(6.77f, () => world.Party.ActiveMembers().ToList().ForEach(m => m.AddStatus(StatusId.HydrobulletTarget, 22f)));
        world.Events.Add(9.08f, () => ketuduke.Cast(KetudukeActions.HydrofallSecond));
        world.Events.Add(9.88f, () => state.StackTargets.ToList().ForEach(r => world.Party.Get(r)?.AddStatus(StatusId.HydrofallTarget, 25f)));
        world.Events.Add(12.20f, () => ketuduke.Cast(KetudukeActions.BlowingBubbles));
        world.Events.Add(20.54f, SpawnBubbles);
        world.Events.Add(21.35f, () => ketuduke.Cast(KetudukeActions.Hydrobomb));
        world.Events.Add(23.53f, RollBubbles);
        world.Events.Add(24.65f, DropPuddles);
        world.Events.Add(26.66f, DropPuddles);
        world.Events.Add(28.44f, () => Resolve(StatusId.HydrobulletTarget, KetudukeActions.HydrobulletHit));
        world.Events.Add(28.66f, DropPuddles);
        world.Events.Add(29.51f, () => ketuduke.Cast(KetudukeActions.Hydrobomb));
        world.Events.Add(32.81f, DropPuddles);
        world.Events.Add(34.51f, () => Resolve(StatusId.HydrofallTarget, KetudukeActions.HydrofallHit));
        world.Events.Add(34.82f, DropPuddles);
        world.Events.Add(36.50f, () => { bubblesRolling = false; bubbles.ForEach(b => b.Despawn()); bubbles.Clear(); });
        world.Events.Add(36.83f, DropPuddles);
        world.Events.Add(40.5f, () => DiagnosticLog.Info("[KetudukeBlowingBubbles] End"));
    }

    public void Tick(float delta, float elapsed)
    {
        if (!bubblesRolling) return;
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive() && !m.HasStatus(StatusId.Bind)).ToList())
        {
            var at = new Vector2(member.Position.X, member.Position.Z);
            if (!bubbles.Any(b => Vector2.Distance(at, new Vector2(b.Position.X, b.Position.Z)) < KetudukeBlowingBubblesState.BubbleTouch)) continue;
            member.AddStatus(StatusId.Bind, BubbleBindSeconds);
            member.AddStatus(MovementLock, BubbleBindSeconds, hidden: true);
            world.Announce($"{((ISimPartyMember)member).Role} was caught by an airy bubble");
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

    private SimEnemy Helper(Vector2 at)
    {
        var helper = helpers[nextHelper++ % helpers.Count];
        helper.SetPosition(new Placement(new Vector3(at.X, 0f, at.Y), 0f));
        return helper;
    }

    private void SpawnBubbles()
    {
        foreach (var bubble in KetudukeBlowingBubblesState.Bubbles)
            if (world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.AiryBubble, BNpcNameId.AiryBubble, Level, EnemyList: EnemyListMode.Never,
                    Placement: new Placement(new Vector3(bubble.Start.X, 0f, bubble.Start.Y), bubble.Facing))) is { } actor)
                bubbles.Add(actor);
    }

    private void RollBubbles()
    {
        bubblesRolling = true;
        for (var i = 0; i < bubbles.Count; i++)
        {
            var bubble = KetudukeBlowingBubblesState.Bubbles[i];
            var end = bubble.Start + bubble.Forward * BubbleRun;
            bubbles[i].MoveTo(new Vector3(end.X, 0f, end.Y), KetudukeBlowingBubblesState.BubbleSpeed, bubble.Facing);
        }
    }

    // A puddle drops under every living player; it bursts 3 s later.
    private void DropPuddles()
    {
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive()).ToList())
            Helper(new Vector2(member.Position.X, member.Position.Z)).Cast(KetudukeActions.HydrobombPuddle);
    }

    private void Resolve(ushort status, Core.EnemyActions.EnemyAction action)
    {
        foreach (var member in world.Party.ActiveMembers().Where(m => m.HasStatus(status)).ToList())
        {
            member.RemoveStatus(status);
            if (member.IsAlive()) Helper(new Vector2(member.Position.X, member.Position.Z)).Cast(action, member);
        }
    }
}
