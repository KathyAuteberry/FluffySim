using AnoMech.Core.Game.Party;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Live;
using AnoMech.Postmortem.Log;
using AnoMech.Postmortem.Stats;
using AnoMech.Tests.Postmortem.Live;

namespace AnoMech.Tests.Postmortem.Stats;

public class RecordStoreTests
{
    private string folder = "";
    private string File => Path.Combine(folder, "raid-record.json");

    [SetUp] public void SetUp() => folder = Directory.CreateTempSubdirectory("fluffysim-record-").FullName;
    [TearDown] public void TearDown() => Directory.Delete(folder, true);

    private RecordStore Open(List<string>? warnings = null) => new(File, m => warnings?.Add(m));

    [Test]
    public async Task WhatWasSavedIsThereNextTime()
    {
        using (var store = Open()) await store.Change(b => b.IAm(new(ulong.MaxValue, "My Self", "Atomos")));
        using var next = Open();
        Assert.That(await next.Ask(b => b.Get(ulong.MaxValue)?.FullName), Is.EqualTo("My Self@Atomos"));
        Assert.That(Directory.GetFiles(folder), Has.Length.EqualTo(1));
    }

    [Test]
    public async Task ABrokenFileIsSetAsideNotOverwritten()
    {
        System.IO.File.WriteAllText(File, "{ \"People\": [");
        var warnings = new List<string>();
        using (var store = Open(warnings)) await store.Change(b => b.IAm(new(1, "My Self", "Atomos")));
        Assert.That(warnings, Has.Count.EqualTo(1));
        Assert.That(System.IO.File.ReadAllText(Directory.GetFiles(folder, "*.broken-*").Single()), Is.EqualTo("{ \"People\": ["));
    }

    [TestCase("{\"Version\":99}")]
    [TestCase("{\"Version\":99,\"People\":{\"1\":\"kept another way\"},\"Pulls\":\"elsewhere\"}")]
    public async Task AFileFromANewerVersionIsLeftAlone(string newer)
    {
        System.IO.File.WriteAllText(File, newer);
        using (var store = Open())
        {
            await store.Change(b => b.IAm(new(1, "My Self", "Atomos")));
            Assert.That(store.Problem, Is.Not.Empty);
        }
        Assert.That(System.IO.File.ReadAllText(File), Is.EqualTo(newer));
    }

    [TestCase("{ \"People\": [ \"Alex Example\"")]
    [TestCase("{\"Version\":99,\"People\":\"Alex Example\"}")]
    public async Task ForgettingEveryoneLeavesNoNamesInAnyCopy(string unreadable)
    {
        var other = Path.Combine(folder, "FluffySim.json");
        System.IO.File.WriteAllText(other, "kept");
        System.IO.File.WriteAllText(File, unreadable);
        using (var store = Open())
        {
            await store.ForgetEveryone();
            await store.Change(b => b.IAm(new(1, "My Self", "Atomos")));
            Assert.That(store.Problem, Is.Empty);
        }
        Assert.That(Directory.GetFiles(folder), Is.EquivalentTo(new[] { File, other }));
        Assert.That(System.IO.File.ReadAllText(File), Does.Contain("My Self").And.Not.Contain("Alex Example"));
    }

    [Test]
    public async Task ARecordFromBeforeDetailsIsKeptAndGainsThem()
    {
        System.IO.File.WriteAllText(File, """{"Version":1,"NextId":3,"People":[{"Id":1,"Name":"My Self","World":"Atomos","Me":true},{"Id":2,"Name":"Alex Example","World":"Ramuh"}],"Pulls":[{"Start":"2026-01-01T12:00:00+00:00","Territory":1363,"Party":[1,2],"Verdict":{"People":[2],"Sharers":1},"Correction":{"People":[],"Sharers":0}}]}""");
        using (var store = Open()) await store.Change(b => b.IAm(new(9, "My Self", "Atomos")));
        using var next = Open();
        Assert.That(await next.Ask(b => (b.Version, b.Pulls.Count, b.Pulls[0].Detail, b.Pulls[0].Correction!.Sharers)), Is.EqualTo((RecordBook.CurrentVersion, 1, (PullDetail?)null, 0)));
    }

    [Test]
    public async Task OlderLogsAreCountedOnceAndOnlyWhenIRecordedThem()
    {
        using var log = new LogWriter();
        log.Zone(0, LogWriter.Duty, world: "Atomos");
        log.Pull(10, victim: 3);
        log.Pull(100, victim: 3);
        using var store = Open();
        using var import = new LogImport(store, "1", _ => { });

        import.Start(log.Folder);
        await import.Completion;
        Assert.That(import.Progress, Has.Property("Added").EqualTo(0).And.Property("Finished").True);
        Assert.That(import.Progress!.Others, Is.EqualTo(new Dictionary<string, int> { [$"{LogWriter.Name(1)}@Atomos"] = 2 }));

        await store.Change(b => b.IAm(new(0, LogWriter.Name(1), "Atomos")));
        import.Start(log.Folder);
        await import.Completion;
        Assert.That(import.Progress, Has.Property("Added").EqualTo(2));
        import.Start(log.Folder);
        await import.Completion;
        Assert.That(import.Progress, Has.Property("Added").EqualTo(0).And.Property("Updated").EqualTo(2));
        Assert.That(await store.Ask(b => (b.Pulls.Count, b.Pulls[0].Party.Count, b.People.Count(p => p.Me))), Is.EqualTo((2, 8, 1)));
        var headline = await store.Ask(b => b.Pulls[0].Detail!.Headline);
        Assert.That(headline, Does.Contain("{").And.Not.Contain(LogWriter.Name(3)));
    }

    [Test]
    public async Task ReadingAgainRemovesSimulatedPullsAndKeepsCorrectionsOnRealOnes()
    {
        using var log = new LogWriter();
        log.Zone(0, LogWriter.Duty, world: "Atomos");
        log.Pull(10, victim: 3);
        log.Zone(200, LogWriter.Duty, world: "Atomos");
        log.SimulatedPull(210, victim: 3);
        using var store = Open();
        using var import = new LogImport(store, "2", _ => { });
        await store.Change(b => b.IAm(new(0, LogWriter.Name(1), "Atomos")));
        import.Start(log.Folder);
        await import.Completion;
        Assert.That(import.Progress, Has.Property("Added").EqualTo(1).And.Property("Removed").EqualTo(0));

        // As an earlier version left it: the simulated pull on record, with somebody known from nowhere else.
        await store.Change(b =>
        {
            var real = b.Pulls.Single();
            b.Correct(real.Start, real.Territory, []);
            b.People.Add(new() { Id = 99, Name = "Bot Only", World = "Atomos" });
            var simulated = real.Start.AddSeconds(200);
            b.Pulls.Add(new() { Start = simulated, Territory = real.Territory, Party = [.. real.Party, 99] });
            b.Correct(simulated, real.Territory, [99]);
            return true;
        });
        import.Start(log.Folder);
        await import.Completion;
        Assert.That(import.Progress, Has.Property("Removed").EqualTo(1).And.Property("Updated").EqualTo(1));
        Assert.That(await store.Ask(b => (b.Pulls.Count, b.Pulls[0].Correction?.Sharers, b.Pulls[0].Party.Count, b.People.Count)), Is.EqualTo((1, (int?)0, 8, 8)));
    }

    [Test]
    public async Task ReadingAgainJudgesALivePullByTheSetupItWasPlayedWith()
    {
        var played = new PartySetup("Mana", PartyRole.OffTank, TrineVersion.Old);
        using var log = new LogWriter();
        log.Zone(0, LogWriter.Duty, world: "Atomos");
        log.Pull(10, victim: 3);
        log.Pull(100, victim: 3);
        var reports = new List<PullReport>();
        var feed = new PullFeed(_ => played);
        foreach (var line in new LogTail(Directory.GetFiles(log.Folder).Single()).Read())
            if (feed.Feed(line) is { } report) reports.Add(report);

        using (var store = Open())
        {
            await store.Change(b => b.IAm(new(9, LogWriter.Name(1), "Atomos")));
            await store.Change(b => b.Take(PullFacts.Of(reports[0])!, "1", new Dictionary<uint, Identity>()));
            using var import = new LogImport(store, "2", _ => { });
            import.Start(log.Folder);
            await import.Completion;
            Assert.That(import.Progress, Has.Property("Added").EqualTo(1).And.Property("Updated").EqualTo(1));
        }
        using var next = Open();
        var pulls = await next.Ask(b => b.Pulls.Select(p => (p.Setup, p.JudgedBy, Again: b.SetupOf(p.Start, p.Territory))).ToList());
        Assert.That(pulls, Is.EqualTo(new[] { (played, "2", played), ((PartySetup?)null, "2", new PartySetup()) }));
    }
}
