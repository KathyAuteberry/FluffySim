using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Uwu.SpinyPlume;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

public class UwuSpinyPlumeTests
{
    [TestCase(RegenHealer)]
    [TestCase(ShieldHealer)]
    public void BotsClearEitherMistralSongHealer(PartyRole healer)
    {
        var run = ScenarioRun.Execute(typeof(UwuSpinyPlumeScenario), 0, Random.Shared.Next(), new()
        {
            Overrides = o => ((UwuSpinyPlumeStateOverrides)o).MistralSongHealer = healer,
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TheOffTankTakesTwoCyclonesAndCleansesThemInTheShield()
    {
        int? beforeShield = null, afterShield = null;
        var run = ScenarioRun.Execute(typeof(UwuSpinyPlumeScenario), 0, Random.Shared.Next(), new()
        {
            Probe = p =>
            {
                if (p.Crossed(UwuSpinyPlumeScenario.GigastormAt)) beforeShield = Stacks(p);
                if (p.Crossed(UwuSpinyPlumeScenario.ShieldAt + 2f)) afterShield = Stacks(p);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That((beforeShield, afterShield), Is.EqualTo(((int?)2, (int?)0)));

        static int Stacks(ScenarioProbe p) => p.Member(OffTank)!.FindStatus(StatusId.ThermalLow)?.Stacks ?? 0;
    }

    [Test]
    public void AnOffTankLeftWhereMistralSongHitDiesToTheTornado()
        => Negative<UwuSpinyPlumeScenario>(OffTank)
            .FreezeAt(UwuSpinyPlumeScenario.MistralSongAt + 0.5f)
            .ShouldKill(ActionId.GreatWhirlwind, OffTank);
}
