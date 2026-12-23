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

    [Test]
    public void Dying_from_full_health_asks_for_a_shield_or_mitigation_and_not_for_healing()
    {
        var cause = P1Fixtures.Cause("p1-tower-kerachole-late");

        Assert.That(cause.AtFault, Is.Empty);
        Assert.That(cause.Detail, Does.Contain("a shield or mitigation was missing").Or.Contain("ran out"));
        Assert.That(cause.Evidence[0].Text, Does.Contain("Ran out just before: Kerachole"));
    }
}
