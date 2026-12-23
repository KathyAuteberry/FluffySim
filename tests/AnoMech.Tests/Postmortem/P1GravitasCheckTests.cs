using AnoMech.Core.Game.Party;

namespace AnoMech.Tests.Postmortem;

public sealed class P1GravitasCheckTests
{
    [Test]
    public void Leaving_the_middle_towards_a_spread_player_is_not_the_spread_players_mistake()
    {
        var cause = P1Fixtures.Cause("vitrophyre-left-the-middle");

        Assert.That(cause.Summary, Does.StartWith($"{cause.AtFault.Single().Name} stood too close to "));
        Assert.That(cause.AtFault[0].IsMelee);
    }

    [Test]
    public void Leaving_the_puddles_late_blames_the_one_still_inside()
    {
        var cause = P1Fixtures.Cause("p1-puddle-left-late");

        Assert.That(cause.AtFault.Select(m => m.Role), Is.EqualTo(new PartyRole?[] { PartyRole.PhysRangedDps }));
        Assert.That(cause.Summary, Does.Contain("left the Gravitas puddles too late"));
    }

    [Test]
    public void Vitrophyre_near_a_puddle_blames_its_holder()
    {
        var cause = P1Fixtures.Cause("p1-vitrophyre-near-puddle");

        Assert.That(cause.AtFault.Select(m => m.Role), Is.EqualTo(new PartyRole?[] { PartyRole.OffTank }));
        Assert.That(cause.Summary, Does.Contain("had Vitrophyre too close"));
    }
}
