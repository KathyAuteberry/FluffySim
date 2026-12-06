using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative.KetudukeStrewnBubbles;

// Hydrofall through Strewn Bubbles and the Twintides. Hydrofall's cast starts at 2 s.
public sealed class KetudukeStrewnBubblesScenario : IScenario
{
    private const int HelperCount = 12;

    public string Name => "Strewn Bubbles and Twintides";
    public IPhase Phase => AloaloZone.KetudukePhase;
    public bool SupportsSolo => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new KetudukeStrewnBubblesAi()];
    public object SettingsOverrides => Overrides;
    public KetudukeStrewnBubblesStateOverrides Overrides { get; } = new();
    public KetudukeStrewnBubblesState? LastState { get; private set; }

    private readonly List<SimEnemy> helpers = [];
    private readonly List<SimEventObject> strewers = [];
    private SimWorld world = null!;
    private KetudukeStrewnBubblesState state = null!;
    private SimEnemy ketuduke = null!;
    private int nextHelper;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new KetudukeStrewnBubblesState(world.Rng, Overrides);
        LastState = state;
        helpers.Clear();
        strewers.Clear();
        nextHelper = 0;
        if (selectedAi is { } index && index >= 0 && index < AiStrats.Count)
            ((IScenarioAi<KetudukeStrewnBubblesState>)AiStrats[index]).Run(state, world);

        world.Events.Add(0f, Spawn);
        world.Events.Add(2.00f, () => ketuduke.Cast(KetudukeActions.Hydrofall));
        world.Events.Add(6.77f, () => state.StackTargets.ToList().ForEach(r => world.Party.Get(r)?.AddStatus(StatusId.HydrofallTarget, 20f)));
        world.Events.Add(9.14f, () => ketuduke.Cast(KetudukeActions.StrewnBubbles));
        world.Events.Add(11.32f, () => ShowStrewers(0));
        world.Events.Add(17.80f, () => ketuduke.Cast(state.CircleFirst ? KetudukeActions.RecedingTwintides : KetudukeActions.EncroachingTwintides));
        world.Events.Add(23.33f, () => { Shatter(0); ShowStrewers(1); });
        world.Events.Add(24.90f, () => ketuduke.Cast(state.CircleFirst ? KetudukeActions.FarTide : KetudukeActions.NearTide));
        world.Events.Add(26.36f, () => { Shatter(1); HideStrewers(); });
        world.Events.Add(26.41f, ResolveStacks);
        world.Events.Add(29f, () => DiagnosticLog.Info("[KetudukeStrewnBubbles] End"));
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

    // UNVERIFIED: how retail shows which lines fire next; here only the coming wave stands.
    private void ShowStrewers(int wave)
    {
        HideStrewers();
        foreach (var line in state.Wave(wave))
            if (world.SpawnEventObject(new EventObjectSpawnConfig
                {
                    EObjId = EObjId.BubbleStrewer,
                    Placement = new Placement(new Vector3(line.Origin.X, 0f, line.Origin.Y), line.Facing),
                }) is { } strewer)
                strewers.Add(strewer);
    }

    private void HideStrewers()
    {
        strewers.ForEach(s => s.Despawn());
        strewers.Clear();
    }

    private void Shatter(int wave)
    {
        foreach (var line in state.Wave(wave)) Helper(line.Origin, line.Facing).Cast(KetudukeActions.SphereShatter);
    }

    private void ResolveStacks()
    {
        foreach (var member in world.Party.ActiveMembers().Where(m => m.HasStatus(StatusId.HydrofallTarget)).ToList())
        {
            member.RemoveStatus(StatusId.HydrofallTarget);
            if (member.IsAlive()) Helper(new Vector2(member.Position.X, member.Position.Z)).Cast(KetudukeActions.HydrofallHit, member);
        }
    }
}
