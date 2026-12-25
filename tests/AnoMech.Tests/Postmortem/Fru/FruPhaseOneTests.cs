using AnoMech.Postmortem;

namespace AnoMech.Tests.Postmortem.Fru;

public sealed class FruPhaseOneTests
{
    [Test]
    public void An_enrage_over_mark_of_mortality_blames_who_left_the_stack_short_and_not_who_has_it()
    {
        var cause = FruFixtures.Cause("fru-p1-enrage-mark");
        Assert.That(cause.Summary, Does.Match("^A stack that was a player short because of .* left Mark of Mortality on .*, and the damage that cost let the Fatebreaker reach Burnished Glory$"));
        Assert.That(cause.AtFault, Has.Count.EqualTo(1));
        Assert.That(cause.Summary, Does.Contain($"because of {cause.AtFault[0].Name} left"));
    }

    [Test]
    public void Of_two_overlapping_circles_the_one_out_of_place_is_named()
    {
        var cause = FruFixtures.Cause("fru-circles-overlap");
        Assert.That(cause.Mechanic, Is.EqualTo("Cyclonic Break"));
        Assert.That(cause.Summary, Does.StartWith($"{cause.AtFault.Single().Name} stood too close to "));
    }

    [Test]
    public void Another_tank_only_a_step_closer_than_a_bystander_is_nobodys_mistake()
    {
        var cause = FruFixtures.Cause("fru-burn-mark-a-step");
        Assert.That(cause.Summary, Does.Contain("were about equally far from"));
        Assert.That(cause.AtFault, Is.Empty);
    }

    [TestCase("fru-lightning-holder-far-out", "stood too far out, which left", 1)]
    [TestCase("fru-lightning-leaning", "stood on the same side of", 1)]
    [TestCase("fru-lightning-same-side", "stood too close together, so the lightning cones", 2)]
    public void A_shared_lightning_cone_names_who_was_out_of_place(string fixture, string says, int named)
    {
        var cause = FruFixtures.Cause(fixture);
        Assert.That(cause.Summary, Does.Contain(says));
        Assert.That(cause.AtFault, Has.Count.EqualTo(named));
        Assert.That(cause.Summary, Does.StartWith(cause.AtFault[0].Name));
    }

    [Test]
    public void Two_players_in_each_others_circle_who_were_both_in_place_are_both_named()
    {
        var cause = FruFixtures.Cause("fru-circles-both-in-place");
        Assert.That(cause.Mechanic, Is.EqualTo("Cyclonic Break"));
        Assert.That(cause.AtFault, Has.Count.EqualTo(2));
        Assert.That(cause.Confidence, Is.EqualTo(Confidence.Certain));
    }

    [Test]
    public void The_tank_who_left_the_boss_on_the_marked_one_is_named()
    {
        var cause = FruFixtures.Cause("fru-no-provoke");
        Assert.That(cause.Mechanic, Is.EqualTo("Powder Mark Trail"));
        Assert.That(cause.Summary, Does.Contain("didn't provoke"));
        Assert.That(cause.AtFault.Single().IsTank, Is.True);
    }

    // The circle meant for whoever fell lands on somebody else, who then dies to two.
    [Test]
    public void Falling_off_alone_is_the_cause_of_the_death_after_it()
    {
        var cause = FruFixtures.Cause("fru-fell-alone");
        Assert.That(cause.Mechanic, Is.EqualTo("Fall"));
        Assert.That(cause.AtFault, Has.Count.EqualTo(1));
    }

    [Test]
    public void A_dash_over_the_edge_is_named()
        => Assert.That(FruFixtures.Cause("fru-dashed-off").Summary, Does.EndWith("went over the edge of the arena with En Avant"));

    [Test]
    public void Standing_in_the_line_during_utopian_sky_is_named()
    {
        var cause = FruFixtures.Cause("fru-blasting-zone");
        Assert.That(cause.Mechanic, Is.EqualTo("Utopian Sky"));
        Assert.That(cause.AtFault, Has.Count.EqualTo(1));
    }

    [Test]
    public void A_player_blastburn_pushes_over_the_edge_is_named()
    {
        var cause = FruFixtures.Cause("fru-knocked-off");
        Assert.That(cause.Mechanic, Is.EqualTo("Turn of the Heavens"));
        Assert.That(cause.Summary, Does.EndWith("was knocked off the arena"));
        Assert.That(cause.AtFault, Has.Count.EqualTo(1));
    }

    [Test]
    public void A_ring_that_left_a_tethered_player_too_low_for_the_stack_is_the_cause()
    {
        var cause = FruFixtures.Cause("fru-ring-before-stack");
        Assert.That(cause.Summary, Does.Contain("was hit by an exploding ring"));
        Assert.That(cause.Detail, Does.Contain("tethered"));
        Assert.That(cause.AtFault, Has.Count.EqualTo(1));
    }

    [Test]
    public void Whoever_the_shared_fire_cone_missed_is_named()
    {
        var cause = FruFixtures.Cause("fru-faith-missed-cone");
        Assert.That(cause.Summary, Does.Contain("tether 1 missed"));
        Assert.That(cause.AtFault.All(m => m.IsTank), Is.True);
    }

    // The players the cone caught only die to their own side's cone, one tether later.
    [Test]
    public void A_cone_turned_into_the_other_group_is_blamed_on_who_it_was_aimed_at()
    {
        var cause = FruFixtures.Cause("fru-faith-cone-across");
        Assert.That(cause.Summary, Does.Contain("on the inside of"));
        Assert.That(cause.AtFault.Single().IsTank, Is.True);
        Assert.That(cause.Victims, Has.Count.EqualTo(4));
    }

    [Test]
    public void The_player_missing_from_a_tower_is_named()
    {
        var cause = FruFixtures.Cause("fru-nobody-in-tower");
        Assert.That(cause.Mechanic, Is.EqualTo("P1 towers"));
        Assert.That(cause.AtFault, Has.Count.EqualTo(1));
        Assert.That(cause.AtFault[0].IsTank, Is.False);
    }

    [Test]
    public void Whoever_was_in_the_wrong_tower_is_named_and_not_the_ones_who_belonged_there()
    {
        var cause = FruFixtures.Cause("fru-towers-wrong-tower");
        Assert.That(cause.Mechanic, Is.EqualTo("P1 towers"));
        Assert.That(cause.Summary, Does.EndWith("was in the northern tower and belonged in the southern one"));
        Assert.That(cause.AtFault, Has.Count.EqualTo(1));
    }

    [TestCase("fru-pairs-strayed", "stood too close to the next pair", 1)]
    [TestCase("fru-utopian-stacked", "stood together although it was lightning", 4)]
    [TestCase("fru-bound-wrong-stack", "was in the wrong stack", 1)]
    [TestCase("fru-bound-between", "had a tether and stood too close to the other stack", 1)]
    [TestCase("fru-fire-beside", "and not behind them", 1)]
    public void Whoever_stood_in_the_wrong_place_is_named(string fixture, string says, int named)
    {
        var cause = FruFixtures.Cause(fixture);
        Assert.That(cause.Summary, Does.Contain(says));
        Assert.That(cause.AtFault, Has.Count.EqualTo(named));
    }

    [TestCase("fru-bleed", "the bleed after Burnished Glory")]
    [TestCase("fru-p1-enrage", "ran out of time")]
    [TestCase("fru-p1-restart", "to restart")]
    public void What_was_nobodys_visible_mistake_names_nobody(string fixture, string summary)
    {
        var cause = FruFixtures.Cause(fixture);
        Assert.That(cause.Summary, Does.Contain(summary));
        Assert.That(cause.AtFault, Is.Empty);
        Assert.That(cause.Detail, Is.Not.Empty);
    }

    // The sloppy one split the Utopian Sky stacks five and three.
    [TestCase("fru-p1-clean")]
    [TestCase("fru-p1-sloppy-but-fine")]
    public void A_phase_that_worked_reports_nothing(string fixture) => Assert.That(FruFixtures.Findings(fixture), Is.Empty);
}
