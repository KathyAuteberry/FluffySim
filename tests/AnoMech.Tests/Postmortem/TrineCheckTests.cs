using System.IO.Compression;
using AnoMech.Core.Game.Party;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Checks.Dmu;
using AnoMech.Postmortem.Log;

namespace AnoMech.Tests.Postmortem;

public sealed class TrineCheckTests
{
    [Test]
    public void A_player_away_from_the_party_who_dies_to_a_wing_buster_is_named()
    {
        var finding = Findings("trine-away-from-party").Single();

        Assert.That(finding.AtFault.Select(m => m.Role), Is.EqualTo(new PartyRole?[] { PartyRole.RegenHealer }));
        Assert.That(finding.Summary, Does.Contain("away from the party"));
        Assert.That(finding.Detail, Does.Contain("east triangle"));
    }

    [Test]
    public void An_enrage_that_no_death_explains_is_the_cause_and_blames_nobody()
    {
        var verdict = Analyzer.Run(Load("trine-enrage"));

        Assert.That(verdict.Cause!.Mechanic, Is.EqualTo("Enrage"));
        Assert.That(verdict.Cause.AtFault, Is.Empty);
        Assert.That(verdict.Others.Single(f => f.Mechanic == "Ultimate Embrace").AtFault, Is.Empty);
    }

    // A healer stood across the arena from the party and lived.
    [Test]
    public void A_sloppy_passage_that_worked_reports_nothing() => Assert.That(Findings("trine-sloppy-but-fine"), Is.Empty);

    [Test]
    public void A_clean_passage_reports_nothing() => Assert.That(Findings("trine-clean"), Is.Empty);

    private static List<Finding> Findings(string fixture)
    {
        var pull = Load(fixture);
        Analyzer.Run(pull);
        Assert.That(TrineWaves.Read(pull)!.Waves.Select(w => w.Triangles.Count), Is.EqualTo(new[] { 3, 1, 3 }));
        return new TrineCheck().Check(new PullContext(pull, _ => null)).ToList();
    }

    private static Pull Load(string fixture)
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
