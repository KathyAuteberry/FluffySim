namespace AnoMech.Tests.Postmortem;

public sealed class P1OpeningCheckTests
{
    [Test]
    public void Kefka_killing_a_non_tank_at_the_pull_is_explained_without_a_name_to_blame()
    {
        var cause = P1Fixtures.Cause("p1-kefka-on-healer");

        Assert.That(cause.Summary, Does.Contain("instead of a tank"));
        Assert.That(cause.AtFault, Is.Empty);
    }
}
