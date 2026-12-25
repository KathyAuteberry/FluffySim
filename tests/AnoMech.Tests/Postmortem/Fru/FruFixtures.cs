using System.IO.Compression;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Checks.Fru;
using AnoMech.Postmortem.Log;

namespace AnoMech.Tests.Postmortem.Fru;

internal static class FruFixtures
{
    public static Finding Cause(string fixture)
    {
        var verdict = Analyzer.Run(Load(fixture));
        Assert.That(verdict.Cause, Is.Not.Null);
        return verdict.Cause!;
    }

    // Everything the fight's own checks say about a pull, before the judge picks from it.
    public static List<Finding> Findings(string fixture, bool recoversAtOnce = false)
    {
        var pull = Load(fixture);
        Analyzer.Run(pull);
        pull.RecoversAtOnce |= recoversAtOnce;
        return typeof(FruResetCheck).Assembly.GetTypes().Where(t => t.Namespace == typeof(FruResetCheck).Namespace && !t.IsAbstract && typeof(IMechanicCheck).IsAssignableFrom(t))
            .SelectMany(t => ((IMechanicCheck)Activator.CreateInstance(t)!).Check(Analyzer.Context(pull))).ToList();
    }

    public static Pull Load(string fixture)
    {
        var path = Path.GetTempFileName();
        try
        {
            using (var packed = new GZipStream(File.OpenRead(Path.Combine(TestContext.CurrentContext.TestDirectory, "Postmortem", "Fixtures", fixture + ".log.gz")), CompressionMode.Decompress))
            using (var plain = File.Create(path)) packed.CopyTo(plain);
            return PullReader.ReadAll(path, _ => true).Single();
        }
        finally { File.Delete(path); }
    }
}
