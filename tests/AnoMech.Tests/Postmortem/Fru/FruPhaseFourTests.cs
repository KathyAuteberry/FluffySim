using AnoMech.Postmortem;

namespace AnoMech.Tests.Postmortem.Fru;

public sealed class FruPhaseFourTests
{
    [TestCase("fru-darklit-tower", "Darklit Dragonsong", "was not in a tower, so it exploded", 1)]
    [TestCase("fru-darklit-chains", "Darklit Dragonsong", "came too close to", 1)]
    [TestCase("fru-chain-beside-boss", "Darklit Dragonsong", "came too close to", 1)]
    [TestCase("fru-darklit-far-cone", "Darklit Dragonsong", "was too far from the boss to take their cone", 1)]
    [TestCase("fru-darklit-same-side", "Darklit Dragonsong", "stood on the same side of the boss, so one cone hit both", 2)]
    [TestCase("fru-darklit-waters-together", "Darklit Dragonsong", "both took their Dark Water to the north group", 1)]
    [TestCase("fru-darklit-waters", "Darklit Dragonsong", "was still in the middle with their Dark Water, so the south group", 1)]
    [TestCase("fru-akh-rhai", "Akh Rhai", "stood in Akh Rhai", 1)]
    [TestCase("fru-darklit-dance", "Somber Dance", "was not the closest for the second hit", 1)]
    [TestCase("fru-crystallize-near-head", "Crystallize Time", "stood too close to the dragon head", 1)]
    [TestCase("fru-crystallize-late-head", "Crystallize Time", "took their dragon head too late and too close to", 1)]
    [TestCase("fru-crystallize-no-head", "Crystallize Time", "never took their dragon head", 1)]
    [TestCase("fru-crystallize-same-head", "Crystallize Time", "took the same dragon head", 2)]
    [TestCase("fru-crystallize-aeros", "Crystallize Time", "both went to the same side with Dark Aero III", 2)]
    [TestCase("fru-crystallize-blizzard", "Crystallize Time", "was out of position with Dark Blizzard III", 1)]
    [TestCase("fru-crystallize-unholy", "Crystallize Time", "not in the Unholy Darkness stack", 2)]
    [TestCase("fru-crystallize-wyrmfang", "Crystallize Time", "never stepped into a puddle to clear Wyrmfang", 1)]
    [TestCase("fru-crystallize-pushed", "Hallowed Wings", "pushed off the arena", 2)]
    public void The_mistake_and_who_made_it_are_named(string fixture, string mechanic, string says, int named)
    {
        var cause = FruFixtures.Cause(fixture);
        Assert.That(cause.Mechanic, Is.EqualTo(mechanic));
        Assert.That(cause.Summary, Does.Contain(says));
        Assert.That(cause.AtFault, Has.Count.EqualTo(named));
    }

    // It breaks on an attack nobody can keep off it, 19 seconds after the one that shouldn't have reached it.
    [Test]
    public void A_broken_crystal_goes_back_to_whoever_brought_an_attack_to_it()
    {
        var cause = FruFixtures.Cause("fru-crystal");
        Assert.That(cause.Summary, Does.StartWith("The crystal broke because").And.Contain("Dark Eruption"));
        Assert.That(cause.AtFault, Has.Count.EqualTo(1));
        Assert.That(cause.Evidence[1].T - cause.T, Is.EqualTo(19).Within(0.5));
    }

    [TestCase("fru-morn-afah-health", "health was 5.3% apart")]
    [TestCase("fru-p4-enrage", "Absolute Zero went off")]
    public void What_the_log_ties_to_no_single_player_blames_nobody(string fixture, string says)
    {
        var cause = FruFixtures.Cause(fixture);
        Assert.That(cause.Summary, Does.Contain(says));
        Assert.That(cause.AtFault, Is.Empty);
    }

    [TestCase("fru-akh-morn-both", "The bosses had let go of them when they died")]
    [TestCase("fru-akh-morn-died-earlier", "had taken Morn Afah alone")]
    public void Both_bosses_on_one_tank_goes_back_to_how_the_other_lost_theirs(string fixture, string because)
    {
        var cause = FruFixtures.Cause(fixture);
        Assert.That(cause.Summary, Does.Contain("Both bosses were attacking"));
        Assert.That(cause.Detail, Does.Contain(because));
        Assert.That(cause.Summary, Does.Not.Contain(cause.AtFault.Single().Name));
    }

    // Everyone lived through Darklit Dragonsong, and the player lost in Crystallize Time was raised.
    [TestCase("fru-morn-afah-health", "Darklit Dragonsong")]
    [TestCase("fru-crystallize-sloppy-but-fine", "Crystallize Time")]
    public void What_the_party_recovered_from_is_not_blamed_for_a_later_wipe(string fixture, string mechanic)
        => Assert.That(FruFixtures.Findings(fixture).Where(f => f.Confidence >= Confidence.Likely).Select(f => f.Mechanic), Has.None.EqualTo(mechanic));
}
