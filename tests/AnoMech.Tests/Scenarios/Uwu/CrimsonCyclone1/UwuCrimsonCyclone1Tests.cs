using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Uwu;
using AnoMech.Scenarios.Uwu.CrimsonCyclone1;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

public class UwuCrimsonCyclone1Tests
{
    private static IEnumerable<TestCaseData> Rolls() =>
        from rotation in UwuNails.Rotations
        from healer in new[] { RegenHealer, ShieldHealer }
        select new TestCaseData(rotation, healer);

    [TestCaseSource(nameof(Rolls))]
    public void BotsClearEveryNailLayoutAndSearingWindOrder(int rotation, PartyRole healer)
    {
        var run = ScenarioRun.Execute(typeof(UwuCrimsonCyclone1Scenario), 0, Random.Shared.Next(), new()
        {
            Overrides = o =>
            {
                var overrides = (UwuCrimsonCyclone1StateOverrides)o;
                overrides.NailRotation = rotation;
                overrides.FirstSearingWindHealer = healer;
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void APlayerLeftInTheMiddleDiesToTheClones()
        => Negative<UwuCrimsonCyclone1Scenario>(MeleeDpsA)
            .TeleportAt(UwuCrimsonCyclone1Scenario.CrimsonCycloneAt, to: new(0f, 0f))
            .ShouldKill(ActionId.CrimsonCyclone, MeleeDpsA);
}
