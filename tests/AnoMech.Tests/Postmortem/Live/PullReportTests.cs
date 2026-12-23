using AnoMech.Core.Game.Party;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Live;

namespace AnoMech.Tests.Postmortem.Live;

public class PullReportTests
{
    private static PullReport Fixture(string name, PartySetup? setup = null) => LogWriter.ReadFixture(name, setup).Single();

    [Test]
    public void SaysWhatTheMistakeWasAndWhatItBroke()
    {
        var line = Fixture("tele-sleep-overlap", new("Mana")).Chat.Single();
        Assert.That(line, Does.Match(@"^2:53 Tele-trouncing: Player \d stood too close to Player \d, .*\. Player \d was confused and should have walked .*\.$"));
        Assert.That(Fixture("tele-sleep-overlap").Chat.Single(), Does.StartWith("2:53 Tele-trouncing: Most likely: ").And.Contain("(assuming Yan)"));
    }

    [Test]
    public void ADeliberateResetGetsOneShortLine()
        => Assert.That(Fixture("Reset").Chat, Is.EqualTo(new[] { "0:05 Reset: The party jumped off the platform together to restart. Everyone was still up when the first one jumped, and the log doesn't show why." }));

    [Test]
    public void AnUnexplainedWipeGetsOneHonestLineWithTheFirstDeath()
        => Assert.That(Fixture("KilledByConfusedAlly").Chat.Single(),
            Does.Match(@"^Not sure what caused this\. First death: Player \d was killed at 3:00 by Player \d, who was confused and attacking the party\.$"));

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
            "First death: Player 3 was knocked out by Boss at 2:00.",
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
        Assert.That(names.Plain("Player 1 and Player 5", false), Is.EqualTo("Player 1 (you) and Player 5 (PLD)"));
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
        Assert.That(tally.Select(t => (t.Name, string.Join(",", t.Pulls.Select(p => p.Number)))), Is.EqualTo(new[] { ("Forsaken", "2,4"), ("Trine", "1") }));
    }

    [Test]
    public void TheTallyCountsAPullForEveryoneWhoLostItAndKeepsPhasesInOrder()
    {
        PullReport Ended(int number, string phase, params string[] who) => new() { Names = new([], 0), Start = DateTimeOffset.UnixEpoch, Number = number, Title = "", Headline = "", CauseOf = "x", Wiped = true, Phase = phase, Culprits = who };
        PullReport[] pulls = [Ended(1, "Phase 3", "A", "B"), Ended(2, "Phase 1", "B"), Ended(3, "Phase 3"), Ended(4, "Phase 3")];
        string Text(Grouping by) => string.Join(" ", PullReport.Tally(pulls, by).Select(t => $"{t.Name}:{string.Join(",", t.Pulls.Select(p => p.Number))}"));
        Assert.That(Text(Grouping.Player), Is.EqualTo("B:1,2 A:1 Nobody in particular:3,4"));
        Assert.That(Text(Grouping.Phase), Is.EqualTo("Phase 1:2 Phase 3:1,3,4"));
    }

    [Test]
    public void TheJobFollowsOneMentionAndAPossessiveOnlyWhenThereIsNoOther()
    {
        var names = new PlayerNames(Pull().Party, 0x10000001);
        Assert.That(names.Plain("Player 2's arrow hit Player 3, and Player 3 fell on Player 1.", false), Is.EqualTo("Player 2 (PLD)'s arrow hit Player 3 (PLD), and Player 3 fell on Player 1 (you)."));
        Assert.That(names.Plain("Player 5's arrow hit Player 3. Player 5 was late.", false), Is.EqualTo("Player 5's arrow hit Player 3 (PLD). Player 5 (PLD) was late."));
        Assert.That(names.Shared("Player 5's arrow missed, and Player 5's stack too.", false), Is.EqualTo("Player 5 (PLD)'s arrow missed, and Player 5's stack too."));
        Assert.That(names.Plain("Player 5's arrow missed.", true), Is.EqualTo("D1's arrow missed."));
    }

    [Test]
    public void ChatNamesWhoeverIsBlamedEvenWhenTheSentenceDoesNot()
    {
        var pull = Pull();
        var finding = Finding(pull, 118, "x", 5) with { Summary = "Player 2 was left without a stack", AtFault = [pull.Party[1], pull.Party[4]] };
        var report = PullReport.From(Judge.Decide(pull, [finding]), 0);
        Assert.That(report.Names.Plain(report.Chat[0], false), Is.EqualTo("1:58 Mechanic x: Player 2 (PLD) was left without a stack. Blamed on: Player 5 (PLD)."));
        Assert.That(PullReport.From(Judge.Decide(pull, [Finding(pull, 118, "x", 5)]), 0).Chat[0], Does.Not.Contain("Blamed on"));
    }

    [Test]
    public void EachDeathSaysHowMuchWasTooMuchAndWhatWasUp()
    {
        var death = Fixture("black-hole-slap-crust").Deaths[0].Text;
        Assert.That(death, Is.EqualTo("Player 3 died to Shocking Impact: 195,877 damage on 117,230 of 226,458 HP, 78,647 too much. Up: Galvanize. Shield: 27,174."));
    }

    [Test]
    public void SharedLinesNeverSayYou()
    {
        var names = new PlayerNames(Pull().Party, 0x10000001);
        Assert.That(names.Plain("Player 1 hit Player 2.", false), Is.EqualTo("Player 1 (you) hit Player 2 (PLD)."));
        Assert.That(names.Shared("Player 1 hit Player 2.", false), Is.EqualTo("Player 1 hit Player 2 (PLD)."));
        Assert.That(names.Shared("Player 1 hit Player 2.", true), Is.EqualTo("MT hit ST."));
    }
}
