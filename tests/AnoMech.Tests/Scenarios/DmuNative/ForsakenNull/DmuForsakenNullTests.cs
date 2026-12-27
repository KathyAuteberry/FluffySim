using AnoMech.Core.Game.Party;
using System.Numerics;
using AnoMech.Scenarios;
using AnoMech.Scenarios.DmuNative.ForsakenNull;

namespace AnoMech.Tests;

public class DmuForsakenNullTests
{
    private static string Layout(DmuForsakenNullState s)
        => string.Join("|", s.Grounds.Select(g => string.Join(",", g.Order())));

    private static DmuForsakenNullState StateWith(string layout)
        => Enumerable.Range(0, 20000).Select(seed => new DmuForsakenNullState(new Rng(seed))).First(s => Layout(s) == layout);

    [Test]
    public void HolesFollowCentreNumbersThenCardinals()
    {
        for (var seed = 0; seed < 300; seed++)
        {
            var s = new DmuForsakenNullState(new Rng(seed));
            Assert.That(s.Grounds.Select(g => g.Count), Is.All.EqualTo(2));
            Assert.That(s.Grounds[0][0], Is.EqualTo(DmuForsakenNullState.Centre));
            Assert.That(s.Grounds.SelectMany(g => g).Append(s.SafeCardinal), Is.EquivalentTo(new[] { -1, 0, 1, 2, 3, 4, 5, 6, 7 }));
            Assert.That(s.Grounds[3].All(o => o % 2 == 0), Is.True);
        }
    }

    // Three recorded layouts, the last two with where each stack target stood and Forsaken landed.
    [TestCase("-1,5|1,3|0,7|2,4")]
    [TestCase("-1,1|3,5|6,7|0,4", 6.10f, 6.28f, 6.75f, 6.75f, 1.45f, 9.69f, 0f, 13.5f, -6.94f, 6.95f, -6.75f, 6.75f, 0.94f, 10.76f, 6.75f, 6.75f)]
    [TestCase("-1,3|1,5|4,7|0,2", 5.82f, 6.03f, 6.75f, 6.75f, -1.20f, 9.64f, 0f, 13.5f, -7.67f, 6.19f, -6.75f, 6.75f, -9.71f, -1.23f, -13.5f, 0f)]
    public void RecordedLayoutsCanRollAndForsakenLandsWhereItDid(string layout, params float[] landings)
    {
        var s = StateWith(layout);
        for (var r = 0; r < landings.Length / 4; r++)
            Assert.That(s.ForsakenSpot(r, new Vector2(landings[4 * r], landings[4 * r + 1])), Is.EqualTo(new Vector2(landings[4 * r + 2], landings[4 * r + 3])), $"round {r}");
    }

    [Test]
    public void PartyClearsManyLayouts()
    {
        var failures = Enumerable.Range(0, 60).Select(i => ScenarioRun.Execute(typeof(DmuForsakenNullScenario), 0, 9000 + i)).Where(run => !run.Passed).ToList();
        Assert.That(failures, Is.Empty, () => $"{failures.Count}: " + string.Join("\n", failures.Take(3)));
    }

    [Test]
    public void ABlackHoleKillsOnTouch()
    {
        var touchAt = DmuForsakenNullScenario.RoundStarts[0] + 6.5f;
        var run = ScenarioRun.Execute(typeof(DmuForsakenNullScenario), 0, 1, new()
        {
            PlayerRole = PartyRole.CasterDps, StopAt = touchAt + 1f,
            Takeovers = [new(touchAt, Vector2.Zero)],
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Single(d => d.Role == PartyRole.CasterDps).Time, Is.EqualTo(touchAt + 0.16f).Within(0.05f));
    }
}
