using AnoMech.Core.Game.Ai;
using AnoMech.Scenarios.TeaNative.BjCc;

namespace AnoMech.Tests;

internal sealed class TeaBjCcLegacyScenario : TeaBjCcScenario
{
    protected override float EndAt => 195.87f;
    public override IReadOnlyList<IScenarioAi> AiStrats =>
        [new TeaBjCcLegacyAi(false), new TeaBjCcLegacyAi(true)];
}
