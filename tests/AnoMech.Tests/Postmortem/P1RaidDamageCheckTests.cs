namespace AnoMech.Tests.Postmortem;

public sealed class P1RaidDamageCheckTests
{
    [Test]
    public void Dying_to_a_hit_taken_correctly_blames_nobody()
    {
        var cause = P1Fixtures.Cause("p1-gravity-undermitigated");

        Assert.That(cause.AtFault, Is.Empty);
        Assert.That(cause.Summary, Does.Contain("which was handled correctly"));
    }
}
