using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.TeaNative.TemporalStasis;

// What the Ai reads off the arena; a peer's copies are filled in as they arrive.
public sealed class TeaTemporalStasisScenarioObjects
{
    public SimEnemy? AlexanderPrime { get; set; }
    public SimEnemy? BruteJustice { get; set; }
    public SimEnemy? CruiseChaser { get; set; }
}
