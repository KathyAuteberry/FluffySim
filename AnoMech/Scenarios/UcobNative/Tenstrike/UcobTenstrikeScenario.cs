using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;
using static AnoMech.Scenarios.UcobNative.UcobTrio;
using Actions = AnoMech.Scenarios.UcobNative.UcobNativeActions;

namespace AnoMech.Scenarios.UcobNative.Tenstrike;

public sealed class UcobTenstrikeScenario : IScenario
{
    public const float FirstOrbsAt = CastAt + 8.27f;
    public const float SecondOrbsAt = CastAt + 12.41f;
    public const float FirstIconsAt = CastAt + 20.22f;
    public const float SecondIconsAt = CastAt + 25.40f;
    public const float FirstEarthShakersAt = CastAt + 25.48f;
    public const float SecondEarthShakersAt = CastAt + 30.51f;
    public const float GigaflareAt = CastAt + 32.60f;
    private static readonly float[] MeteorsAt = [12.26f, 13.30f, 14.28f, 15.35f, 16.30f, 17.33f, 18.29f, 19.30f];

    public string Name => "Tenstrike Trio";
    public IPhase Phase => UcobNativeZone.Bahamut;
    public float BgmSecondsAtStart => 236.65f;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UcobTenstrikeAi()];
    public float LeadInSeconds => IScenario.OpeningLeadInSeconds;
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;

    private readonly UcobTenstrikeSettingsWindow settings = new();
    private SimEnemy? bahamut;
    private UcobTrio? trio;
    private UcobHatches? hatches;

    public void RunLeadIn(SimWorld world) => bahamut = SpawnBahamut(world);

    public void Run(SimWorld world, int? selectedAi)
    {
        var state = new UcobTenstrikeState(world.Rng, settings.Overrides);
        var run = trio = new UcobTrio(world, ActionId.TenstrikeTrio, bahamut, 10, meteors: true);
        if (selectedAi is { } idx && idx < AiStrats.Count) ((IScenarioAi<UcobTenstrikeState>)AiStrats[idx]).Run(state, world);

        var orbs = hatches = new UcobHatches(world, run.Hazards);
        run.AppearAt(CastAt + 7.20f, run.Twintania, () => new Placement(Vector3.Zero, float.Pi));
        Generate(FirstOrbsAt);
        Generate(SecondOrbsAt);
        for (var i = 0; i < MeteorsAt.Length; i++) run.MeteorStreams(CastAt + MeteorsAt[i], [state.Meteors[i]]);
        run.VanishesAt(CastAt + 19.68f, run.Twintania);
        run.BahamutReturns(CastAt + 24.33f, SecondIconsAt);
        run.EarthShakers(FirstIconsAt, FirstEarthShakersAt, state.FirstEarthShakers);
        run.EarthShakers(SecondIconsAt, SecondEarthShakersAt, state.SecondEarthShakers);
        run.Gigaflare(GigaflareAt);
        world.Events.Add(GigaflareAt + 7f, () => { });

        void Generate(float at)
        {
            world.Events.Add(at, () =>
            {
                foreach (var target in run.Living(state.Hatches)) orbs.Spawn(run.Twintania, target);
            });
            world.Events.Add(at + 0.09f, () => run.Twintania?.Cast(Actions.Generate));
        }
    }

    public void Tick(float delta, float elapsed)
    {
        trio?.Hazards.Tick();
        hatches?.Tick();
    }
}
