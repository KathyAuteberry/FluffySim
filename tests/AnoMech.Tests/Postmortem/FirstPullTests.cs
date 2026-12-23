using AnoMech.Postmortem;
using AnoMech.Tests.Postmortem.Live;

namespace AnoMech.Tests.Postmortem;

public class FirstPullTests
{
    private const string Start = "800375D2|40000001|00|00|00|00";
    private LogWriter log = null!;

    [SetUp] public void SetUp() => log = new();
    [TearDown] public void TearDown() => log.Dispose();

    private bool[] First() => PullReader.ReadAll(Directory.GetFiles(log.Folder).Single(), t => t == LogWriter.Duty).Select(p => p.First).ToArray();

    [Test]
    public void OnlyTheFirstPullOfEachInstanceIs()
    {
        foreach (var t in new[] { 0, 500 })
        {
            log.Zone(t, LogWriter.Duty);
            log.Line(33, t + 7, Start);
            log.Pull(t + 10, victim: 3);
            log.Pull(t + 100, victim: 3);
        }
        Assert.That(First(), Is.EqualTo(new[] { true, false, true, false }));
    }

    [Test]
    public void ALogThatBeginsInTheMiddleOfAnInstanceCannotTell()
    {
        log.Zone(0, LogWriter.Duty);
        log.Pull(10, victim: 3);
        Assert.That(First(), Is.EqualTo(new[] { false }));
    }

    [Test]
    public void AWipeWithoutCombatCountsAsAPull()
    {
        log.Zone(0, LogWriter.Duty);
        log.Line(33, 7, Start);
        log.Wipe(20);
        log.Pull(60, victim: 3);
        Assert.That(First(), Is.EqualTo(new[] { false }));
    }

    [Test]
    public void AnInstanceSeenStartingSaysNothingAboutTheNext()
    {
        log.Zone(0, LogWriter.Duty);
        log.Line(33, 7, Start);
        log.Zone(100, LogWriter.Duty);
        log.Pull(110, victim: 3);
        Assert.That(First(), Is.EqualTo(new[] { false }));
    }
}
