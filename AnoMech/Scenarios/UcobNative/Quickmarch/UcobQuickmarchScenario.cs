using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;
using static AnoMech.Scenarios.UcobNative.UcobTrio;
using Actions = AnoMech.Scenarios.UcobNative.UcobNativeActions;

namespace AnoMech.Scenarios.UcobNative.Quickmarch;

public sealed class UcobQuickmarchScenario : IScenario
{
    public const float DivesAt = CastAt + 8.36f;
    public const float DivesHitAt = DivesAt + 3.98f;
    public const float PuddlesAt = CastAt + 15.38f;
    public const float SpreadsAt = CastAt + 16.36f;
    public const float EarthShakerIconsAt = CastAt + 17.66f;
    public const float TethersAt = CastAt + 18.69f;
    public const float StackHitsAt = CastAt + 20.38f;
    public const float EarthShakersAt = CastAt + 22.75f;
    public const float TempestWingHitsAt = CastAt + 26.00f;
    private const float BossDistance = 22f;
    private const float BossGap = 10f;

    public string Name => "Quickmarch Trio";
    public IPhase Phase => UcobNativeZone.Bahamut;
    public float BgmSecondsAtStart => 30.65f;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UcobQuickmarchAi()];
    public float LeadInSeconds => IScenario.OpeningLeadInSeconds;
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;

    private readonly UcobQuickmarchSettingsWindow settings = new();
    private SimEnemy? bahamut;
    private UcobTrio? trio;

    public void RunLeadIn(SimWorld world) => bahamut = SpawnBahamut(world);

    public void Run(SimWorld world, int? selectedAi)
    {
        var state = new UcobQuickmarchState(world.Rng, settings.Overrides);
        trio = new UcobTrio(world, ActionId.QuickmarchTrio, bahamut, 12);
        if (selectedAi is { } idx && idx < AiStrats.Count) ((IScenarioAi<UcobQuickmarchState>)AiStrats[idx]).Run(state, world);

        Placement Beside(float offset)
        {
            var spot = UcobNativeSpawn.RotateFromNorth(new Vector2(offset, -BossDistance), state.Bearing);
            return new Placement(new Vector3(spot.X, 0f, spot.Y), UcobNativeSpawn.RotationFor(state.Bearing + 180f));
        }

        trio.AppearAt(BossesAppearAt, trio.Bahamut, () => Beside(0f));
        trio.AppearAt(BossesAppearAt, trio.Nael, () => Beside(BossGap));
        trio.AppearAt(BossesAppearAt, trio.Twintania, () => Beside(-BossGap));
        trio.Dive(DivesAt, trio.Bahamut, Actions.MegaflareDive);
        trio.Dive(DivesAt, trio.Nael, Actions.LunarDive);
        trio.Dive(DivesAt, trio.Twintania, Actions.TwistingDive);
        trio.Hazards.Twisters(DivesHitAt + TwisterAfterDive, state.Twisters);
        trio.Icons(CastAt + 15.29f, state.Stack, LockonId.MegaflareStack);
        trio.MegaflarePuddles(PuddlesAt, state.Puddles);
        world.Events.Add(SpreadsAt, () =>
        {
            foreach (var target in trio.Living(state.Spreads)) trio.Hazards.HelperAt(Vector3.Zero)?.Cast(Actions.MegaflareSpread, target);
        });
        trio.BahamutReturns(CastAt + 16.45f, CastAt + 17.61f);
        trio.TempestWings(TethersAt, CastAt + 24.81f, TempestWingHitsAt, state.Tethers);
        trio.MegaflareStack(StackHitsAt, state.StackTarget, 3);
        trio.EarthShakers(EarthShakerIconsAt, EarthShakersAt, state.EarthShakers);
        world.Events.Add(CastAt + 30f, () => { });
    }

    public void Tick(float delta, float elapsed) => trio?.Hazards.Tick();
}
