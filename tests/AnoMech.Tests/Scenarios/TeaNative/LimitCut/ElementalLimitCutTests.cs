using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.TeaNative.LimitCut;
using static AnoMech.Core.Game.Planar;

namespace AnoMech.Tests;

public class ElementalLimitCutTests
{
    private const int Elemental = 1;
    private static readonly float[] WarpAt = [11.55f, 16.16f, 20.80f, 25.50f];
    private static readonly float[] HitAt = [12.64f, 14.14f, 17.31f, 18.80f, 21.95f, 23.42f, 26.58f, 28.05f];

    // Each pair stands side by side at the wall, the odd number clockwise, and the two face apart on the diagonals.
    [Test]
    public void PairsStandAtTheWallFacingOutwardOnDiagonals([Range(0, 3)] int axis)
    {
        var scenario = new TeaLimitCutScenario();
        var checkedNumbers = 0;
        var run = ScenarioRun.Execute(typeof(TeaLimitCutScenario), Elemental, Random.Shared.Next(), new ScenarioRunOptions
        {
            ScenarioFactory = () => scenario,
            Spectator = true,
            Overrides = o => ((TeaLimitCutStateOverrides)o).FirstBlasterAxis = axis,
            Probe = p =>
            {
                for (var k = 0; k < 8; k++)
                {
                    var odd = k % 2 == 0;
                    if (!p.Crossed(odd ? WarpAt[k / 2] - .15f : HitAt[k] - .2f)) continue;
                    var member = p.Member(scenario.LastState!.Numbers[k])!;
                    var outward = Vector2.Normalize(Flat(member.Position));
                    var clockwise = new Vector2(-outward.Y, outward.X);
                    var facing = Forward(member.Rotation);
                    Assert.That(Flat(member.Position).Length(), Is.GreaterThan(17f), $"number {k + 1}");
                    Assert.That(Vector2.Dot(facing, outward), Is.EqualTo(0.707f).Within(0.02f), $"number {k + 1}");
                    Assert.That(Vector2.Dot(facing, clockwise), Is.EqualTo(odd ? 0.707f : -0.707f).Within(0.02f), $"number {k + 1}");
                    checkedNumbers++;
                }
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(checkedNumbers, Is.EqualTo(8));
    }

    [Test]
    public void EveryHumanNumberClearsWithSevenBots([Range(0, 3)] int axis, [Range(1, 8)] int number)
    {
        var run = ScenarioRun.Execute(typeof(TeaLimitCutScenario), Elemental, Random.Shared.Next(), new ScenarioRunOptions
        {
            PlayerRole = (PartyRole)(number - 1),
            Overrides = o =>
            {
                var settings = (TeaLimitCutStateOverrides)o;
                settings.FirstBlasterAxis = axis;
                settings.Number[(PartyRole)(number - 1)] = number;
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void ThePackStartsOnTheHalfBetweenWestAndNorthEast()
        => Assert.That(Enumerable.Range(0, 4).Select(TeaLimitCutElementalAi.WestToNorthEast), Is.EqualTo(new[] { 0f, 45f, 270f, 315f }));
}
