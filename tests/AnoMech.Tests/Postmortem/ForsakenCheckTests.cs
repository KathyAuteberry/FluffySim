using System.IO.Compression;
using AnoMech.Core.Game.Party;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Checks.Dmu;
using AnoMech.Postmortem.Log;

namespace AnoMech.Tests.Postmortem;

public sealed class ForsakenCheckTests
{
    [TestCase("forsaken-empty-tower-filled", "went to the left tower instead of the right one", "RegenHealer")]
    [TestCase("forsaken-baiter-away", "was out of place, so ", "RegenHealer")]
    [TestCase("forsaken-stack-holder-away", "had the stack and was too far from", "CasterDps")]
    public void The_one_out_of_place_is_named_and_not_who_it_happened_to(string fixture, string says, string role)
    {
        var cause = Cause(fixture);

        Assert.That(cause.AtFault.Select(m => m.Role.ToString()), Is.EqualTo(new[] { role }));
        Assert.That(cause.Summary, Does.Contain(says).And.Contain(cause.AtFault[0].Name));
    }

    [Test]
    public void A_double_hit_with_everyone_in_place_names_nobody()
    {
        var cause = Cause("forsaken-close-call");

        Assert.That(cause.AtFault, Is.Empty);
        Assert.That(cause.Detail, Does.Contain("close call"));
    }

    [Test]
    public void An_exploded_tower_names_the_player_who_was_due_in_it()
    {
        var cause = Cause("forsaken-missed-tower");

        Assert.That(cause.AtFault.Select(m => m.Role), Is.EqualTo(new PartyRole?[] { PartyRole.RegenHealer }));
        Assert.That(cause.Summary, Does.Contain("did not take the left tower"));
        Assert.That(cause.Confidence, Is.EqualTo(Confidence.Certain));
    }

    [Test]
    public void Two_players_in_each_others_places_are_both_named()
    {
        var cause = Cause("forsaken-swapped-places");

        Assert.That(cause.AtFault.Select(m => m.Role), Is.EquivalentTo(new PartyRole?[] { PartyRole.OffTank, PartyRole.CasterDps }));
        Assert.That(cause.Summary, Does.Contain("in each other's places"));
    }

    [Test]
    public void A_player_caught_by_the_clone_cleave_is_the_cause_and_later_sets_follow_from_it()
    {
        var verdict = Analyzer.Run(Load("forsaken-clone-cleave"), new("Mana"));

        Assert.That(verdict.Cause!.AtFault.Select(m => m.Job), Is.EqualTo(new[] { 39 }));
        Assert.That(verdict.Cause.Summary, Does.Contain("All Things Ending"));
        Assert.That(verdict.Cause.Detail, Does.Contain("One step south-east was enough"));
        Assert.That(verdict.Cause.Detail, Does.Contain("stood nearest to the clone").And.Not.Contain($"{verdict.Cause.AtFault.Single().Name} stood nearest"));
        Assert.That(verdict.Chain.Skip(1), Is.Not.Empty);
        Assert.That(verdict.Chain.Skip(1).SelectMany(f => f.AtFault), Is.Empty);
    }

    [Test]
    public void Spells_left_over_at_the_end_lead_back_to_the_set_that_failed()
    {
        var verdict = Analyzer.Run(Load("forsaken-leftover"), new("Mana"));

        Assert.That(verdict.Cause!.Summary, Does.Contain("All Things Ending"));
        Assert.That(verdict.Chain[^1].Summary, Does.Contain("still held spells when Forsaken ended"));
    }

    [Test]
    public void The_left_tower_is_the_one_that_takes_the_cone_in_odd_sets()
    {
        foreach (var wave in ForsakenWaves.Read(Load("forsaken-clean"), mana: true).Where(w => w.Index % 2 == 0))
        {
            var shapes = wave.Towers.ToDictionary(t => wave.Side(t.At), t => t.Soakers.Select(id => wave.Shapes[id]));
            Assert.That(shapes["left"], Is.EquivalentTo(new[] { ForsakenShape.Stack, ForsakenShape.Cone }));
            Assert.That(shapes["right"], Is.EquivalentTo(new[] { ForsakenShape.Stack, ForsakenShape.Circle }));
        }
    }

    // One soaker stood over 6y from the usual spot and everyone lived.
    [Test]
    public void A_sloppy_passage_that_worked_reports_nothing() => Assert.That(Findings("forsaken-sloppy-but-fine"), Is.Empty);

    [Test]
    public void A_clean_passage_reports_nothing() => Assert.That(Findings("forsaken-clean"), Is.Empty);

    private static Finding Cause(string fixture)
    {
        var verdict = Analyzer.Run(Load(fixture), new("Mana"));
        Assert.That(verdict.Cause, Is.Not.Null);
        return verdict.Cause!;
    }

    private static List<Finding> Findings(string fixture)
    {
        var pull = Load(fixture);
        Analyzer.Run(pull, new("Mana"));
        Assert.That(ForsakenWaves.Read(pull, mana: true).Count(w => w.Jobs.Count == 8), Is.EqualTo(8));
        return new ForsakenCheck().Check(new PullContext(pull, "Mana")).ToList();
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
