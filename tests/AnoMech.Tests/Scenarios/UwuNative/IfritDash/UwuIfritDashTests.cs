using AnoMech.Scenarios.UwuNative.IfritDash;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Tests;

public class UwuIfritDashTests
{
    private static IEnumerable<TestCaseData> Rolls() =>
        from ifrit in UwuIfritDashState.Cardinals
        from plumes in UwuIfritDashState.Cardinals
        select new TestCaseData(ifrit, plumes);

    [TestCaseSource(nameof(Rolls))]
    public void BotsReachTheOneSafeCardinal(int ifrit, int plumes)
    {
        var run = ScenarioRun.Execute(typeof(UwuIfritDashScenario), 0, Random.Shared.Next(), new()
        {
            Overrides = o =>
            {
                var overrides = (UwuIfritDashStateOverrides)o;
                overrides.IfritBearing = ifrit;
                overrides.OuterPlumes = plumes;
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void APlayerWhoStaysInTheMiddleDies()
        => Negative<UwuIfritDashScenario>(CasterDps)
            .TeleportAt(UwuIfritDashScenario.CrimsonCycloneAt, to: new(0f, 0f))
            .ShouldKill(global::AnoMech.Scenarios.Uwu.UwuConstants.ActionId.CrimsonCyclone, CasterDps);

    [Test]
    public void NobodyLeavesTheMiddleBeforeThePuddlesShow()
    {
        float? farthest = null;
        var run = ScenarioRun.Execute(typeof(UwuIfritDashScenario), 0, Random.Shared.Next(), new()
        {
            Probe = p =>
            {
                if (p.Crossed(UwuIfritDashScenario.RadiantPlumeAt + 0.45f))
                    farthest = AnoMech.Scenarios.PerRole.All.Max(r => new System.Numerics.Vector2(p.Member(r)!.Position.X, p.Member(r)!.Position.Z).Length());
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(farthest, Is.LessThan(1.5f));
    }
}
