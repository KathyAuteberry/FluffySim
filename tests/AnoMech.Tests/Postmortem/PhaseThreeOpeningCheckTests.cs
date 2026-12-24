using System.IO.Compression;
using System.Numerics;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Checks.Dmu.PhaseThreeOpening;

namespace AnoMech.Tests.Postmortem;

public sealed class PhaseThreeOpeningCheckTests
{
    [Test]
    public void Facing_the_wrong_way_for_Vacuum_Wave_is_blamed_for_everything_that_followed()
    {
        var findings = Findings("vacuum-wave-fall", out var pull);
        var verdict = Judge.Decide(pull, findings);
        var cause = verdict.Cause!;

        Assert.That(cause.Mechanic, Is.EqualTo("Vacuum Wave"));
        Assert.That(cause.AtFault.Select(m => m.Job), Is.EqualTo(new uint[] { 34 }));
        Assert.That(cause.Confidence, Is.EqualTo(Confidence.Certain));
        Assert.That(verdict.Chain.Select(f => f.Mechanic), Is.EqualTo(new[] { "Vacuum Wave", "Limit Cut", "Thunder III" }));
        Assert.That(verdict.Chain.Skip(1).SelectMany(f => f.AtFault), Is.Empty);
        Assert.That(verdict.Chain[1].Victims.Select(id => pull.Get(id)!.Job), Is.EquivalentTo(new uint[] { 19, 23 }));
    }

    [Test]
    public void An_unmitigated_Tsunami_names_nobody_and_explains_the_Cyclones()
    {
        var findings = Findings("tsunami", out var pull);
        var verdict = Judge.Decide(pull, findings);

        Assert.That(verdict.Cause!.Mechanic, Is.EqualTo("Tsunami"));
        Assert.That(verdict.Cause.AtFault, Is.Empty);
        Assert.That(verdict.Cause.Evidence[0].Text, Does.Contain("with Seraphic Veil up"));
        Assert.That(verdict.Chain.Select(f => f.Mechanic), Is.EqualTo(new[] { "Tsunami", "Cyclone", "Cyclone" }));
    }

    [Test]
    public void A_clean_passage_reports_nothing() => Assert.That(Findings("clean", out _), Is.Empty);

    [Test]
    public void A_tank_far_from_the_stack_is_not_mentioned_when_nobody_died()
    {
        var findings = Findings("sloppy-but-fine", out var pull);
        var secondSet = pull.Hits.Last(h => h.Action is 0xBAF3 or 0xBAF6).T;
        var tanks = pull.Party.Where(m => m.IsTank).Select(m => pull.At(m.Id, secondSet)!.Value.At).ToList();

        Assert.That(Vector2.Distance(tanks[0], tanks[1]), Is.GreaterThan(8));
        Assert.That(findings, Is.Empty);
    }

    private static List<Finding> Findings(string name, out Pull pull)
    {
        pull = Load(name);
        return new PhaseThreeOpeningCheck().Check(new PullContext(pull, _ => null)).ToList();
    }

    private static Pull Load(string name)
    {
        var path = Path.GetTempFileName();
        try
        {
            using (var packed = new GZipStream(File.OpenRead(Path.Combine(TestContext.CurrentContext.TestDirectory, "Postmortem", "Fixtures", $"p3-opening-{name}.log.gz")), CompressionMode.Decompress))
            using (var plain = File.Create(path)) packed.CopyTo(plain);
            return PullReader.ReadAll(path, _ => true).Single();
        }
        finally { File.Delete(path); }
    }
}
