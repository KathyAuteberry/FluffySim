using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.TeaNative.LimitCut;

// The live actor the AI reads: the even numbers face Cruise Chaser.
public sealed class TeaLimitCutScenarioObjects
{
    public SimEnemy? CruiseChaser { get; set; }
}
