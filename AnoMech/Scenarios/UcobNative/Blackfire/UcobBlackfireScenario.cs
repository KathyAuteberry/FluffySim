using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;
using static AnoMech.Scenarios.UcobNative.UcobTrio;
using Actions = AnoMech.Scenarios.UcobNative.UcobNativeActions;

namespace AnoMech.Scenarios.UcobNative.Blackfire;

public sealed class UcobBlackfireScenario : IScenario
{
    public static readonly float[] LiquidHellsAt = [CastAt + 8.36f, CastAt + 9.52f, CastAt + 10.68f, CastAt + 11.84f, CastAt + 13.01f];
    public const float DiveAt = CastAt + 8.40f;
    public const float BeamAt = CastAt + 11.40f;
    public const float TowersAt = CastAt + 14.39f;
    public const float StackIconsAt = CastAt + 15.28f;
    public static readonly float[] HypernovasAt = [CastAt + 18.55f, CastAt + 20.11f, CastAt + 21.68f, CastAt + 23.24f];
    public const float StackHitsAt = CastAt + 20.38f;
    public const float TowerRadius = 14f;

    public string Name => "Blackfire Trio";
    public IPhase Phase => UcobNativeZone.Bahamut;
    public float BgmSecondsAtStart => 71.75f;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UcobBlackfireAi()];
    public float LeadInSeconds => IScenario.OpeningLeadInSeconds;
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;

    private readonly UcobBlackfireSettingsWindow settings = new();
    private SimEnemy? bahamut;
    private UcobTrio? trio;

    public void RunLeadIn(SimWorld world) => bahamut = SpawnBahamut(world);

    public void Run(SimWorld world, int? selectedAi)
    {
        var state = new UcobBlackfireState(world.Rng, settings.Overrides);
        var run = trio = new UcobTrio(world, ActionId.BlackfireTrio, bahamut, 12);
        if (selectedAi is { } idx && idx < AiStrats.Count) ((IScenarioAi<UcobBlackfireState>)AiStrats[idx]).Run(state, world);

        run.AppearAt(BossesAppearAt, run.Bahamut, () => UcobNativeSpawn.FacingCentre(UcobNativeSpawn.Polar(state.BahamutBearing, 24f)));
        run.AppearAt(BossesAppearAt, run.Nael, () => UcobNativeSpawn.FacingCentre(UcobNativeSpawn.Polar(state.NaelBearing, 24f)));
        run.AppearAt(BossesAppearAt, run.Twintania, () => UcobNativeSpawn.FacingCentre(UcobNativeSpawn.Polar(state.TwintaniaBearing, 24f)));
        run.Icons(CastAt + 8.27f, [state.Dive], LockonId.MegaflareDive);
        foreach (var at in LiquidHellsAt)
            world.Events.Add(at, () =>
            {
                if (run.Living(state.LiquidHell) is { } target) run.Hazards.LiquidHell(run.Twintania, target.Position);
            });
        run.Dive(DiveAt, run.Bahamut, Actions.MegaflareDive, () => run.Living(state.Dive));
        world.Events.Add(BeamAt, () =>
        {
            if (run.Living(state.Beam) is { } target) run.Nael?.Cast(Actions.ThermionicBeam, target);
        });
        run.VanishesAt(CastAt + 14.0f, run.Twintania);
        run.Towers(TowersAt, () => Enumerable.Range(0, 4).Select(i => UcobNativeSpawn.Polar(state.NaelBearing + 45f + 90f * i, TowerRadius)).ToArray());
        run.Icons(StackIconsAt, state.Marked, LockonId.MegaflareStack);
        for (var i = 0; i < HypernovasAt.Length; i++) run.Hypernova(HypernovasAt[i], state.Hypernovas[i], run.Nael);
        run.MegaflareStack(StackHitsAt, state.StackTarget, 4);
        run.BahamutReturns(CastAt + 21.5f, CastAt + 22.66f);
        run.Gigaflare(CastAt + 22.75f);
        run.VanishesAt(CastAt + 24.5f, run.Nael);
        world.Events.Add(CastAt + 31f, () => { });
    }

    public void Tick(float delta, float elapsed) => trio?.Hazards.Tick();
}
