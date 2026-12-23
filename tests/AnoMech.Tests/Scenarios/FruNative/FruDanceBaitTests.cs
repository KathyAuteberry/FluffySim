using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.FruNative.Apocalypse;
using AnoMech.Scenarios.FruNative.Darklit;

namespace AnoMech.Tests;

public class FruDanceBaitTests
{
    private const byte Paladin = 19;
    private static readonly byte[] TankJobs = [Paladin, 21, 32, 37];

    [Test]
    public void EachTankTakesOneOfTheTwoDances([Values(0, 1)] int strat,
        [ValueSource(nameof(TankJobs))] byte mainTank, [ValueSource(nameof(TankJobs))] byte offTank,
        [Values(PartyRole.MainTank, PartyRole.OffTank)] PartyRole seat)
    {
        var apocalypse = new FruApocalypseScenario();
        var darklit = new FruDarklitScenario();
        var jobsSeen = 0;
        var standard = (PartyMemberPreset[])PartyPresets.Standard.Clone();
        try
        {
            PartyPresets.Standard[0] = standard[0] with { ClassJob = mainTank };
            PartyPresets.Standard[1] = standard[1] with { ClassJob = offTank };
            foreach (var scenario in new AnoMech.Scenarios.IScenario[] { apocalypse, darklit })
            {
                var run = ScenarioRun.Execute(scenario.GetType(), strat, 6, new()
                {
                    PlayerRole = seat,
                    ScenarioFactory = () => scenario,
                    WriteArtifactsOnFailure = false,
                    Probe = p =>
                    {
                        if (!p.Crossed(5f)) return;
                        jobsSeen++;
                        Assert.That(new[] { PartyRole.MainTank, PartyRole.OffTank }.Select(r => p.Member(r)!.Proxy!.ClassJob), Is.EqualTo(new[] { mainTank, offTank }));
                    },
                });
                Assert.That(run.Passed, run.ToString);
            }
        }
        finally { standard.CopyTo(PartyPresets.Standard, 0); }

        var (darkest, somber) = mainTank == Paladin
            ? (PartyRole.MainTank, PartyRole.OffTank)
            : (PartyRole.OffTank, PartyRole.MainTank);
        Assert.That(jobsSeen, Is.EqualTo(2));
        Assert.That(apocalypse.DanceTarget, Is.EqualTo(darkest));
        Assert.That(darklit.SomberTargets, Is.EqualTo(new[] { somber, somber }));
    }
}
