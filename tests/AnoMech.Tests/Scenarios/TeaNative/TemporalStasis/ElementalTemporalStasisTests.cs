using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.TeaNative.TemporalStasis;

namespace AnoMech.Tests;

public class ElementalTemporalStasisTests
{
    [Test]
    public void EveryDebuffTakesItsFixedSide([Values] bool bruteJusticeEast)
    {
        var scenario = new TeaTemporalStasisScenario();
        var checkedMembers = 0;
        var run = ScenarioRun.Execute(typeof(TeaTemporalStasisScenario), 1, Random.Shared.Next(), new ScenarioRunOptions
        {
            ScenarioFactory = () => scenario,
            Overrides = o => ((TeaTemporalStasisStateOverrides)o).BruteJusticeEast = bruteJusticeEast,
            Probe = p =>
            {
                if (!p.Crossed(16.6f)) return;
                foreach (var role in PerRole.All)
                {
                    var at = p.Member(role)!.Position;
                    var east = scenario.LastState!.Debuffs[role] switch
                    {
                        StasisDebuff.None => true,
                        StasisDebuff.HouseArrest => false,
                        StasisDebuff.AggravatedAssault => bruteJusticeEast,
                        _ => role.IsDps(),
                    };
                    Assert.That(at.X > 0f, Is.EqualTo(east), role.ToString());
                    if (scenario.LastState.Debuffs[role] is StasisDebuff.None or StasisDebuff.HouseArrest)
                        Assert.That(at.Z > 0f, Is.EqualTo(role.IsDps()), role.ToString());
                    checkedMembers++;
                }
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(checkedMembers, Is.EqualTo(8));
    }
}
