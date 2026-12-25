using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.DmuNative.UltimaRepeater;

// Dancing Mad P5 "Ultima Repeater": four raidwides, then Fell Forces on one tank, one healer and
// one DPS per volley. Timed to the 2026-11-29 retail clear.
public sealed class DmuUltimaRepeaterScenario : IScenario
{
    public string Name => "Ultima Repeater";
    public IPhase Phase => DmuZone.P5;
    public float BgmSecondsAtStart => 21.4f;
    public bool SupportsSolo => true;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new DmuUltimaRepeaterAi()];

    public const float CastAt = 2f;
    private static readonly float[] HitsAfterCast = [5.09f, 5.81f, 6.48f, 7.19f];
    public const float FirstTellAfterCast = 9.15f;

    // Three volleys open P5; the second Ultima Repeater has two before Stray Apocalypse.
    public int Volleys { get; init; } = 3;
    public SimEnemy? SharedKefka { get; init; }

    public void Run(SimWorld world, int? selectedAi)
    {
        var state = new DmuUltimaRepeaterState(world.Rng, Volleys);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<DmuUltimaRepeaterState>)AiStrats[idx]).Run(state, world);

        var kefka = SharedKefka ?? world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KefkaP5, NameId: BNpcNameId.Kefka, Level: 100, Targetable: true,
            EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible,
            LayoutId: BNpcLayoutId.KefkaP5, Placement: new Placement(Vector3.Zero, MathF.PI)));
        SimEnemy?[] helpers = [DmuFellForces.SpawnHelper(world), DmuFellForces.SpawnHelper(world), DmuFellForces.SpawnHelper(world)];

        world.Events.Add(CastAt, () => kefka?.Cast(DmuP5Actions.UltimaRepeater));
        foreach (var hit in HitsAfterCast)
            world.Events.Add(CastAt + hit, () => kefka?.Cast(DmuP5Actions.UltimaRepeaterHit));
        DmuFellForces.Schedule(world, kefka, helpers, CastAt + FirstTellAfterCast, state.Volleys);
    }
}
