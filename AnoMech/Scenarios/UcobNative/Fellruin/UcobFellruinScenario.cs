using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;
using static AnoMech.Scenarios.UcobNative.UcobTrio;
using Actions = AnoMech.Scenarios.UcobNative.UcobNativeActions;

namespace AnoMech.Scenarios.UcobNative.Fellruin;

public sealed class UcobFellruinScenario : IScenario
{
    public const float QuoteAt = CastAt + 8.32f;
    public const float TethersAt = CastAt + 13.36f;
    public const float FirstAt = CastAt + 13.45f;
    public const float ProfusionAt = CastAt + 15.37f;
    public const float SecondAt = CastAt + 16.71f;
    public const float ProfusionHitsAt = CastAt + 20.33f;
    public const float TempestWingHitsAt = CastAt + 20.65f;
    public const float MeteorsAt = CastAt + 23.90f;
    public const float BossDistance = 10f;

    public string Name => "Fellruin Trio";
    public IPhase Phase => UcobNativeZone.Bahamut;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UcobFellruinAi()];
    public float LeadInSeconds => IScenario.OpeningLeadInSeconds;
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;

    private readonly UcobFellruinSettingsWindow settings = new();
    private SimEnemy? bahamut;
    private UcobTrio? trio;

    public void RunLeadIn(SimWorld world) => bahamut = SpawnBahamut(world);

    public void Run(SimWorld world, int? selectedAi)
    {
        var state = new UcobFellruinState(world.Rng, settings.Overrides);
        var run = trio = new UcobTrio(world, ActionId.FellruinTrio, bahamut, 8);
        if (selectedAi is { } idx && idx < AiStrats.Count) ((IScenarioAi<UcobFellruinState>)AiStrats[idx]).Run(state, world);

        run.AppearAt(BossesAppearAt, run.Bahamut, () => UcobNativeSpawn.FacingCentre(UcobNativeSpawn.Polar(state.BahamutBearing, BossDistance)));
        run.AppearAt(BossesAppearAt, run.Nael, () => UcobNativeSpawn.FacingCentre(UcobNativeSpawn.Polar(state.NaelBearing, BossDistance)));
        run.AppearAt(BossesAppearAt, run.Twintania, () => UcobNativeSpawn.FacingCentre(UcobNativeSpawn.Polar(state.TwintaniaBearing, BossDistance)));
        world.Events.Add(QuoteAt, () => run.Nael?.Yell(BNpcNameId.Nael, state.RavenFirst ? NpcYellId.RavenThenDynamoThenMeteor : NpcYellId.DynamoThenRavenThenMeteor));
        run.TempestWings(TethersAt, CastAt + 19.48f, TempestWingHitsAt, state.Tethers);
        RavenDive(state.RavenFirst ? FirstAt : SecondAt);
        world.Events.Add(state.RavenFirst ? SecondAt : FirstAt, () => run.Nael?.Cast(Actions.LunarDynamo));
        world.Events.Add(ProfusionAt, () => run.Twintania?.Cast(Actions.AethericProfusion));
        run.VanishesAt(CastAt + 18.5f, run.Nael);
        run.VanishesAt(CastAt + 22.0f, run.Twintania);
        world.Events.Add(CastAt + 22.61f, () =>
        {
            run.Bahamut?.SetTargetable(true);
            run.Bahamut?.KeepFacing(run.MainTank);
        });
        run.Gigaflare(CastAt + 22.61f);
        run.MeteorStreams(MeteorsAt, state.Meteors);
        world.Events.Add(CastAt + 30.5f, () => { });

        void RavenDive(float at) => world.Events.Add(at, () =>
        {
            if (run.Living(state.RavenDive) is not { } target) return;
            run.Nael?.SetPosition(new Placement(target.Position with { Y = 0f }, run.Nael.Rotation));
            run.Nael?.Cast(Actions.RavenDive, target);
        });
    }

    public void Tick(float delta, float elapsed) => trio?.Hazards.Tick();
}
