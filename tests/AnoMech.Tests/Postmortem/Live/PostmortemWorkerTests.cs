using System.Collections.Concurrent;
using AnoMech.Postmortem.Live;

namespace AnoMech.Tests.Postmortem.Live;

public class PostmortemWorkerTests
{

    private LogWriter log = null!;
    private ConcurrentQueue<PullReport> reports = null!;
    private PostmortemWorker worker = null!;

    [SetUp]
    public void SetUp()
    {
        log = new();
        reports = [];
        worker = new(configured => new(configured == "" ? null : configured, false), reports.Enqueue, _ => { }, TimeSpan.FromMilliseconds(5));
    }

    [TearDown]
    public void TearDown()
    {
        worker.Dispose();
        log.Dispose();
    }

    private void Update(bool inDuty, bool? enabled = null, string? folder = null) => worker.Update(new(enabled, folder ?? log.Folder, inDuty));

    private static void Eventually(Func<bool> condition) => Assert.That(SpinWait.SpinUntil(condition, 5000), Is.True);

    [Test]
    public void PublishesPullsOfTheDutyThePlayerIsIn()
    {
        log.Zone(0, LogWriter.Duty);
        Update(inDuty: false);
        Eventually(() => worker.Status.State == LogState.Idle);
        Update(inDuty: true);
        Eventually(() => worker.Status.State == LogState.Following);
        log.Pull(10, victim: 2);
        Eventually(() => reports.Count == 1);
    }

    [Test]
    public void APullEndedByLeavingIsStillReported()
    {
        log.Zone(0, LogWriter.Duty);
        Update(inDuty: true);
        Eventually(() => worker.Status.State == LogState.Following);
        Update(inDuty: false);
        log.Pull(10, victim: 2);
        Eventually(() => reports.Count == 1);
    }

    [Test]
    public void SaysWhyNothingIsRead()
    {
        Update(inDuty: true, folder: "");
        Eventually(() => worker.Status.State == LogState.NoFolder);
        Assert.That(worker.Status.IsProblem);
        Update(inDuty: true, enabled: false);
        Eventually(() => worker.Status.State == LogState.Off);
        File.Delete(Directory.GetFiles(log.Folder).Single());
        Update(inDuty: true);
        Eventually(() => worker.Status.State == LogState.NoLog);
    }

    [Test]
    public void AFolderThatAppearsDuringTheDutyIsPickedUp()
    {
        log.Zone(0, LogWriter.Duty);
        string? found = null;
        using var waiting = new PostmortemWorker(_ => new(Volatile.Read(ref found), false), reports.Enqueue, _ => { }, TimeSpan.FromMilliseconds(5));
        waiting.Update(new(null, "", true));
        Eventually(() => waiting.Status.State == LogState.NoFolder);
        Volatile.Write(ref found, log.Folder);
        Eventually(() => waiting.Status.State == LogState.Following);
    }

    [Test]
    public void SurvivesTheLogBeingDeleted()
    {
        log.Zone(0, LogWriter.Duty);
        Update(inDuty: true);
        Eventually(() => worker.Status.State == LogState.Following);
        File.Delete(Directory.GetFiles(log.Folder).Single());
        Eventually(() => worker.Status.State is LogState.Failed or LogState.NoLog);
        log.NewFile("20260102");
        log.Zone(0, LogWriter.Duty);
        Eventually(() => worker.Status.State == LogState.Following);
    }

    [Test]
    public void AnalysesAFileOnRequestWithoutTouchingTheLiveList()
    {
        log.Zone(0, LogWriter.Duty);
        log.Pull(10, victim: 2);
        log.Pull(100, victim: 3);
        var path = Directory.GetFiles(log.Folder).Single();
        worker.Analyse(path, name => name == "Somebody Else");
        Eventually(() => worker.File is { Done: true });
        Assert.That(worker.File!.Pulls, Has.Count.EqualTo(2));
        Assert.That(worker.File.Pulls[0].Names.Plain("Player 1", false), Is.EqualTo("Player 1 (PLD)"), "another player's log");
        Assert.That(reports, Is.Empty);
        worker.Analyse(path + "x", _ => true);
        Eventually(() => worker.File is { Done: true, Error: "File not found." });
    }

    [Test]
    public void StopsPromptly()
    {
        Update(inDuty: true);
        var since = DateTime.UtcNow;
        worker.Dispose();
        Assert.That(DateTime.UtcNow - since, Is.LessThan(TimeSpan.FromSeconds(2)));
        Update(inDuty: true);
    }
}
