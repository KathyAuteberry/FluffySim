using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.TeaNative.PerfectAlexander;

// What the Ai reads off the arena; a peer's copies are filled in as they arrive.
public sealed class TeaPerfectAlexanderScenarioObjects
{
    public SimEnemy? PerfectAlexander { get; set; }
    // West to east: P1 to P4.
    public SimEnemy?[] Clones { get; } = new SimEnemy?[4];
}
