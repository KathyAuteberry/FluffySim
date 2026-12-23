using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.UcobNative.UcobNativeConstants;

namespace AnoMech.Scenarios.UcobNative.Exaflares;

public sealed class UcobExaflaresScenario : IScenario
{
    public const float ExaflareAt = 3f;

    public string Name => "Exaflares";
    public IPhase Phase => UcobNativeZone.GoldenBahamut;
    public float BgmSecondsAtStart => 19.0f;
    public bool SupportsMultiplayer => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UcobExaflaresAi()];
    public UcobExaflaresState? LastState { get; private set; }
    public float LeadInSeconds => IScenario.OpeningLeadInSeconds;
    public void DrawSettings() => settings.Draw();
    public object SettingsOverrides => settings.Overrides;

    private readonly UcobExaflaresSettingsWindow settings = new();
    private SimEnemy? bahamut;

    public void RunLeadIn(SimWorld world) => bahamut = UcobGoldenBahamutSpawn.Golden(world);

    public void Run(SimWorld world, int? selectedAi)
    {
        var state = LastState = new UcobExaflaresState(world.Rng, settings.Overrides);
        var hazards = new UcobHazards(world, 20);
        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UcobExaflaresState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, () => bahamut?.SetTarget(world.Party.Get(PartyRole.MainTank)));
        state.Set.Launch(world, () => bahamut, hazards);
        world.Events.Add(state.Set.LastHitAt + 1f, () => { });
    }
}
