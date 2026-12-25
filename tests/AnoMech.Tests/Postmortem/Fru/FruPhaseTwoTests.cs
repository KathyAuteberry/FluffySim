using AnoMech.Postmortem;

namespace AnoMech.Tests.Postmortem.Fru;

public sealed class FruPhaseTwoTests
{
    [TestCase("fru-ice-cone-and-star", "Diamond Dust", "stood too far out to take their cone", 1)]
    [TestCase("fru-ice-healers-together", "Sinbound Holy", "were in the same group, so it took both stacks", 2)]
    [TestCase("fru-ice-slide-kick", "Diamond Dust", "after the slide on the ice", 3)]
    [TestCase("fru-star-with-cones", "Diamond Dust", "was hit by a cone and by a star", 1)]
    [TestCase("fru-sinbound-apart", "Sinbound Holy", "moved away from the rest of their group and was alone in the stack", 1)]
    [TestCase("fru-mirror-kick", "Mirror, Mirror", "stood in the first kick", 4)]
    [TestCase("fru-mirror-cone-across", "Mirror, Mirror", "'s cone went through the other group", 1)]
    [TestCase("fru-rampant-swapped", "Light Rampant", "were at each other's towers", 2)]
    [TestCase("fru-rampant-orb", "Light Rampant", "was hit by a bursting orb", 1)]
    [TestCase("fru-rampant-last-tower", "Light Rampant", "was missing from the last tower", 1)]
    [TestCase("fru-rampant-fifth-stack", "Light Rampant", "one stack of Lightsteeped too many", 1)]
    [TestCase("fru-banish-overlap", "Banish III", "stood too close together", 2)]
    public void The_mistake_and_who_made_it_are_named(string fixture, string mechanic, string says, int named)
    {
        var cause = FruFixtures.Cause(fixture);
        Assert.That(cause.Mechanic, Is.EqualTo(mechanic));
        Assert.That(cause.Summary, Does.Contain(says));
        Assert.That(cause.AtFault, Has.Count.EqualTo(named));
    }

    // The log gives these deaths no killer and no action, only the bleed's tick.
    [TestCase("fru-ice-puddle", "Sinbound Holy", "Sinbound Holy stacks")]
    [TestCase("fru-rampant-puddle", "Light Rampant", "Luminous Hammer puddles")]
    public void Dying_in_a_puddle_names_whoever_stood_in_it(string fixture, string mechanic, string says)
    {
        var cause = FruFixtures.Cause(fixture);
        Assert.That(cause.Mechanic, Is.EqualTo(mechanic));
        Assert.That(cause.Summary, Does.Contain(says));
        Assert.That(cause.AtFault, Has.Count.EqualTo(1));
    }

    [Test]
    public void Whoever_takes_a_dead_players_hit_as_well_is_not_blamed()
    {
        var cause = FruFixtures.Cause("fru-banish-doubled");
        Assert.That(cause.Summary, Does.Contain($"{cause.AtFault.Single().Name} was missing after an earlier death"));
        Assert.That(cause.Victims, Does.Not.Contain(cause.AtFault.Single().Id));
    }

    [Test]
    public void Damage_Down_during_the_enrage_cast_counts_towards_it()
    {
        var cause = FruFixtures.Cause("fru-ice-veil-enrage");
        Assert.That(cause.Summary, Does.Contain("had Damage Down, and the damage that cost let the Ice Veil reach Endless Ice Age"));
        Assert.That(cause.AtFault, Has.Count.EqualTo(1));
    }

    [Test]
    public void Running_out_of_time_is_said_plainly_and_blames_nobody()
    {
        var cause = FruFixtures.Cause("fru-p2-enrage");
        Assert.That(cause.Mechanic, Is.EqualTo("Enrage"));
        Assert.That(cause.Summary, Does.Contain("Absolute Zero went off"));
        Assert.That(cause.AtFault, Is.Empty);
    }

    // Uneven stacks, somebody clipped by a mirror's kick, and chains that only just held.
    [TestCase("fru-ice-sloppy-but-fine")]
    [TestCase("fru-mirror-sloppy-but-fine")]
    [TestCase("fru-rampant-sloppy-but-fine")]
    public void What_the_party_survived_is_not_reported(string fixture)
        => Assert.That(FruFixtures.Findings(fixture), Is.Empty);
}
