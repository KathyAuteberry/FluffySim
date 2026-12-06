using System.Collections.Generic;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.FruNative.ParadiseRegained;

namespace AnoMech.Scenarios.FruNative.Pandora;

public sealed class FruPolarizingStrikesScenario : IScenario
{
    public bool SupportsMultiplayer => true;
    private readonly FruParadiseRegainedScenario encounter = new();
    public string Name => "Polarizing Strikes";
    public IPhase Phase => FruZone.P5;
    public float BgmSecondsAtStart => 82.17f;
    public IReadOnlyList<IScenarioAi> AiStrats => [new FruParadiseRegainedAi(true), new FruParadiseRegainedElementalAi(true)];
    public void Run(SimWorld world, int? selectedAi) => encounter.Run(world, selectedAi, true);
    public void Tick(float delta, float elapsed) => encounter.Tick(delta, elapsed);
}
