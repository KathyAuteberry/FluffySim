using AnoMech.Postmortem.Live;
using Newtonsoft.Json;

namespace AnoMech.Tests.Postmortem.Live;

public class LogFolderTests
{
    private string root = "";

    [SetUp] public void SetUp() => root = Directory.CreateTempSubdirectory("fluffysim-folder-").FullName;
    [TearDown] public void TearDown() => Directory.Delete(root, true);

    private string Dir(string name) => Directory.CreateDirectory(Path.Combine(root, name)).FullName;

    private string Iinact(string folder, bool writes = true)
    {
        var path = Path.Combine(root, "IINACT.json");
        File.WriteAllText(path, JsonConvert.SerializeObject(new { LogFilePath = folder, WriteLogFile = writes }));
        return path;
    }

    [Test]
    public void AConfiguredFolderWinsAndATypoIsNotHidden()
    {
        var (mine, theirs) = (Dir("mine"), Dir("theirs"));
        Assert.That(LogFolder.Find(mine, Iinact(theirs), root).Path, Is.EqualTo(mine));
        Assert.That(LogFolder.Find(mine + "x", Iinact(theirs), root).Path, Is.Null);
    }

    [Test]
    public void IinactsFolderIsUsedAndItsWriteSwitchReported()
    {
        var folder = Dir("logs");
        Assert.That(LogFolder.Find("", Iinact(folder, writes: false), root), Is.EqualTo(new LogFolder(folder, true)));
    }

    [Test]
    public void FallsBackToIinactsDefaultFolder()
    {
        Assert.That(LogFolder.Find("", null, root).Path, Is.Null);
        var standard = Dir("IINACT");
        Assert.That(LogFolder.Find("", Iinact(Path.Combine(root, "gone")), root).Path, Is.EqualTo(standard));
        var broken = Path.Combine(root, "broken.json");
        File.WriteAllText(broken, "{");
        Assert.That(LogFolder.Find("", broken, root).Path, Is.EqualTo(standard));
    }

    [Test]
    public void LogsAreOrderedByTheDayInTheirName()
    {
        foreach (var name in new[] { "Network_30307_20260102.log", "Network_30400_20251231.log", "Network_30305_20260103.log", "other.log" })
            File.WriteAllText(Path.Combine(root, name), "");
        Assert.That(LogFolder.Logs(root).Select(Path.GetFileName),
            Is.EqualTo(new[] { "Network_30400_20251231.log", "Network_30307_20260102.log", "Network_30305_20260103.log" }));
    }
}
