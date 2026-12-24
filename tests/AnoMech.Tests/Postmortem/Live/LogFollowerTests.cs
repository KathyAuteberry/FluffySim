using AnoMech.Postmortem.Log;
using AnoMech.Postmortem.Live;

namespace AnoMech.Tests.Postmortem.Live;

public class LogFollowerTests
{
    private LogWriter log = null!;

    [SetUp] public void SetUp() => log = new();
    [TearDown] public void TearDown() => log.Dispose();

    private static List<PullReport> Poll(LogFollower follower) => follower.Poll(CancellationToken.None).ToList();

    [Test]
    public void ReportsAWipeBeforeCombatEndsAndOnlyOnce()
    {
        var follower = log.Follower();
        log.Zone(0, LogWriter.Duty);
        log.Party(0);
        Poll(follower);
        log.Open(10);
        for (var i = 1; i <= 8; i++) log.Hit(10 + i, i, damage: 1);
        log.Hit(30, 3);
        log.Death(31, 3);
        log.Wipe(40);
        log.Line(260, 40.05, "1|0|0|1");
        log.Death(41.02, 5, killer: "");
        Assert.That(Poll(follower), Is.Empty);
        log.Line(37, 41.5, "nothing");
        var report = Poll(follower).Single();
        Assert.That(report.Headline, Does.Contain("Player 3 died to Strike"));
        log.Line(260, 43, "0|0|1|0");
        log.Line(260, 50, "1|0|1|0");
        Assert.That(Poll(follower), Is.Empty);
    }

    [Test]
    public void CombatFlagStillUpAfterTheWipeDoesNotOpenAnotherPull()
    {
        var follower = log.Follower();
        log.Zone(0, LogWriter.Duty);
        Poll(follower);
        log.Open(10);
        log.Hit(11, 1);
        log.Wipe(20);
        log.Line(260, 21.5, "1|1|1|1");
        log.CombatEnds(21.6);
        log.Pull(60, victim: 2);
        Assert.That(Poll(follower).Select(r => r.Title.Split(" · ")[0]), Is.EqualTo(new[] { "Pull 1", "Pull 2" }));
    }

    [Test]
    public void JoiningMidPullReadsThatPullFromItsStart()
    {
        // The party was formed before the duty, so its line comes before the zone's.
        log.Party(0);
        log.Zone(5, LogWriter.Duty);
        log.Pull(10, victim: 2);
        log.Open(100);
        for (var i = 1; i <= 8; i++) log.Hit(100 + i, i, damage: 1);
        log.Hit(110, 7);
        log.Death(111, 7);
        var follower = log.Follower();
        Assert.That(Poll(follower), Is.Empty);
        log.Wipe(120);
        log.CombatEnds(120.05);
        var report = Poll(follower).Single();
        Assert.Multiple(() =>
        {
            Assert.That(report.Title, Does.StartWith("Pull 2 ").And.Contain("0:20"));
            Assert.That(report.Headline, Does.Contain("Player 7"));
            Assert.That(report.Names.Plain("Player 1", true), Does.EndWith("(you)"));
            Assert.That(report.Names.Plain("Player 9", true), Is.EqualTo("Player 9"), "not in the party");
        });
    }

    [Test]
    public void PullsFinishedBeforeJoiningAreNotReported()
    {
        log.Zone(0, LogWriter.Duty);
        log.Pull(10, victim: 2);
        var follower = log.Follower();
        Assert.That(Poll(follower), Is.Empty);
        log.Pull(100, victim: 4);
        Assert.That(Poll(follower).Single().Headline, Does.Contain("Player 4"));
    }

    [Test]
    public void FollowsTheNextDaysFileWithinAPull()
    {
        var follower = log.Follower();
        log.Zone(0, LogWriter.Duty);
        log.Open(10);
        for (var i = 1; i <= 8; i++) log.Hit(10 + i, i, damage: 1);
        Poll(follower);
        log.Hit(30, 6);
        log.NewFile("20260102");
        log.Death(31, 6);
        log.Wipe(40);
        log.CombatEnds(40.05);
        Assert.That(Poll(follower).Single().Headline, Does.Contain("Player 6 died to Strike"));
        Assert.That(follower.File, Does.EndWith("20260102.log"));
    }

    [Test]
    public void JoiningAfterMidnightTakesTheZoneFromTheOlderFile()
    {
        log.Zone(0, LogWriter.Duty);
        log.NewFile("20260102");
        log.Line(37, 5, "nothing");
        var follower = log.Follower();
        Poll(follower);
        log.Pull(10, victim: 2);
        Assert.That(Poll(follower).Single().Headline, Does.Contain("Player 2"));
    }

    [Test]
    public void OtherZonesAreIgnored()
    {
        var follower = log.Follower();
        log.Zone(0, LogWriter.Elsewhere);
        Poll(follower);
        log.Pull(10, victim: 2);
        Assert.That(Poll(follower), Is.Empty);
    }

    [Test]
    public void ALineWrittenInTwoPartsIsReadOnce()
    {
        var follower = log.Follower();
        log.Zone(0, LogWriter.Duty);
        log.Open(10);
        log.Hit(11, 2, damage: 1);
        log.Hit(12, 2);
        var death = log.Text(25, 13, "10000002|Player 2|40000001|Boss");
        log.Raw(death[..20]);
        Poll(follower);
        log.Raw(death[20..]);
        log.Wipe(20);
        log.CombatEnds(20.05);
        Assert.That(Poll(follower).Single().Headline, Does.Contain("Player 2 died to Strike at 0:03"));
    }

    [Test]
    public void GarbageLinesDoNotStopTheLog()
    {
        var follower = log.Follower();
        log.Raw("not a log line\n99999999999|x|y\n|||\n");
        log.Zone(0, LogWriter.Duty);
        Poll(follower);
        log.Raw(log.Text(21, 5, "short"));
        log.Pull(10, victim: 2);
        Assert.That(Poll(follower), Has.Count.EqualTo(1));
    }

    [Test]
    public void AnEmptyFolderIsPolledUntilALogAppears()
    {
        File.Delete(Directory.GetFiles(log.Folder).Single());
        var follower = log.Follower();
        Assert.That(Poll(follower), Is.Empty);
        Assert.That(follower.File, Is.Null);
        log.NewFile("20260103");
        log.Zone(0, LogWriter.Duty);
        Poll(follower);
        Assert.That(follower.File, Does.EndWith("20260103.log"));
    }

    [Test]
    public void SimulatedPullsAreLeftOutAndEachVisitIsItsOwnInstance()
    {
        using var log = new LogWriter();
        log.Zone(0, LogWriter.Duty);
        log.Open(5);
        log.Hit(8, 1);
        log.Death(9, 1);
        log.CombatEnds(30);
        log.Zone(60, LogWriter.Elsewhere);
        log.Zone(100, LogWriter.Duty);
        log.Pull(110, 1);
        log.Pull(200, 2);
        log.Zone(300, LogWriter.Elsewhere);
        log.Zone(400, LogWriter.Duty);
        log.Pull(410, 3);
        log.Line(1, 500, "84|Zone");

        var feed = new PullFeed(_ => null);
        var reports = new List<PullReport>();
        foreach (var line in new LogTail(Directory.GetFiles(log.Folder).Single()).Read())
            if (feed.Feed(line) is { } report) reports.Add(report);

        Assert.That(reports.Select(r => r.Number), Is.EqualTo(new[] { 1, 2, 3 }));
        Assert.That(reports[0].Entered, Is.EqualTo(reports[1].Entered).And.LessThan(reports[2].Entered));
        Assert.That(reports.Select(r => r.Duty), Is.All.EqualTo("Zone"));
    }
}
