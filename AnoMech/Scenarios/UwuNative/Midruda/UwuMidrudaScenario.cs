using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;
using AnoMech.Scenarios.Uwu;
using AnoMech.Scenarios.UwuNative.Friction;

namespace AnoMech.Scenarios.UwuNative.Midruda;

// Fight time 0 is 80.0s after the pull, after Aerial Blast.
public sealed class UwuMidrudaScenario : IScenario
{
    public const float SisterRadius = 19.5f;
    public const float FirstScreechAt = 9.69f;
    public const float FirstFeatherRainAt = 11.21f;
    public const float SistersLandAt = 11.83f;
    public const float MarkersAt = 13.89f;
    public const float WickedWheelAt = 16.58f;
    public const float MistralSongAt = 19.04f;
    public const float WickedWheelHitAt = 19.58f;
    public const float SecondFeatherRainAt = 22.66f;

    public string Name => "Midruda";
    public IPhase Phase => UwuNativeZone.Garuda;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UwuMidrudaAi()];
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;
    public UwuMidrudaState? LastState { get; private set; }

    private readonly UwuMidrudaSettingsWindow settings = new();
    private SimWorld world = null!;
    private UwuMidrudaState state = null!;
    private UwuNativeUtils utils = null!;
    private SimEnemy? garuda;
    private readonly SimEnemy?[] sisters = new SimEnemy?[2];
    private readonly EnemyActionCast?[] songs = new EnemyActionCast?[2];
    private SimEnemy?[] helpers = [];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = LastState = new UwuMidrudaState(world.Rng, settings.Overrides);
        utils = new UwuNativeUtils(world);
        garuda = UwuSpawn.Garuda(world, new Placement(Vector3.Zero, float.Pi), UwuFrictionState.ChargesAfterFriction);
        sisters[0] = UwuSpawn.Sister(world, chirada: true, new Placement(new(-1.5f, 0, 0), float.Pi));
        sisters[1] = UwuSpawn.Sister(world, chirada: false, new Placement(new(1.5f, 0, 0), float.Pi));
        helpers = UwuSpawn.Helpers(world, 8);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuMidrudaState>)AiStrats[idx]).Run(state, world);

        garuda?.Follow(world.Party.Get(PartyRole.MainTank), Geometry.BossFollowSpeed, Geometry.BossFollowReach);
        world.Events.Add(1.19f, () => garuda?.PlayActionTimeline(TimelineId.SummonSisters));
        world.Events.Add(4.37f, () => garuda?.PlayActionTimeline(TimelineId.GarudaSistersArrive));
        world.Events.Add(7.54f, () => Sisters(s => s.PlayActionTimeline(ActionTimelineId.WarpEnd2)));
        world.Events.Add(FirstScreechAt, () => Sisters(s => s.PlayActionTimeline(ActionTimelineId.WarpStart2)));
        utils.FeatherRain([() => helpers[0], () => helpers[1], () => helpers[2], () => helpers[3], () => helpers[4]], FirstScreechAt, FirstFeatherRainAt);
        world.Events.Add(SistersLandAt, SistersLandOnTheirCardinals);
        world.Events.Add(MarkersAt, () =>
        {
            foreach (var role in state.MistralSongTargets) world.Party.Get(role)?.AttachLockonVfx(LockonId.MistralSong);
        });
        world.Events.Add(16.40f, () => helpers[5]?.Cast(Actions.EyeOfTheStormNative));
        world.Events.Add(WickedWheelAt, () => garuda?.Cast(Actions.WickedWheelAwaken));
        world.Events.Add(MistralSongAt, () =>
        {
            for (var i = 0; i < 2; i++) songs[i] = sisters[i]?.Cast(Actions.MistralSongSister, world.Party.Get(state.MistralSongTargets[i]));
        });
        world.Events.Add(21.14f, () => Sisters(s => s.PlayActionTimeline(ActionTimelineId.WarpStart2)));
        world.Events.Add(22.17f, () =>
        {
            for (var i = 0; i < 2; i++)
                if (songs[i]?.Hits is [var first, ..]) helpers[6 + i]?.Cast(Actions.GreatWhirlwind, first.At);
        });
        utils.FeatherRain([() => helpers[0], () => helpers[1], () => helpers[2], () => helpers[3], () => helpers[4]], 21.14f, SecondFeatherRainAt);
    }

    public static Vector3 SisterSpot(int bearing) => UwuSpawn.Polar(bearing, SisterRadius);

    private void SistersLandOnTheirCardinals()
    {
        int[] bearings = [state.Sisters.Chirada, state.Sisters.Suparna];
        for (var i = 0; i < 2; i++)
        {
            var spot = SisterSpot(bearings[i]);
            sisters[i]?.SetPosition(new Placement(spot, UwuSpawn.FacingCentre(spot)));
            sisters[i]?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        }
    }

    private void Sisters(System.Action<SimEnemy> action)
    {
        foreach (var sister in sisters)
            if (sister != null) action(sister);
    }
}
