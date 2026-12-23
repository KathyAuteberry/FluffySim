using AnoMech.Core.Game.Party;

namespace AnoMech.Tests.Postmortem;

public sealed class P1MysteryMagicCheckTests
{
    [TestCase("fire-one-between-two")]
    [TestCase("fire-stale-blizzard-heading")]
    public void Only_the_player_out_of_place_is_named_for_overlapping_fire(string fixture)
    {
        var cause = P1Fixtures.Cause(fixture);

        Assert.That(cause.Summary, Does.StartWith($"{cause.AtFault.Single().Name} stood too close to "));
    }

    [Test]
    public void Overlapping_fire_blames_the_one_off_their_spread_spot()
    {
        var cause = P1Fixtures.Cause("p1-fire-spread-overlap");

        Assert.That(cause.AtFault.Select(m => m.Role), Is.EqualTo(new PartyRole?[] { PartyRole.PhysRangedDps }));
        Assert.That(cause.Summary, Does.Contain("when the fire had to be spread"));
    }

    [Test]
    public void A_short_fire_stack_blames_whoever_was_missing()
    {
        var cause = P1Fixtures.Cause("p1-fire-stack-short");

        Assert.That(cause.AtFault.Select(m => m.Role), Is.EqualTo(new PartyRole?[] { PartyRole.PhysRangedDps }));
        Assert.That(cause.Summary, Does.Contain("wasn't in the fire stack"));
    }

    [Test]
    public void Standing_in_both_real_areas_is_named()
    {
        var cause = P1Fixtures.Cause("p1-both-areas");

        Assert.That(cause.AtFault.Select(m => m.Role), Is.EqualTo(new PartyRole?[] { PartyRole.MeleeDpsB }));
        Assert.That(cause.Summary, Does.Contain("the real Blizzard and Thunder"));
    }
}
