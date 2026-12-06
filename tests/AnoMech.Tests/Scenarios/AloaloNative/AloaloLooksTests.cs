#pragma warning disable CA1416
using AnoMech.Scenarios;
using AnoMech.Scenarios.AloaloNative;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Tests;

// Without their NpcEquip bodies and weapons the demihuman bosses spawn with no model at all.
public class AloaloLooksTests
{
    private static IEnumerable<TestCaseData> Bosses() =>
        from scenario in ScenarioCatalog.Create().Scenarios.Where(s => s.Phase.Zone is AloaloZone)
        let name = scenario.GetType().Name
        where name.StartsWith("Lala") || name.StartsWith("Statice")
        select new TestCaseData(scenario.GetType(), name.StartsWith("Lala") ? BNpcBaseId.Lala : BNpcBaseId.Statice).SetName($"{name} spawns its boss with a body and weapon");

    [TestCaseSource(nameof(Bosses))]
    public void TheBossSpawnsWithItsBodyAndWeapon(Type scenario, uint boss)
    {
        FakeGame? native = null;
        ScenarioRun.Execute(scenario, 0, 7391, new() { StopAt = 1f, ConfigureNative = f => native = f });
        var spawn = native!.Timeline.Rows.First(r => r["kind"] == "spawn" && r["id"] == boss.ToString());
        Assert.That(spawn["detail"], Does.Contain("mh:0x").And.Contain("appearance="));
    }
}
