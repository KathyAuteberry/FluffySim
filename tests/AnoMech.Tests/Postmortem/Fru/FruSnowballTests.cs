using AnoMech.Postmortem;
using AnoMech.Postmortem.Live;
using AnoMech.Postmortem.Stats;

namespace AnoMech.Tests.Postmortem.Fru;

public sealed class FruSnowballTests
{
    private const string Snowball = "fru-water-snowball";

    private static Verdict Verdict(string fixture) => Analyzer.Run(FruFixtures.Load(fixture));

    // Raises were accepted before the next deaths were reported, but the hits behind those had landed while somebody was still down.
    [Test]
    public void A_party_that_never_got_back_on_its_feet_wiped_to_its_first_mistake()
    {
        var verdict = Verdict(Snowball);
        Assert.That(verdict.Cause!.Summary, Does.EndWith("was hit by both stacks"));
        Assert.That(verdict.Cause.AtFault.Single().Job, Is.EqualTo(40));
        Assert.That(verdict.AlsoDecisive, Is.Empty);
    }

    [Test]
    public void The_chat_tells_in_one_line_how_it_went_on()
    {
        var chat = PullReport.From(Verdict(Snowball), 0).Chat;
        Assert.That(chat, Has.Count.EqualTo(2));
        Assert.That(chat[1], Does.StartWith("It never recovered: ").And.EndsWith("Darklit Dragonsong started with only 7 players at 10:37."));
    }

    [Test]
    public void An_enrage_is_called_one_when_the_pull_ends_in_it()
        => Assert.That(Verdict("fru-snowball-to-enrage").Aftermath, Is.EqualTo("It never recovered: the enrage (Paradise Lost) started with only 6 players at 18:26."));

    [Test]
    public void An_enrage_needs_no_story_after_it()
    {
        var verdict = Verdict("fru-ice-veil-enrage");
        Assert.That(verdict.Cause!.Mechanic, Is.EqualTo("Enrage"));
        Assert.That(verdict.Aftermath, Is.Empty);
    }

    [Test]
    public void Taking_a_short_stack_alone_is_told_as_a_favour_and_never_held_against_anyone()
    {
        var verdict = Verdict(Snowball);
        var alone = verdict.TakenAlone.Single();
        Assert.That(alone.Who.Job, Is.EqualTo(33));
        Assert.That(alone.Spared, Has.Count.EqualTo(2));
        Assert.That(verdict.Aftermath, Does.Contain($"{alone.Who.Name} took Dark Water III alone at 9:40 to spare the others"));
        Assert.That(verdict.Others.Concat(verdict.Chain).Where(f => f.Confidence >= Confidence.Likely).SelectMany(f => f.AtFault), Has.None.EqualTo(alone.Who));
        Assert.That(PullFacts.Of(verdict, 0).AtFault, Has.None.EqualTo(alone.Who.Id));
    }

    [TestCase("fru-water-short")]
    [TestCase("fru-water-pair")]
    [TestCase("fru-water-dying")]
    [TestCase("fru-darklit-waters")]
    public void A_short_stack_without_that_evidence_says_nothing_about_intent(string fixture)
        => Assert.That(Verdict(fixture).TakenAlone, Is.Empty);

    // Somebody had only just been raised, but the chains of others broke for a reason of their own.
    [Test]
    public void An_unrelated_mistake_soon_after_a_raise_is_the_cause_itself()
    {
        var verdict = Verdict("fru-darklit-after-raise");
        Assert.That(verdict.Cause!.Summary, Does.StartWith("The chains were too short"));
        Assert.That(verdict.Aftermath, Is.Empty);
    }

    [Test]
    public void Coming_over_from_the_other_group_for_a_lightning_cone_is_named()
    {
        var cause = FruFixtures.Cause("fru-faith-walked-in");
        Assert.That(cause.AtFault.Single().Job, Is.EqualTo(19));
        Assert.That(cause.Summary, Does.Contain("came over from the other group and was one of the three closest"));
        Assert.That(cause.Detail, Does.Contain("only 2.6y from the middle"));
        Assert.That(cause.Victims, Has.Count.EqualTo(4));
        Assert.That(cause.Summary + cause.Detail, Does.Not.Contain("3 players"));
    }
}
