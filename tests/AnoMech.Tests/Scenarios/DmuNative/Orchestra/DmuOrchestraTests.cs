using System.Numerics;
using AnoMech.Scenarios.DmuNative;
using AnoMech.Scenarios.DmuNative.Orchestra;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

public class DmuOrchestraTests
{
    [Test]
    public void FlareDiffusionLeftOnTheRingCatchesThePartySouth()
        => Negative<DmuOrchestraScenario>(OffTank)
            .FreezeAt(DmuOrchestraScenario.SecondWave)
            .ShouldKillSomeone(DmuP5Actions.Id.FlareDiffusion);

    [Test]
    public void TheSecondOrchestraHandsFlareDiffusionToTheMainTank()
        => Negative<DmuOrchestraScenario>(MainTank)
            .Overrides<DmuOrchestraStateOverrides>(o => o.Second = true)
            .FreezeAt(DmuOrchestraScenario.SecondWave)
            .ShouldKillSomeone(DmuP5Actions.Id.FlareDiffusion);

    [Test]
    public void TheTankLeftAloneForChaoticFlareDies()
        => Negative<DmuOrchestraScenario>(MainTank)
            .TeleportAt(DmuOrchestraScenario.FirstWave + 0.5f, new(-9f, -9f))
            .ShouldKillSomeone(DmuP5Actions.Id.ChaoticFlare);

    [Test]
    public void TanksWhoShareTheFirstFlareDie()
        => Negative<DmuOrchestraScenario>(MainTank)
            .TeleportAt(DmuOrchestraScenario.FirstWave - 0.3f, new(3.5f, -8.8f))
            .ShouldKillSomeone(DmuP5Actions.Id.Flare);

    [TestCase(false)]
    [TestCase(true)]
    public void EachTankIsToldWhichLastHitIsTheirs(bool second)
    {
        var diffusion = false;
        var holy = false;
        ScenarioRun.Execute(typeof(DmuOrchestraScenario), 0, 1, new()
        {
            Overrides = o => ((DmuOrchestraStateOverrides)o).Second = second,
            Probe = p =>
            {
                if (!p.Crossed(DmuOrchestraScenario.FirstWave + 1f)) return;
                diffusion = p.Member(second ? MainTank : OffTank)!.HasStatus(DmuP5Actions.Status.FlareDiffusionNext);
                holy = p.Member(second ? OffTank : MainTank)!.HasStatus(DmuP5Actions.Status.ChaoticHolyNext);
            },
        });
        Assert.That(diffusion && holy);
    }
}
