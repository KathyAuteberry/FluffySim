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

    [Test]
    public async Task AFileFromANewerVersionIsLeftAlone()
    {
        const string newer = "{\"Version\":99}";
        System.IO.File.WriteAllText(File, newer);
        using (var store = Open())
        {
            await store.Change(b => b.IAm(new(1, "My Self", "Atomos")));
            Assert.That(store.Problem, Is.Not.Empty);
        }
        Assert.That(System.IO.File.ReadAllText(File), Is.EqualTo(newer));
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

        import.Start(log.Folder, new Dictionary<Type, string>());
        await import.Completion;
        Assert.That(import.Progress, Has.Property("Added").EqualTo(0).And.Property("Finished").True);
        Assert.That(import.Progress!.Others, Is.EqualTo(new Dictionary<string, int> { [$"{LogWriter.Name(1)}@Atomos"] = 2 }));

        await store.Change(b => b.IAm(new(0, LogWriter.Name(1), "Atomos")));
        import.Start(log.Folder, new Dictionary<Type, string>());
        await import.Completion;
        Assert.That(import.Progress, Has.Property("Added").EqualTo(2));
        import.Start(log.Folder, new Dictionary<Type, string>());
        await import.Completion;
        Assert.That(import.Progress, Has.Property("Added").EqualTo(0).And.Property("Updated").EqualTo(2));
        Assert.That(await store.Ask(b => (b.Pulls.Count, b.Pulls[0].Party.Count, b.People.Count(p => p.Me))), Is.EqualTo((2, 8, 1)));
    }
}
