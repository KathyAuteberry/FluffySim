using System.IO.Compression;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Log;

namespace AnoMech.Tests.Postmortem;

internal static class P1Fixtures
{
    public static Finding Cause(string fixture)
    {
        var verdict = Run(fixture);
        Assert.That(verdict.Cause, Is.Not.Null);
        return verdict.Cause!;
    }

    public static Verdict Run(string fixture)
    {
        var path = Path.GetTempFileName();
        try
        {
            using (var packed = new GZipStream(File.OpenRead(Path.Combine(TestContext.CurrentContext.TestDirectory, "Postmortem", "Fixtures", fixture + ".log.gz")), CompressionMode.Decompress))
            using (var plain = File.Create(path)) packed.CopyTo(plain);
            return Analyzer.Run(PullReader.ReadAll(path, _ => true).Single());
        }
        finally { File.Delete(path); }
    }
}
