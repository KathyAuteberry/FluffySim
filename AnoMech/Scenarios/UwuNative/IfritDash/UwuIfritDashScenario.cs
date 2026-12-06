using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UwuNative.IfritDash;

// Fight time 0 is 1.0s before Ifrit appears on his cardinal, 3.1s before Crimson Cyclone.
public sealed class UwuIfritDashScenario : IScenario
{
    public const float IfritRadius = 19.5f;
    public const float AppearAt = 1.0f;
    public const float CrimsonCycloneAt = 3.1f;
    public const float RadiantPlumeAt = 3.14f;

    public string Name => "Ifrit Dash";
    public IPhase Phase => UwuNativeZone.I1;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UwuIfritDashAi()];
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;
    public UwuIfritDashState? LastState { get; private set; }

    private readonly UwuIfritDashSettingsWindow settings = new();
    private SimWorld world = null!;
    private UwuIfritDashState state = null!;
    private SimEnemy? ifrit;
    private SimEnemy?[] helpers = [];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = LastState = new UwuIfritDashState(world.Rng, settings.Overrides);
        var spot = UwuSpawn.Polar(state.IfritBearing, IfritRadius);
        ifrit = UwuSpawn.Ifrit(world, new Placement(spot, UwuSpawn.FacingCentre(spot)), SpawnVisibility.HiddenUntilShown);
        helpers = UwuSpawn.Helpers(world, 10);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuIfritDashState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(AppearAt, () => ifrit?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(CrimsonCycloneAt, () => ifrit?.Cast(Actions.CrimsonCyclone));
        world.Events.Add(RadiantPlumeAt, () =>
        {
            foreach (var (helper, at) in helpers.Zip(RadiantPlumes(state)))
                helper?.Cast(Actions.RadiantPlumePuddle, at);
        });
    }

    public static IEnumerable<Vector3> RadiantPlumes(UwuIfritDashState state)
    {
        foreach (var bearing in UwuIfritDashState.Cardinals) yield return UwuSpawn.Polar(bearing, 7f);
        foreach (var bearing in new[] { 45, 135, 225, 315 }) yield return UwuSpawn.Polar(bearing, 11f * float.Sqrt(2f));
        yield return UwuSpawn.Polar(state.OuterPlumes.First, 18f);
        yield return UwuSpawn.Polar(state.OuterPlumes.Second, 18f);
    }
}
