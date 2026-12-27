using AnoMech.Scenarios;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.DmuNative.KefkaSays;
using AnoMech.Scenarios.Umad;

namespace AnoMech.Tests;

public class DmuKefkaSaysTests
{
    [Test]
    public void ChaosShowsEachTrueOrLieMarkForTenSeconds()
    {
        var shown = new Dictionary<float, bool>();
        ScenarioRun.Execute(typeof(DmuKefkaSaysScenario), 0, 1, new()
        {
            StopAt = 43f,
            Probe = p =>
            {
                var chaos = p.World.Children.OfType<SimEnemy>().Single(e => e.BNpcBaseId == UmadConstants.BNpcBaseId.Chaos);
                foreach (var at in new[] { 16f, 20f, 26f, 27f, 31f, 32f, 41f, 42f })
                    if (p.Crossed(at)) shown[at] = chaos.HasStatus(UmadConstants.StatusId.KefkaLiesVfx);
            },
        });
        Assert.That(shown.Where(s => s.Value).Select(s => s.Key), Is.EqualTo(new[] { 20f, 26f, 32f, 41f }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void BeyondDeathRunsOutASecondBeforeAllaganField(bool truth)
    {
        var lost = new Dictionary<ushort, float>();
        ScenarioRun.Execute(typeof(DmuKefkaSaysScenario), 0, 1, new()
        {
            StopAt = 68f,
            Overrides = o => ((DmuKefkaSaysStateOverrides)o).ExdeathCast3Real = truth,
            Probe = p =>
            {
                if (!p.Crossed(52f)) return;
                foreach (var status in new[] { UmadConstants.StatusId.BeyondDeath, UmadConstants.StatusId.AllaganField })
                    lost[status] = PerRole.All.Select(r => p.Member(r)!.FindStatus(status)).OfType<SimStatus>().First().RemainingTime;
            },
        });
        Assert.That(lost[UmadConstants.StatusId.AllaganField] - lost[UmadConstants.StatusId.BeyondDeath], Is.EqualTo(1f).Within(0.02f));
    }
}
