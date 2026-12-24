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

    // Both had left the middle, but the melee was farther out than the tank who was still on the way.
    [Test]
    public void Whoever_draws_the_far_buster_into_the_party_is_named_with_the_tank_who_was_late()
    {
        var pull = Load("trine-far-buster-lured");
        Analyzer.Run(pull, new("Mana"));
        var melee = pull.Party.Where(m => m.IsMelee).ToList();
        var near = pull.HitsOf(0xBACF).First(h => pull.Get(h.Target)!.IsTank).Target;
        foreach (var member in pull.Party)
            member.Role = member.IsTank ? member.Id == near ? PartyRole.MainTank : PartyRole.OffTank : member.IsMelee ? member == melee[0] ? PartyRole.MeleeDpsA : PartyRole.MeleeDpsB : member.Role;
        var finding = new TrineCheck().Check(new PullContext(pull, "Mana")).Single(f => f.Mechanic == "Wings of Destruction");

        Assert.That(finding.AtFault, Has.Count.EqualTo(2));
        Assert.That(finding.AtFault.Count(m => m.IsMelee), Is.EqualTo(1));
        Assert.That(finding.AtFault.Count(m => m.Role == PartyRole.OffTank), Is.EqualTo(1));
        Assert.That(finding.Confidence, Is.EqualTo(Confidence.Certain));

        // Which tank belongs where, and where the party waits, is Mana's own.
        Assert.That(new TrineCheck().Check(new PullContext(pull, "Elemental")).Single(f => f.Mechanic == "Wings of Destruction").AtFault, Is.Empty);
    }

    [Test]
    public void An_enrage_that_no_death_explains_is_the_cause_and_blames_nobody()
    {
        var verdict = Analyzer.Run(Load("trine-enrage"), new("Mana"));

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
        Analyzer.Run(pull, new("Mana"));
        Assert.That(TrineWaves.Read(pull)!.Waves.Select(w => w.Triangles.Count), Is.EqualTo(new[] { 3, 1, 3 }));
        return new TrineCheck().Check(new PullContext(pull, "Mana")).ToList();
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
