namespace AnoMech.Tests.Postmortem;

public sealed class P1PassageTests
{
    [TestCase("p1-clean")]
    [TestCase("p1-sloppy-blizzard-survived")]
    [TestCase("p1-sloppy-gravitas-survived")]
    public void A_passage_nobody_died_in_reports_nothing(string fixture)
    {
        var verdict = P1Fixtures.Run(fixture);

        Assert.That(verdict.Chain.Concat(verdict.Others), Is.Empty);
        Assert.That(verdict.Suspect, Is.Null);
    }
}
