using AnoMech.Postmortem;

namespace AnoMech.Tests.Postmortem.Fru;

public sealed class FruPhaseFiveTests
{
    [TestCase("fru-fulgent-line", "Fulgent Blade", "stood in the path of one of the lines", 1)]
    [TestCase("fru-wings-stood", "Wings Dark and Light", "stood in Pandora's first cleave", 1)]
    [TestCase("fru-wings-tank-spot", "Wings Dark and Light", "was not in the right spot for Pandora's second cleave", 1)]
    [TestCase("fru-wings-buster", "Wings Dark and Light", "so the dark tank buster went for them", 1)]
    [TestCase("fru-polarizing-weak", "Polarizing Strikes", "took a light line while still weak to light", 2)]
    public void The_mistake_and_who_made_it_are_named(string fixture, string mechanic, string says, int named)
    {
        var cause = FruFixtures.Cause(fixture);
        Assert.That(cause.Mechanic, Is.EqualTo(mechanic));
        Assert.That(cause.Summary, Does.Contain(says));
        Assert.That(cause.AtFault, Has.Count.EqualTo(named));
    }

    [TestCase("fru-wings-facing", "so her first cleave hit 6 others")]
    [TestCase("fru-akh-morn-one-side", "Both Akh Morns went to the same group")]
    [TestCase("fru-polarizing-one-side", "Both lines went to the same side")]
    [TestCase("fru-p5-enrage", "Pandora was still up when Paradise Lost went off")]
    public void What_the_log_ties_to_no_single_player_blames_nobody(string fixture, string says)
    {
        var cause = FruFixtures.Cause(fixture);
        Assert.That(cause.Summary, Does.Contain(says));
        Assert.That(cause.AtFault, Is.Empty);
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
