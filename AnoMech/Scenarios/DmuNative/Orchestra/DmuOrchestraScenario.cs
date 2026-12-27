using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.DmuNative.Orchestra;

// Dancing Mad P5 "Maddening Orchestra": Flare on each tank with Holy on three others, Chaotic Flare
// shared by the tanks with Holy on the other three, then Chaotic Holy on the enmity-1 tank and Flare
// Diffusion on the other; then Fell Forces.
public sealed class DmuOrchestraScenario : IScenario
{
    public string Name => "Maddening Orchestra";
    public IPhase Phase => DmuZone.P5;
    public float BgmSecondsAtStart => 143.22f;
    public bool SupportsSolo => true;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new DmuOrchestraAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly DmuOrchestraSettingsWindow settingsWindow = new();

    public const float CastAt = 2f;
    public const float FirstWave = CastAt + 5.89f;
    private const float TankTellAt = FirstWave + 0.56f;
    private const float TankTellSeconds = 6f;
    public const float SecondCast = CastAt + 8.17f;
    public const float SecondWave = CastAt + 9.06f;
    public const float FinalWave = CastAt + 12.55f;
    public const float FirstTell = CastAt + 16.39f;

    public bool? Second { get; init; }
    public SimEnemy? SharedKefka { get; init; }

    public void Run(SimWorld world, int? selectedAi)
    {
        var state = new DmuOrchestraState(world.Rng, Second ?? settingsWindow.Overrides.Second);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<DmuOrchestraState>)AiStrats[idx]).Run(state, world);

        var party = world.Party;
        var kefka = SharedKefka ?? world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KefkaP5, NameId: BNpcNameId.Kefka, Level: 100, Targetable: true,
            EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible,
            LayoutId: BNpcLayoutId.KefkaP5, Placement: new Placement(Vector3.Zero, MathF.PI)));
        var helpers = new SimEnemy?[5];
        for (var i = 0; i < helpers.Length; i++) helpers[i] = DmuFellForces.SpawnHelper(world);

        world.Events.Add(CastAt, () => kefka?.Cast(DmuP5Actions.MaddeningOrchestra));
        world.Events.Add(FirstWave, () =>
        {
            helpers[0]?.Cast(DmuP5Actions.Flare, party.Get(state.InvulnTank));
            helpers[4]?.Cast(DmuP5Actions.Flare, party.Get(state.DiffusionTank));
            for (var i = 0; i < 3; i++) helpers[i + 1]?.Cast(DmuP5Actions.Holy, party.Get(state.FirstHolies[i]));
        });
        world.Events.Add(TankTellAt, () =>
        {
            party.Get(state.DiffusionTank)?.AddStatus(DmuP5Actions.Status.FlareDiffusionNext, TankTellSeconds);
            party.Get(state.InvulnTank)?.AddStatus(DmuP5Actions.Status.ChaoticHolyNext, TankTellSeconds);
        });
        world.Events.Add(SecondCast, () => kefka?.Cast(DmuP5Actions.MaddeningOrchestraSecond));
        world.Events.Add(SecondWave, () =>
        {
            helpers[0]?.Cast(DmuP5Actions.ChaoticFlare, party.Get(state.InvulnTank));
            for (var i = 0; i < 3; i++) helpers[i + 1]?.Cast(DmuP5Actions.Holy, party.Get(state.SecondHolies[i]));
        });
        world.Events.Add(FinalWave, () =>
        {
            helpers[0]?.Cast(DmuP5Actions.ChaoticHoly, party.Get(state.InvulnTank));
            helpers[1]?.Cast(DmuP5Actions.FlareDiffusion, party.Get(state.DiffusionTank));
        });
        DmuFellForces.Schedule(world, kefka, helpers, FirstTell, state.Volleys);
    }
}
