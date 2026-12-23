using AnoMech.Core.Game.Party;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Live;

namespace AnoMech.Tests.Postmortem.Live;

public class PullReportTests
{
    private static PullReport Fixture(string name) => LogWriter.ReadFixture(name).Single();

    [Test]
    public void SaysWhatTheMistakeWasAndWhatItBroke()
    {
        var line = Fixture("SleptWhileConfused").Chat.Single();
        Assert.That(line, Does.Match(@"^2:53 Tele-trouncing: Player \d and Player \d stood too close, .*\. Player \d was confused and should have walked .*\.$"));
    }

    [Test]
    public void ADeliberateResetGetsOneShortLine()
        => Assert.That(Fixture("Reset").Chat, Is.EqualTo(new[] { "Looks like a reset: nobody was killed by a mechanic." }));

    [Test]
    public void AnUnexplainedWipeGetsOneHonestLineWithTheFirstDeath()
        => Assert.That(Fixture("KilledByConfusedAlly").Chat.Single(),
            Does.Match(@"^Not sure what caused this\. First death at 3:00: Player \d died to an attack by Player \d, who was confused \(650,094 damage with 295,799 HP left\)\.$"));

    private static Pull Pull(Outcome outcome = Outcome.Wipe)
    {
        var pull = new Pull { Index = 4, Territory = 1363, Start = DateTimeOffset.UnixEpoch, Outcome = outcome, Length = 200, WipeAt = outcome == Outcome.Wipe ? 197 : null };
        for (var i = 1; i <= 8; i++) pull.Party.Add(new() { Id = 0x10000000u + (uint)i, Name = $"Player {i}", Job = 19, Role = (PartyRole)(i - 1) });
        pull.Deaths.Add(new(120, 0x10000003, 0x40000001, "Boss"));
        return pull;
    }

    private static Finding Finding(Pull pull, double t, string key, int who, params string[] leadsTo) => new(t, $"Mechanic {key}", $"Player {who} did {key}")
    {
        AtFault = [pull.Party[who - 1]], Victims = [0x10000003], Confidence = Confidence.Certain, Impact = Impact.Kills, Until = t + 40, Key = key, LeadsTo = leadsTo,
    };

    [Test]
    public void FollowUpLinesLinkTheMistakeToTheDeathAndNameASecondCause()
    {
        var pull = Pull();
        var harmless = Finding(pull, 20, "unrelated", 6) with { Until = 30 };
        var verdict = Judge.Decide(pull, [Finding(pull, 60, "first", 1, "second"), Finding(pull, 90, "second", 2), Finding(pull, 100, "other", 5), harmless]);
        Assert.That(PullReport.From(verdict, 0).Chat, Is.EqualTo(new[]
        {
            "1:00 Mechanic first: Player 1 did first.",
            "This led to Mechanic second at 1:30: Player 2 did second.",
            "Would also have wiped you, 1:40 Mechanic other: Player 5 did other.",
            "First death at 2:00: Player 3 died to Boss.",
        }));
    }

    [Test]
    public void NeverMoreThanFourLines()
    {
        var pull = Pull();
        var verdict = Judge.Decide(pull, Enumerable.Range(0, 7).Select(i => Finding(pull, 90 + i, $"m{i}", i + 1)).ToList());
        Assert.That(PullReport.From(verdict, 0).Chat, Has.Count.EqualTo(4));
    }

    [Test]
    public void WhatGoesWrongAfterTheFirstDeathIsNotCalledACause()
    {
        var pull = Pull();
        pull.Deaths.Add(new(140, 0x10000003, 0x40000001, "Boss"));
        var verdict = Judge.Decide(pull, [Finding(pull, 118, "first", 1), Finding(pull, 130, "later", 2)]);
        Assert.That(PullReport.From(verdict, 0).Chat, Has.Count.EqualTo(1));
    }

    [TestCase(Outcome.Clear)]
    public void AClearSaysNothingEvenWithDeaths(Outcome outcome)
    {
        var pull = Pull(outcome);
        var report = PullReport.From(Judge.Decide(pull, [Finding(pull, 100, "x", 1)]), 0);
        Assert.That(report.Chat, Is.Empty);
        Assert.That(report.Wiped, Is.False);
    }

    [Test]
    public void LikelyCausesAreWordedAsLikely()
    {
        var pull = Pull();
        var report = PullReport.From(Judge.Decide(pull, [Finding(pull, 118, "x", 1) with { Confidence = Confidence.Likely }]), 0);
        Assert.That(report.Headline, Is.EqualTo("Most likely: Player 1 did x."));
    }

    [Test]
    public void RolesReplaceNamesAndTheReaderIsMarked()
    {
        var names = new PlayerNames(Pull().Party, 0x10000001);
        Assert.That(names.Plain("Player 1 and Player 5 met Player 10.", true), Is.EqualTo("MT (you) and D1 met Player 10."));
        Assert.That(names.Plain("Player 1 and Player 5", false), Is.EqualTo("Player 1 (you) and Player 5"));
        Assert.That(names.Split("Player 1 fell", false)[0], Is.EqualTo(new TextPart("Player 1 (you)", true, true)));
    }

    [Test]
    public void PlayersWithoutAKnownRoleAreShownByJobAndNamesakesAreNotToldApart()
    {
        Member[] party = [new() { Id = 1, Name = "A B", Job = 24 }, new() { Id = 2, Name = "C D", Job = 24 }, new() { Id = 3, Name = "E F", Job = 34 }, new() { Id = 4, Name = "E F", Job = 19 }];
        var names = new PlayerNames(party, 3);
        Assert.That(names.Plain("A B, C D, E F", true), Is.EqualTo("WHM 1, WHM 2, SAM/PLD"));
        Assert.That(names.Plain("E F", false), Is.EqualTo("E F"));
    }

    [Test]
    public void TheTallyPutsTheMostFrequentCauseFirstAndLeavesOutPullsWithoutOne()
    {
        PullReport Ended(string cause, int number) => new() { Names = new([], 0), Start = DateTimeOffset.UnixEpoch, Number = number, Title = "", Headline = "", CauseOf = cause };
        var tally = PullReport.Tally([Ended("Trine", 1), Ended("Forsaken", 2), Ended("", 3), Ended("Forsaken", 4)]);
        Assert.That(tally.Select(t => (t.Mechanic, string.Join(",", t.Pulls.Select(p => p.Number)))), Is.EqualTo(new[] { ("Forsaken", "2,4"), ("Trine", "1") }));
    }

    [Test]
    public void SharedLinesNeverSayYou()
    {
        var names = new PlayerNames(Pull().Party, 0x10000001);
        Assert.That(names.Plain("Player 1 hit Player 2.", false), Is.EqualTo("Player 1 (you) hit Player 2."));
        Assert.That(names.Shared("Player 1 hit Player 2.", false), Is.EqualTo("Player 1 hit Player 2."));
        Assert.That(names.Shared("Player 1 hit Player 2.", true), Is.EqualTo("MT hit ST."));
    }
}
