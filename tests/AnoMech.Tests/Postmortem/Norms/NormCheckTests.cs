using System.IO;
using System.IO.Compression;
using System.Text.Json;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Norms;

namespace AnoMech.Tests.Postmortem.Norms;

public sealed class NormCheckTests
{
    [Test]
    public void A_sleep_that_hit_two_players_stands_out_without_a_rule_for_it()
    {
        var pull = Read("norms-sleep-overlap");
        var first = NormCheck.Check(pull, NormCheck.Deviations(PullDigest.Of(pull), NormSet.For(1363)!).ToList()).First();

        Assert.That(first.Mechanic, Is.EqualTo("Idyllic Will"));
        Assert.That(first.Summary, Does.StartWith("normally hits 1 player per cast, but this one hit 2"));
        Assert.That(first.Victims, Has.Count.EqualTo(2));
        Assert.That(first.AtFault, Is.Empty);
        Assert.That(first.Confidence, Is.EqualTo(Confidence.Possible));
        Assert.That(first.T, Is.LessThan(Judge.Collapse(pull)!.T));
    }

    [Test]
    public void A_mechanic_check_covering_the_moment_replaces_what_the_norms_say()
    {
        var verdict = Analyzer.Run(Read("norms-sleep-overlap"), new("Mana"));

        Assert.That(verdict.Cause?.FromNorms, Is.False);
        Assert.That(verdict.Others.Append(verdict.Suspect).Where(f => f is { FromNorms: true }), Is.Empty);
    }

    [Test]
    public void A_clean_passage_raises_nothing()
        => Assert.That(NormCheck.Deviations(PullDigest.Of(Read("norms-clean")), NormSet.For(1363)!), Is.Empty);

    [TestCase(1363u), TestCase(1238u)]
    public void Shipped_norms_survive_being_written_again(uint territory)
    {
        var norms = NormSet.For(territory)!;
        Assert.That(NormSet.Format(NormSet.Parse(NormSet.Format(norms))), Is.EqualTo(NormSet.Format(norms)));
        Assert.That(norms.Moments, Is.Not.Empty);
    }

    [TestCase("1:100", 2, true)]
    [TestCase("1:90,2:10", 2, false, Description = "seen too often to be odd")]
    [TestCase("1:5", 2, false, Description = "too few pulls to know")]
    [TestCase("1:98,2:2", 2, false, Description = "clean pulls get away with it")]
    [TestCase("1:98,2:2/9", 2, true, Description = "a few got away with it, most did not")]
    [TestCase("6:98,3:2/9", 2, true, Description = "even further from normal than what already kills")]
    [TestCase("6:100", 6, false)]
    public void A_count_is_odd_only_when_clean_pulls_agree_and_practically_never_show_it(string counts, int value, bool odd)
        => Assert.That(JsonSerializer.Deserialize<Tally>($"\"{counts}\"")!.IsOdd(value), Is.EqualTo(odd));

    private static Pull Read(string fixture)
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
