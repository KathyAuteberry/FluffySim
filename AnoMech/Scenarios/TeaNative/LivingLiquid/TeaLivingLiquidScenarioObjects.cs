using System.Collections.Generic;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.TeaNative.LivingLiquid;

// The live actors the AI reads.
public sealed class TeaLivingLiquidScenarioObjects
{
    public SimEnemy? LivingLiquid { get; set; }
    public SimEnemy? LiquidHand { get; set; }
    public List<SimEnemy> Emboli { get; } = [];
    // Doll k spawned at TeaLivingLiquidState.DollBearings[k].
    public SimEnemy?[] Dolls { get; } = new SimEnemy?[4];
}
