using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.Uwu.MarioKart;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

public class UwuMarioKartTests
{
    private static IEnumerable<TestCaseData> Rolls() =>
        from jump in UwuMarioKartState.Cardinals
        from healer in new[] { RegenHealer, ShieldHealer }
        select new TestCaseData(jump, healer);

    [TestCaseSource(nameof(Rolls))]
    public void BotsClearEveryJumpAndGaol(int jump, PartyRole healer)
    {
        var run = ScenarioRun.Execute(typeof(UwuMarioKartScenario), 0, Random.Shared.Next(), new()
        {
            Overrides = o =>
            {
                var overrides = (UwuMarioKartStateOverrides)o;
                overrides.Jump = jump;
                overrides.GaolHealer = healer;
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void APlayerOnTheJumpSideDiesToGeocrush()
        => Negative<UwuMarioKartScenario>(MeleeDpsA)
            .Overrides<UwuMarioKartStateOverrides>(o => o.Jump = 0)
            .TeleportAt(UwuMarioKartScenario.JumpAt, to: new(0f, -8f))
            .ShouldKill(ActionId.Geocrush, MeleeDpsA);
}
