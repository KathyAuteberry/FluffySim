using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative.LalaArcaneBlight;

// The pull through the first Angular Addition and Arcane Blight. Inferno Theorem's cast starts at 2 s.
public sealed class LalaArcaneBlightScenario : IScenario
{
    public string Name => "Angular Addition and Arcane Blight";
    public IPhase Phase => AloaloZone.LalaPhase;
    public bool SupportsSolo => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new LalaArcaneBlightAi()];
    public object SettingsOverrides => Overrides;
    public LalaArcaneBlightStateOverrides Overrides { get; } = new();
    public LalaArcaneBlightState? LastState { get; private set; }

    private SimWorld world = null!;
    private LalaArcaneBlightState state = null!;
    private SimEnemy lala = null!;
    private SimEnemy helper = null!;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = new LalaArcaneBlightState(world.Rng, Overrides);
        LastState = state;
        if (selectedAi is { } index && index >= 0 && index < AiStrats.Count)
            ((IScenarioAi<LalaArcaneBlightState>)AiStrats[index]).Run(state, world);

        world.Events.Add(0f, Spawn);
        world.Events.Add(2.00f, () => lala.Cast(LalaActions.InfernoTheorem));
        world.Events.Add(7.90f, () => world.Map.AddEffect(MapEffect.KetudukeArena, MapEffect.LalaArenaSlot));
        world.Events.Add(11.30f, () => lala.Cast(LalaActions.AngularAddition(state.Multiplier)));
        world.Events.Add(15.60f, () => lala.AddStatus(state.Multiplier == 3 ? StatusId.LalaTimesThree : StatusId.LalaTimesFive));
        world.Events.Add(16.40f, () =>
        {
            lala.AttachLockonVfx(state.Clockwise ? LockonId.LalaClockwise : LockonId.LalaCounterClockwise, 6f, persistent: false);
            lala.Cast(LalaActions.ArcaneBlight(state.Side));
            helper.SetPosition(new Placement(Vector3.Zero, state.ConeFacing));
            helper.Cast(LalaActions.ArcaneBlightCone);
        });
        world.Events.Add(24f, () => DiagnosticLog.Info("[LalaArcaneBlight] End"));
    }

    private void Spawn()
    {
        lala = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.Lala, BNpcNameId.Lala, Level, Appearance: Looks.Lala, Targetable: true,
            EnemyList: EnemyListMode.Always, Placement: new Placement(Vector3.Zero, LalaArcaneBlightState.LalaFacing)))!;
        helper = world.SpawnEnemy(new EnemySpawnConfig(BNpcBaseId.Helper, BNpcNameId.Lala, Level, EnemyList: EnemyListMode.Never,
            Visibility: SpawnVisibility.InvisibleHelper, Placement: new Placement(Vector3.Zero, 0f)))!;
    }
}
