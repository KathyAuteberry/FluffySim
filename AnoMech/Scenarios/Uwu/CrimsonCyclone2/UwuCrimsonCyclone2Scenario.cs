using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;

namespace AnoMech.Scenarios.Uwu.CrimsonCyclone2;

// Fight time 0 is 104.5s after Ifrit's opening Hellfire, after the Flaming Crush.
public sealed class UwuCrimsonCyclone2Scenario : IScenario
{
    public const float CardinalRadius = 19.5f;
    public const float IntercardinalRadius = 13.7f * 1.41421356f;
    public const float IfritsAppearAt = 4.46f;
    public static readonly float[] DashAt = [6.54f, 8.02f, 9.40f, 10.82f];
    public const float DashResolves = 3.0f;
    public const float CrossAt = 11.65f;
    public const float SearingWindLeft = 18.83f;
    public static readonly float[] SearingWindPulseAt = [5.94f, 11.94f, 17.94f];

    public string Name => "Crimson Cyclone #2";
    public IPhase Phase => UwuNativeZone.Ifrit;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UwuCrimsonCyclone2Ai()];
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;
    public UwuCrimsonCyclone2State? LastState { get; private set; }

    private readonly UwuCrimsonCyclone2SettingsWindow settings = new();
    private SimWorld world = null!;
    private UwuCrimsonCyclone2State state = null!;
    private SimEnemy? ifrit;
    private readonly SimEnemy?[] ifrits = new SimEnemy?[4];
    private SimEnemy?[] helpers = [];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = LastState = new UwuCrimsonCyclone2State(world.Rng, settings.Overrides);
        ifrit = UwuSpawn.Ifrit(world, new Placement(Vector3.Zero, 0));
        ifrit?.AddStatusParam(StatusId.Woken, 0);
        helpers = UwuSpawn.Helpers(world, 3);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuCrimsonCyclone2State>)AiStrats[idx]).Run(state, world);

        ifrit?.Follow(world.Party.Get(PartyRole.MainTank), Geometry.BossFollowSpeed, Geometry.BossFollowReach);
        var healer = world.Party.Get(state.SearingWindHealer);
        healer?.AddStatus(StatusId.SearingWind, SearingWindLeft);
        foreach (var at in SearingWindPulseAt)
            world.Events.Add(at, () =>
            {
                if (healer == null || !healer.IsAlive()) return;
                helpers[2]?.SetPosition(healer.Position);
                helpers[2]?.Cast(Actions.SearingWind);
            });

        world.Events.Add(IfritsAppearAt - 2.2f, () =>
        {
            ifrit?.Follow(null, 0f, 0f);
            ifrit?.PlayActionTimeline(ActionTimelineId.WarpStart);
        });
        world.Events.Add(IfritsAppearAt - 0.1f, PlaceIfrits);
        world.Events.Add(IfritsAppearAt, () =>
        {
            foreach (var dasher in ifrits) dasher?.PlayActionTimeline(ActionTimelineId.WarpEnd);
        });
        for (var k = 0; k < 4; k++)
        {
            var dash = k;
            world.Events.Add(DashAt[k], () => ifrits[dash]?.Cast(Actions.CrimsonCyclone));
        }
        world.Events.Add(CrossAt, Cross);
        world.Events.Add(DashAt[3] + DashResolves + 2.15f, () =>
        {
            ifrit?.SetPosition(new Placement(Vector3.Zero, 0));
            ifrit?.PlayActionTimeline(ActionTimelineId.WarpEnd);
            ifrit?.Follow(world.Party.Get(PartyRole.MainTank), Geometry.BossFollowSpeed, Geometry.BossFollowReach);
            for (var k = 1; k < 4; k++) ifrits[k]?.Despawn();
        });
    }

    public static Vector3 DashSpot(int bearing) => UwuSpawn.Polar(bearing, bearing % 90 == 0 ? CardinalRadius : IntercardinalRadius);

    // The real Ifrit takes the first dash; clones take the rest.
    private void PlaceIfrits()
    {
        var bearings = state.DashBearings;
        for (var k = 0; k < 4; k++)
        {
            var spot = new Placement(DashSpot(bearings[k]), UwuSpawn.FacingCentre(DashSpot(bearings[k])));
            if (k == 0)
            {
                ifrit?.SetPosition(spot);
                ifrits[0] = ifrit;
            }
            else ifrits[k] = UwuSpawn.IfritClone(world, spot);
        }
    }

    // The woken Ifrit's afterburn: two lines through the centre at 45° to its dash.
    private void Cross()
    {
        var first = state.DashBearings[0];
        int[] lines = [first + 45, first + 135];
        for (var i = 0; i < 2; i++)
        {
            var spot = UwuSpawn.Polar(lines[i], IntercardinalRadius);
            helpers[i]?.SetPosition(new Placement(spot, UwuSpawn.FacingCentre(spot)));
            helpers[i]?.Cast(Actions.CrimsonCycloneAwaken);
        }
    }
}
