using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.TeaNative.PerfectAlexander;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Core.Game.Planar;
using static AnoMech.Scenarios.TeaNative.TeaConstants;

namespace AnoMech.Tests;

public class ElementalPerfectAlexanderTests
{
    private const int Elemental = 1;

    [Test]
    public void OnlyTheLowerPriorityOfTwoMarkedOnOneSideSwitches()
    {
        PartyRole[][] sides = [[RegenHealer, PhysRangedDps, MeleeDpsA, MainTank], [ShieldHealer, CasterDps, MeleeDpsB, OffTank]];
        foreach (var first in PerRole.All)
        foreach (var second in PerRole.All.Where(r => r > first))
        {
            PartyRole[] marked = [first, second];
            var switching = PerRole.All.Where(r => TeaPerfectAlexanderElementalAi.StacksWest(r, marked) != sides[0].Contains(r)).ToList();
            var shared = sides.FirstOrDefault(side => marked.All(side.Contains));
            Assert.That(switching, Is.EqualTo(shared is null ? [] : new[] { marked.MaxBy(r => Array.IndexOf(shared, r)) }));
            Assert.That(marked.Count(r => TeaPerfectAlexanderElementalAi.StacksWest(r, marked)), Is.EqualTo(1));
        }
    }

    [TestCase(0, 1, 8f, 8f, 8f, 0f)]
    [TestCase(0, 2, 0f, 8f, -8f, 8f)]
    [TestCase(1, 0, 8f, 0f, 8f, 8f)]
    [TestCase(1, 2, 0f, 8f, 8f, 8f)]
    [TestCase(2, 0, -8f, 8f, 0f, 8f)]
    [TestCase(2, 1, 8f, 8f, 0f, 8f)]
    public void ExatrinesStartInTheThirdSetAndEndInTheFirst(int firstSet, int lastSet, float startX, float startY, float endX, float endY)
        => Assert.That(TeaPerfectAlexanderElementalAi.NeighbouringTiles(firstSet, lastSet),
            Is.EqualTo((new Vector2(startX, startY), new Vector2(endX, endY))));

    [Test]
    public void ThePhaseFollowsTheGuide([Values] bool betaOpticalStack)
    {
        var scenario = new TeaPerfectAlexanderScenario();
        var checks = 0;
        var jailed = new List<PartyRole>();
        var run = ScenarioRun.Execute(typeof(TeaPerfectAlexanderScenario), Elemental, Random.Shared.Next(), new ScenarioRunOptions
        {
            ScenarioFactory = () => scenario,
            Spectator = true,
            Overrides = o => ((TeaPerfectAlexanderStateOverrides)o).BetaOpticalStack = betaOpticalStack,
            Probe = p =>
            {
                Vector2 At(PartyRole role) => Flat(p.Member(role)!.Position);
                var state = scenario.LastState!;
                if (p.Crossed(27.3f))
                {
                    Assert.That(At(state.LightBeacon).X, Is.LessThan(-12f));
                    Assert.That(At(state.DarkBeacon).X, Is.GreaterThan(12f));
                    Assert.That(PerRole.All.Where(r => r != state.LightBeacon && r != state.DarkBeacon)
                        .All(r => At(r).X > 8f && At(r).X < At(state.DarkBeacon).X), Is.True);
                    checks++;
                }
                if (p.Crossed(97.8f))
                {
                    var stack = PerRole.All.Where(r => state.AlphaSentenceOf(r) is AlphaSentence.SharedSentence or AlphaSentence.Nothing).ToList();
                    var assaulted = PerRole.All.Where(r => state.AlphaSentenceOf(r) == AlphaSentence.AggravatedAssault).ToList();
                    Assert.That(stack.Max(r => At(r).X), Is.LessThan(assaulted.Min(r => At(r).X)));
                    checks++;
                }
                if (betaOpticalStack && p.Crossed(197.8f))
                {
                    var light = new[] { BetaRole.LightBeacon, BetaRole.LightFar, BetaRole.LightNear, BetaRole.LightShared };
                    foreach (var role in Enum.GetValues<BetaRole>())
                        Assert.That(At(state.BetaHolder(role)).Y, light.Contains(role) ? Is.InRange(-7f, -3f) : Is.InRange(6f, 9f));
                    checks++;
                }
                foreach (var role in PerRole.All)
                    if (!jailed.Contains(role) && p.Member(role)!.HasStatus(StatusId.TemporalPrison)) jailed.Add(role);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(checks, Is.EqualTo(betaOpticalStack ? 3 : 2));
        Assert.That(jailed.Take(6), Is.EqualTo(new[] { ShieldHealer, RegenHealer, OffTank, MainTank, PhysRangedDps, CasterDps }));
    }
}
