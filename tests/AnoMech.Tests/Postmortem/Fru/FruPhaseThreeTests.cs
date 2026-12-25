using AnoMech.Postmortem;

namespace AnoMech.Tests.Postmortem.Fru;

public sealed class FruPhaseThreeTests
{
    [TestCase("fru-relativity-fire-inside", "Ultimate Relativity", "had Dark Fire III and was still in the middle", 1)]
    [TestCase("fru-relativity-same-hourglass", "Ultimate Relativity", "went to the same hourglass, so nobody took the south one", 0)]
    [TestCase("fru-relativity-marked-elsewhere", "Ultimate Relativity", "'s hourglass instead of the west one", 1)]
    [TestCase("fru-relativity-other-had-the-mark", "Ultimate Relativity", "'s hourglass instead of the south-east one", 1)]
    [TestCase("fru-relativity-turning-laser", "Ultimate Relativity", "stood in a laser as it turned", 1)]
    [TestCase("fru-relativity-laser-through-middle", "Ultimate Relativity", "on the inside of their hourglass", 1)]
    [TestCase("fru-relativity-rewind-near", "Ultimate Relativity", "set their rewind only", 1)]
    [TestCase("fru-apocalypse-light", "Apocalypse", "stood in one of the lights", 1)]
    [TestCase("fru-apocalypse-dance", "Darkest Dance", "out for it, so it also hit", 1)]
    [TestCase("fru-apocalypse-no-invulnerability", "Darkest Dance", "without an invulnerability", 1)]
    public void The_mistake_and_who_made_it_are_named(string fixture, string mechanic, string says, int named)
    {
        var cause = FruFixtures.Cause(fixture);
        Assert.That(cause.Mechanic, Is.EqualTo(mechanic));
        Assert.That(cause.Summary, Does.Contain(says));
        Assert.That(cause.AtFault, Has.Count.EqualTo(named));
    }

    // The log only shows them falling off three seconds later.
    // Nobody died to it, but the Marks of Mortality it left made the party jump off.
    [Test]
    public void A_restart_over_mark_of_mortality_goes_back_to_who_was_missing_from_the_stack()
    {
        var cause = FruFixtures.Cause("fru-water-short");
        Assert.That(cause.Summary, Does.EndWith("was not in a stack"));
        Assert.That(cause.Detail, Does.Contain("left Mark of Mortality on"));
        Assert.That(cause.AtFault, Has.Count.EqualTo(1));
        Assert.That(cause.Detail, Does.Not.Contain(cause.AtFault[0].Name));
    }

    [Test]
    public void Somebody_already_dying_is_not_said_to_have_stood_elsewhere()
    {
        var cause = FruFixtures.Cause("fru-water-dying");
        Assert.That(cause.Summary, Does.Contain("already dying from an earlier hit"));
        Assert.That(cause.Detail, Does.Contain("had been hit by one of the lights"));
        Assert.That(cause.AtFault, Has.Count.EqualTo(1));
    }

    [Test]
    public void Two_with_the_same_timer_in_one_stack_are_pointed_out_without_blaming_either()
    {
        var cause = FruFixtures.Cause("fru-water-pair");
        Assert.That(cause.Summary, Does.EndWith("stood in the same one, and one of them belonged in the other"));
        Assert.That(cause.AtFault, Is.Empty);
    }

    [Test]
    public void Being_thrown_off_by_spirit_taker_names_both_who_stood_together()
    {
        var cause = FruFixtures.Cause("fru-apocalypse-thrown");
        Assert.That(cause.Mechanic, Is.EqualTo("Spirit Taker"));
        Assert.That(cause.AtFault, Has.Count.EqualTo(2));
        Assert.That(cause.Victims, Has.Count.EqualTo(1));
    }

    // The healer was raised a moment before somebody else died, so their own death isn't what the pull ended on.
    [Test]
    public void Looking_at_a_shadoweye_is_named_for_the_death_it_led_to()
    {
        var cause = FruFixtures.Cause("fru-relativity-doom");
        Assert.That(cause.Summary, Does.EndWith("looked at a Shadoweye and got Doom"));
        Assert.That(cause.Detail, Does.Contain("then died to an attack that needed the whole party"));
    }

    [TestCase("fru-relativity-rewind-lost", "had died earlier and lost their rewind", "Sinbound Meltdown")]
    [TestCase("fru-apocalypse-doubled", "was missing after an earlier death", "thrown off the arena by Spirit Taker")]
    public void A_death_that_follows_from_an_earlier_one_says_how_that_one_came_about(string fixture, string says, string because)
    {
        var follows = FruFixtures.Findings(fixture, recoversAtOnce: true).Single(f => f.Summary.Contains(says));
        Assert.That(follows.Detail, Does.Contain(because));
    }

    [Test]
    public void Whoever_lost_their_rewind_by_dying_is_not_named_when_nobody_is_to_blame_for_that_death()
    {
        var follows = FruFixtures.Findings("fru-relativity-rewind-lost", recoversAtOnce: true).Single(f => f.Summary.Contains("lost their rewind"));
        Assert.That(follows.AtFault, Is.Empty);
        Assert.That(follows.Detail, Does.Contain("Nobody is named"));
    }

    [TestCase("fru-relativity-rewind-lost", "stood in a laser as it turned")]
    [TestCase("fru-apocalypse-doubled", "was thrown off the arena")]
    public void The_mistake_behind_the_earlier_death_is_the_cause(string fixture, string says)
        => Assert.That(FruFixtures.Cause(fixture).Summary, Does.EndWith(says));

    [Test]
    public void Being_thrown_off_earlier_is_blamed_on_the_two_who_stood_too_close()
        => Assert.That(FruFixtures.Cause("fru-apocalypse-doubled").AtFault, Has.Count.EqualTo(2));

    [Test]
    public void Running_out_of_time_blames_nobody()
    {
        var cause = FruFixtures.Cause("fru-p3-enrage");
        Assert.That(cause.Summary, Does.Contain("Memory's End went off"));
        Assert.That(cause.AtFault, Is.Empty);
    }

    // Somebody looked at a Shadoweye, or stood in a light, and was raised before anything came of it.
    [TestCase("fru-relativity-sloppy-but-fine", "Ultimate Relativity")]
    [TestCase("fru-apocalypse-sloppy-but-fine", "Apocalypse")]
    public void What_the_party_recovered_from_is_not_blamed_for_a_later_wipe(string fixture, string mechanic)
        => Assert.That(FruFixtures.Findings(fixture).Where(f => f.Confidence >= Confidence.Likely).Select(f => f.Mechanic), Has.None.EqualTo(mechanic));
}
