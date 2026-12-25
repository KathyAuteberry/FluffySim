using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.DmuNative.Celestriad;
using AnoMech.Scenarios.DmuNative.Exaflares;
using AnoMech.Scenarios.DmuNative.Flood;
using AnoMech.Scenarios.DmuNative.ForsakenNull;
using AnoMech.Scenarios.DmuNative.Orchestra;
using AnoMech.Scenarios.DmuNative.UltimaRepeater;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.DmuNative.GodKefka;

// Dancing Mad P5 from the first Ultima Repeater to Forsaken Null, each mechanic's own scenario
// started where the 2026-11-29 retail clear has it.
public sealed class DmuGodKefkaScenario : IScenario
{
    public string Name => "Full Phase";
    public IPhase Phase => DmuZone.P5;
    public float BgmSecondsAtStart => 21.4f;
    public bool SupportsSolo => true;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new DmuGodKefkaAi()];

    // A stage's last hits can land after the next one starts.
    private const float StageLinger = 4f;

    private SimWorld world = null!;
    private SimEnemy? kefka;
    private IScenario? stage;
    private float stageStarted;
    private HashSet<ISimObject> retained = [];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        stage = null;
        retained.Clear();
        world.Events.Add(0f, () =>
        {
            kefka = world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: BNpcBaseId.KefkaP5, NameId: BNpcNameId.Kefka, Level: 100, Targetable: true,
                EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible,
                LayoutId: BNpcLayoutId.KefkaP5, Placement: new Placement(Vector3.Zero, MathF.PI)));
            Begin(new DmuUltimaRepeaterScenario { SharedKefka = kefka, Volleys = 3 }, selectedAi);
        });
        world.Events.Add(17.52f, () => Begin(new DmuFloodScenario { SharedKefka = kefka }, selectedAi));
        world.Events.Add(29.74f, () => Begin(new DmuOrchestraScenario { SharedKefka = kefka, Second = false }, selectedAi));
        world.Events.Add(52.52f, () => Begin(new DmuCelestriadScenario { SharedKefka = kefka }, selectedAi));
        world.Events.Add(81.98f, () => Begin(new DmuUltimaRepeaterScenario { SharedKefka = kefka, Volleys = 2 }, selectedAi));
        world.Events.Add(95.52f, () => Begin(new DmuExaflaresScenario { SharedKefka = kefka, HoldPositionsUntil = 1.7f }, selectedAi));
        world.Events.Add(121.86f, () => Begin(new DmuOrchestraScenario { SharedKefka = kefka, Second = true }, selectedAi));
        world.Events.Add(146.60f, () => Begin(new DmuForsakenNullScenario { SharedKefka = kefka }, selectedAi));
    }

    public void Tick(float delta, float elapsed) => stage?.Tick(delta, elapsed - stageStarted);

    private void Begin(IScenario next, int? selectedAi)
    {
        ClearStage();
        kefka?.KeepFacing(null);
        kefka?.SetPosition(new Placement(Vector3.Zero, MathF.PI));
        retained = world.Children.ToHashSet();
        stage = next;
        stageStarted = world.Events.Elapsed;
        next.Run(world, selectedAi);
    }

    private void ClearStage()
    {
        if (stage is null) return;
        var children = world.Children.Where(child => !retained.Contains(child) && !ReferenceEquals(child, kefka)).ToArray();
        world.Events.Add(StageLinger, () =>
        {
            foreach (var child in children) child.Despawn();
        });
        stage = null;
    }
}
