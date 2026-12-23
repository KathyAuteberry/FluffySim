using AnoMech.Core.Game.Party;

namespace AnoMech.Tests.Postmortem;

public sealed class P1TankbusterCheckTests
{
    [Test]
    public void A_tank_dying_to_the_marked_hit_is_a_mitigation_gap()
    {
        var cause = P1Fixtures.Cause("p1-tankbuster-undermitigated");

        Assert.That(cause.AtFault, Is.Empty);
        Assert.That(cause.Summary, Does.Contain("died to the tankbuster"));
    }

    [Test]
    public void A_missing_provoke_blames_the_other_tank()
    {
        var cause = P1Fixtures.Cause("p1-no-provoke");

        Assert.That(cause.AtFault.Select(m => m.Role), Is.EqualTo(new PartyRole?[] { PartyRole.OffTank }));
        Assert.That(cause.Summary, Does.Contain("didn't provoke"));
    }

    [Test]
    public void The_second_hyperdrive_needs_an_invulnerability()
    {
        var cause = P1Fixtures.Cause("p1-hyperdrive-no-invulnerability");

        Assert.That(cause.AtFault.Select(m => m.Role), Is.EqualTo(new PartyRole?[] { PartyRole.MainTank }));
        Assert.That(cause.Summary, Does.Contain("without an invulnerability"));
    }

    [Test]
    public void A_ready_cooldown_that_would_have_been_enough_is_told_without_blame()
    {
        var cause = P1Fixtures.Cause("p1-hyperdrive-guardian-ready");
        Assert.That(cause.Detail, Does.StartWith("Guardian was ready and not used"));
        Assert.That(cause.AtFault, Is.Empty);
    }
}
