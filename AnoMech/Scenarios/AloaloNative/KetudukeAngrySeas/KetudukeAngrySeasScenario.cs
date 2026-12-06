using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative.KetudukeAngrySeas;

// Hydrobullet and Hydrofall through Angry Seas. Hydrobullet's cast starts at 2 s.
public sealed class KetudukeAngrySeasScenario : IScenario
{
    private const int HelperCount = 10;
    private static readonly Vector2 AngrySeasOrigin = new(0f, -23f);

    public string Name => "Angry Seas";
    public IPhase Phase => AloaloZone.KetudukePhase;
    public bool SupportsSolo => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new KetudukeAngrySeasAi()];
    public KetudukeAngrySeasState? LastState { get; private set; }

    private readonly List<SimEnemy> helpers = [];
    private SimWorld world = null!;
    private KetudukeAngrySeasState state = null!;
    private SimEnemy ketuduke = null!;
    private int nextHelper;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new KetudukeAngrySeasState(world.Rng);
        LastState = state;
        helpers.Clear();
        nextHelper = 0;
        if (selectedAi is { } index && index >= 0 && index < AiStrats.Count)
            ((IScenarioAi<KetudukeAngrySeasState>)AiStrats[index]).Run(state, world);

        world.Events.Add(0f, Spawn);
        world.Events.Add(2.00f, () => ketuduke.Cast(KetudukeActions.Hydrobullet));
        world.Events.Add(6.75f, () => world.Party.ActiveMembers().ToList().ForEach(m => m.AddStatus(StatusId.HydrobulletTarget, 12f)));
        world.Events.Add(9.07f, () => ketuduke.Cast(KetudukeActions.HydrofallSecond));
        world.Events.Add(9.86f, () => state.StackTargets.ToList().ForEach(r => world.Party.Get(r)?.AddStatus(StatusId.HydrofallTarget, 14f)));
        world.Events.Add(12.18f, () =>
        {
            ketuduke.Cast(KetudukeActions.AngrySeas);
            Helper(AngrySeasOrigin).Cast(KetudukeActions.AngrySeasHit(PushToTheSides));
        });
        world.Events.Add(17.74f, () => world.Map.AddEffect(MapEffect.KetudukeArenaAngrySeas, MapEffect.KetudukeArenaSlot));
        world.Events.Add(18.45f, () => Resolve(StatusId.HydrobulletTarget, KetudukeActions.HydrobulletHit));
        world.Events.Add(23.49f, () => Resolve(StatusId.HydrofallTarget, KetudukeActions.HydrofallHit));
        world.Events.Add(26f, () => DiagnosticLog.Info("[KetudukeAngrySeas] End"));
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

    private void PushToTheSides(EnemyActionContext ctx)
    {
        foreach (var hit in ctx.Hits.Where(h => h.IsAlive() && !Core.UserActions.KnockbackImmunity.Has(h)))
            hit.Push(hit.Position.X >= 0f ? System.MathF.PI / 2f : -System.MathF.PI / 2f, KetudukeAngrySeasState.Push, 0.4f);
    }

    private void Resolve(ushort status, EnemyAction action)
    {
        foreach (var member in world.Party.ActiveMembers().Where(m => m.HasStatus(status)).ToList())
        {
            member.RemoveStatus(status);
            if (member.IsAlive()) Helper(new Vector2(member.Position.X, member.Position.Z)).Cast(action, member);
        }
    }
}
