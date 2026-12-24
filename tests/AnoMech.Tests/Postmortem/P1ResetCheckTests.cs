namespace AnoMech.Tests.Postmortem;

public sealed class P1ResetCheckTests
{
    [Test]
    public void Jumping_off_together_is_a_restart_and_nobodys_fault()
    {
        var cause = P1Fixtures.Cause("p1-reset");

        Assert.That(cause.AtFault, Is.Empty);
        Assert.That(cause.Summary, Does.Contain("jumped off the platform together"));
    }
}
