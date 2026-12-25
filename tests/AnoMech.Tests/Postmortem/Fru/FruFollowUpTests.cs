using AnoMech.Postmortem;

namespace AnoMech.Tests.Postmortem.Fru;

// What only follows from an earlier mistake, or was done on purpose, is nobody's mistake.
public sealed class FruFollowUpTests
{
    [Test]
    public void Puddles_that_land_in_the_party_after_a_death_are_left_out()
    {
        var verdict = Analyzer.Run(FruFixtures.Load("fru-puddles-after-a-death"));
        Assert.That(verdict.Cause!.Summary, Does.EndWith("stood in one of the Luminous Hammer puddles"));
        Assert.That(verdict.Others.Where(f => f.Summary.Contains("puddle")), Is.Empty);
    }

    [Test]
    public void One_player_taking_morn_afah_alone_is_not_what_ended_the_pull()
        => Assert.That(FruFixtures.Cause("fru-morn-afah-taken-alone").Mechanic, Is.EqualTo("Enrage"));

    [Test]
    public void Those_who_jump_after_the_first_one_are_not_named_for_falling()
    {
        var verdict = Analyzer.Run(FruFixtures.Load("fru-jumping-one-by-one"));
        Assert.That(verdict.Cause!.Key, Is.EqualTo(Judge.ResetKey));
        Assert.That(verdict.Others.Where(f => f.Mechanic == "Fall"), Is.Empty);
    }
}
