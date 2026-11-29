using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Uwu;
using AnoMech.Scenarios.Uwu.CrimsonCyclone2;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

public class UwuCrimsonCyclone2Tests
{
    private static IEnumerable<TestCaseData> Rolls() =>
        from rotation in UwuNails.Rotations
        from healer in new[] { RegenHealer, ShieldHealer }
        select new TestCaseData(rotation, healer);

    [TestCaseSource(nameof(Rolls))]
    public void BotsDodgeAllFourDashesAndTheAfterburn(int rotation, PartyRole healer)
    {
        var run = ScenarioRun.Execute(typeof(UwuCrimsonCyclone2Scenario), 0, Random.Shared.Next(), new()
        {
            Overrides = o =>
            {
                var overrides = (UwuCrimsonCyclone2StateOverrides)o;
                overrides.NailRotation = rotation;
                overrides.SearingWindHealer = healer;
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    // Nails at 0/45/135/270 destroyed bottom-right first: the blue Ifrit dashes from 135, so its
    // afterburn crosses the centre along 0-180 and 90-270.
    [Test]
    public void APlayerOnTheAfterburnsLineDies()
        => Negative<UwuCrimsonCyclone2Scenario>(MeleeDpsA)
            .Overrides<UwuCrimsonCyclone2StateOverrides>(o => o.NailRotation = 0)
            .TeleportAt(UwuCrimsonCyclone2Scenario.DashAt[0] + UwuCrimsonCyclone2Scenario.DashResolves + 0.3f, to: new(0f, -16f))
            .ShouldKill(ActionId.CrimsonCycloneAwaken, MeleeDpsA);
}
