using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using Actions = AnoMech.Scenarios.Uwu.UwuActions;

namespace AnoMech.Scenarios.Uwu.WokenTitan;

// Fight time 0 is 63.0s after Titan's landing Geocrush, after the Tumults; the off tank holds Titan.
public sealed class UwuWokenTitanScenario : IScenario
{
    public static readonly float[] WeightOfTheLandAt = [4.84f, 7.86f];
    public const float LandslideAt = 10.72f;

    public string Name => "Woken Titan";
    public IPhase Phase => UwuNativeZone.Titan;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UwuWokenTitanAi()];
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;
    public UwuWokenTitanState? LastState { get; private set; }

    private readonly UwuWokenTitanSettingsWindow settings = new();
    private SimWorld world = null!;
    private UwuWokenTitanState state = null!;
    private SimEnemy? titan;
    private SimEnemy?[] helpers = [];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        state = LastState = new UwuWokenTitanState(world.Rng, settings.Overrides);
        var spot = state.Frame.Titan;
        titan = UwuSpawn.Titan(world, new Placement(spot, UwuSpawn.FacingCentre(spot)));
        titan?.AddStatusParam(StatusId.Woken, 0);
        helpers = UwuSpawn.Helpers(world, 9);
        UwuArena.ShrinkArenaTo16(world);
        world.EnforceArenaBoundary(Uwu.WakingTitan.UwuWakingTitanScenario.ShrunkArenaRadius, "Stood outside the shrunken arena");

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UwuWokenTitanState>)AiStrats[idx]).Run(state, world);

        WeightOfTheLand(WeightOfTheLandAt[0], state.FirstWeights, 5);
        WeightOfTheLand(WeightOfTheLandAt[1], state.SecondWeights, 7);
        world.Events.Add(LandslideAt, () => UwuTitanLandslides.Cast(world, titan, world.Party.Get(PartyRole.OffTank), helpers, woken: true));
    }

    private void WeightOfTheLand(float at, IReadOnlyList<PartyRole> targets, int firstHelper) => world.Events.Add(at, () =>
    {
        titan?.Cast(Actions.WeightOfTheLandTitan);
        for (var i = 0; i < targets.Count; i++)
            if (world.Party.Get(targets[i]) is { } member && member.IsAlive())
                helpers[firstHelper + i]?.Cast(Actions.WeightOfTheLand, member.Position);
    });
}
