using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;

namespace AnoMech.Scenarios.Uwu.CrimsonCyclone1;

// Fight time 0 is 60.0s after Ifrit's opening Hellfire, 3.0s before the second.
public sealed class UwuCrimsonCyclone1Scenario : IScenario
{
    public static readonly Vector3[] CloneSpots = [new(0, 0, 19.5f), new(19.5f, 0, 0)];
    public const float HellfireAt = 3.0f;
    public const float FirstHowlAt = 12.40f;
    public const float EruptionAt = 17.52f;
    public const float CrimsonCycloneAt = 24.55f;
    public const float CrimsonCycloneHitAt = 27.55f;
    public const float SecondHowlAt = 30.48f;
    public const float FlamingCrushMarkerAt = 37.53f;
    public const float FlamingCrushAt = 42.65f;

    public string Name => "Crimson Cyclone #1";
    public IPhase Phase => UwuNativeZone.Ifrit;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UwuCrimsonCyclone1Ai()];
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;
    public UwuCrimsonCyclone1State? LastState { get; private set; }

    private readonly UwuCrimsonCyclone1SettingsWindow settings = new();
    private SimWorld world = null!;
    private UwuCrimsonCyclone1State state = null!;
    private UwuIfritMechanics mechanics = null!;
    private SimEnemy? ifrit;
    private readonly SimEnemy?[] clones = new SimEnemy?[2];
    private SimEnemy?[] helpers = [];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = LastState = new UwuCrimsonCyclone1State(world.Rng, settings.Overrides);
        mechanics = new UwuIfritMechanics(world);
        ifrit = UwuSpawn.Ifrit(world, new Placement(Vector3.Zero, 0));
        ifrit?.AddStatusParam(StatusId.Woken, 0);
        for (var i = 0; i < 2; i++) clones[i] = UwuSpawn.IfritClone(world, new Placement(CloneSpots[i], UwuSpawn.FacingCentre(CloneSpots[i])));
        helpers = UwuSpawn.Helpers(world, 10);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuCrimsonCyclone1State>)AiStrats[idx]).Run(state, world);

        world.Events.Add(HellfireAt, () =>
        {
            ifrit?.Follow(world.Party.Get(PartyRole.MainTank), Geometry.BossFollowSpeed, Geometry.BossFollowReach);
            ifrit?.Cast(Actions.Hellfire);
        });
        world.Events.Add(FirstHowlAt, () => mechanics.SearingWind(ifrit, helpers[8], state.FirstSearingWindHealer, 30f));
        world.Events.Add(EruptionAt, () => mechanics.Eruptions(ifrit, helpers[..8]));
        world.Events.Add(CrimsonCycloneAt - 1.0f, () =>
        {
            foreach (var clone in clones) clone?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        });
        world.Events.Add(CrimsonCycloneAt, () =>
        {
            foreach (var clone in clones) clone?.Cast(Actions.CrimsonCyclone);
        });
        world.Events.Add(CrimsonCycloneHitAt + 1.5f, () =>
        {
            foreach (var clone in clones) clone?.Despawn();
        });
        world.Events.Add(SecondHowlAt, () => mechanics.SearingWind(ifrit, helpers[9], state.SecondSearingWindHealer, 30f));
        world.Events.Add(FlamingCrushMarkerAt, () => world.Party.Get(state.FlamingCrushTarget)?.AttachLockonVfx(LockonId.FlamingCrush));
        world.Events.Add(FlamingCrushAt, () => ifrit?.Cast(Actions.FlamingCrush, world.Party.Get(state.FlamingCrushTarget)));
    }
}
