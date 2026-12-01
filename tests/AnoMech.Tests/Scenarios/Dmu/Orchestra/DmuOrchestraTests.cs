using AnoMech.Scenarios.Dmu;
using AnoMech.Scenarios.Dmu.Orchestra;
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
}
