using AnoMech.Postmortem;

namespace AnoMech.Tests.Postmortem.Fru;

public sealed class FruPhaseFiveTests
{
    [TestCase("fru-fulgent-line", "Fulgent Blade", "stood in the path of one of the lines", 1)]
    [TestCase("fru-wings-stood", "Wings Dark and Light", "stood in Pandora's first cleave", 1)]
    [TestCase("fru-wings-tank-spot", "Wings Dark and Light", "was not in the right spot for Pandora's second cleave", 1)]
    [TestCase("fru-wings-buster", "Wings Dark and Light", "so the dark tank buster went for them", 1)]
    [TestCase("fru-dark-buster-tank-too-far", "Wings Dark and Light", "was too far from Pandora to take the dark tank buster", 1)]
    [TestCase("fru-polarizing-one-side", "Polarizing Strikes", "drew the dark line into the light group, so 5 players took both lines", 1)]
    [TestCase("fru-akh-morn-one-side", "Akh Morn", "stood on the other half's side of Pandora", 1)]
    [TestCase("fru-polarizing-weak", "Polarizing Strikes", "took a light line while still weak to light", 2)]
    public void The_mistake_and_who_made_it_are_named(string fixture, string mechanic, string says, int named)
    {
        var cause = FruFixtures.Cause(fixture);
        Assert.That(cause.Mechanic, Is.EqualTo(mechanic));
        Assert.That(cause.Summary, Does.Contain(says));
        Assert.That(cause.AtFault, Has.Count.EqualTo(named));
    }

    [TestCase("fru-p5-enrage", "Pandora was still up when Paradise Lost went off")]
    public void What_the_log_ties_to_no_single_player_blames_nobody(string fixture, string says)
    {
        var cause = FruFixtures.Cause(fixture);
        Assert.That(cause.Summary, Does.Contain(says));
        Assert.That(cause.AtFault, Is.Empty);
    }

    // Every line after the first went to the wrong players, because all their places had turned with her.
    [Test]
    public void Lines_that_went_wrong_because_pandora_faced_west_go_back_to_the_tank_who_had_her()
    {
        var cause = FruFixtures.Cause("fru-polarizing-boss-west");
        Assert.That(cause.Summary, Does.Contain("Pandora was facing west and not north"));
        Assert.That(cause.AtFault.Single().IsTank, Is.True);
    }

    [Test]
    public void The_line_followed_somebody_who_had_to_change_sides()
        => Assert.That(FruFixtures.Cause("fru-polarizing-one-side").Detail, Does.StartWith("They had been first in the light line just before and had to change to the dark side."));

    [Test]
    public void The_tank_who_took_pandora_too_late_is_named()
    {
        var cause = FruFixtures.Cause("fru-wings-late-provoke");
        Assert.That(cause.Detail, Does.Contain("only provoked her after the first cleave"));
        Assert.That(cause.AtFault.Single().IsTank, Is.True);
    }

    // The tank died to both Akh Morns, which was the doing of somebody in their group.
    [Test]
    public void A_tank_who_lost_pandora_by_dying_is_not_blamed_for_somebody_elses_mistake()
    {
        var cause = FruFixtures.Cause("fru-wings-died-earlier");
        Assert.That(cause.Detail, Does.Contain("when they died").And.Contain("stood on the other half's side of Pandora"));
        Assert.That(cause.AtFault.Single().IsTank, Is.False);
    }

    // Pandora was almost dead, and what Damage Down took off one player's hits was many times that.
    [Test]
    public void An_enrage_goes_back_to_the_damage_down_that_cost_enough_to_miss_it()
    {
        var cause = FruFixtures.Cause("fru-p5-enrage-damage-down");
        Assert.That(cause.Summary, Does.Contain("had Damage Down, and the damage that cost let Pandora reach Paradise Lost"));
        Assert.That(cause.AtFault, Has.Count.EqualTo(1));
    }

    // Both pulls went on to the enrage, one of them after two players had died and been raised.
    [TestCase("fru-p5-enrage")]
    [TestCase("fru-p5-enrage-damage-down")]
    public void What_the_party_recovered_from_is_not_blamed_for_a_later_wipe(string fixture)
        => Assert.That(FruFixtures.Findings(fixture).Where(f => f.Confidence >= Confidence.Likely).Select(f => f.Mechanic), Is.All.EqualTo("Enrage"));
}
