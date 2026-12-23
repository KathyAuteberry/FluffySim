using AnoMech.Postmortem.Stats;
using AnoMech.Windows;

namespace AnoMech.Tests.Windows;

public class FluffinessCardTests
{
    [Test]
    public void BarsGrowFromTheAverageAndStopAtTheEdges()
    {
        Assert.That(FluffinessCard.Bar(new(10, 10, 50)), Is.Zero);
        Assert.That(FluffinessCard.Bar(new(0, 4, 50)), Is.EqualTo(200 / 300f).Within(0.001));
        Assert.That(FluffinessCard.Bar(new(4, 0, 50)), Is.EqualTo(-200 / 300f).Within(0.001));
        Assert.That(FluffinessCard.Bar(new(0, 1000, 50)), Is.EqualTo(1));
        Assert.That(FluffinessCard.Bar(new(1000, 0, 50)), Is.EqualTo(-1));
    }

    [Test]
    public void OneDutyAloneIsTheOverallNumber()
    {
        DutyRating[] two = [new(1363, new(1, 1, 5)), new(1238, new(1, 1, 5))];
        Assert.That(FluffinessCard.Origin(two), Does.Contain("not the average"));
        Assert.That(FluffinessCard.Origin(two[..1]), Does.Contain("only duty"));
    }

    [TestCase(0, 0, "")]
    [TestCase(1, 0, "1 clear")]
    [TestCase(1, 1, "1 clear in one pull")]
    [TestCase(3, 1, "3 clears, 1 in one pull")]
    public void ClearsAreCountedAndOnePullOnesMarked(int clears, int onePull, string text)
        => Assert.That(FluffinessCard.Clears(new(0, 0, 9) { Clears = clears, OnePullClears = onePull }), Is.EqualTo(text));
}
