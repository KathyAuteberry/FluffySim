using System.IO.Compression;
using AnoMech.Core.Game.Party;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Log;

namespace AnoMech.Tests.Postmortem;

public sealed class TeleTrouncingCheckTests
{
    [Test]
    public void Two_arrows_about_equally_misplaced_name_both_players()
        => Assert.That(P1Fixtures.Cause("tele-arrows-both-off").AtFault, Has.Count.EqualTo(2));

    [Test]
    public void Sleep_reaching_a_confused_player_blames_only_the_one_off_their_spot()
    {
        var cause = Cause("tele-sleep-overlap");

        Assert.That(cause.AtFault.Select(m => m.Role), Is.EqualTo(new PartyRole?[] { PartyRole.OffTank }));
        Assert.That(cause.Summary, Does.Contain("the sleep meant for"));
        Assert.That(cause.Impact, Is.EqualTo(Impact.Wipes));
    }

    [Test]
    public void Two_arrows_that_cancel_blame_the_misplaced_one()
    {
        var cause = Cause("tele-arrows-cancelled");

        Assert.That(cause.AtFault.Select(m => m.Job), Is.EqualTo(new[] { 34 }));
        Assert.That(cause.Summary, Does.Contain("both arrows vanished"));
    }

    [Test]
    public void A_confused_player_running_the_wrong_way_blames_whoever_was_out_of_place()
    {
        var cause = Cause("tele-wrong-way");

        Assert.That(cause.AtFault.Select(m => m.Role), Is.EqualTo(new PartyRole?[] { PartyRole.RegenHealer }));
        Assert.That(cause.Summary, Does.Contain("off position for the confusion"));
    }

    [Test]
    public void An_arrow_dropped_next_to_someone_blames_the_one_who_dropped_it()
    {
        var cause = Cause("tele-arrow-stolen");

        Assert.That(cause.AtFault.Select(m => m.Role), Is.EqualTo(new PartyRole?[] { PartyRole.MeleeDpsA }));
        Assert.That(cause.Confidence, Is.EqualTo(Confidence.Certain));
        Assert.That(cause.Summary, Does.Contain("dropped an arrow too close to"));
    }

    [Test]
    public void A_trap_stack_out_of_reach_blames_the_holder_who_stood_too_far_out()
    {
        var cause = Cause("tele-trap-short");

        Assert.That(cause.AtFault.Select(m => m.Role), Is.EqualTo(new PartyRole?[] { PartyRole.ShieldHealer }));
        Assert.That(cause.Mechanic, Is.EqualTo("Double-trouble Trap"));
    }

    [Test]
    public void The_last_mystery_magic_names_the_gaze_and_the_spread()
    {
        var findings = Findings("tele-last-mystery-magic");

        Assert.That(findings, Has.Count.EqualTo(2));
        Assert.That(findings[0].AtFault.Select(m => m.Role), Is.EquivalentTo(new PartyRole?[] { PartyRole.CasterDps, PartyRole.RegenHealer }));
        Assert.That(findings[0].Summary, Does.Contain("did not look at Ave Maria"));
        Assert.That(findings[1].AtFault.Select(m => m.Role), Is.EqualTo(new PartyRole?[] { PartyRole.MeleeDpsB }));
        Assert.That(findings[1].Victims, Has.Count.EqualTo(2));
    }

    [Test]
    public void A_clean_passage_reports_nothing() => Assert.That(Findings("tele-clean"), Is.Empty);

    // Both of the off tank's arrows are over 7y from their spots and one is never ridden, but nobody died.
    [Test]
    public void A_sloppy_passage_that_worked_reports_nothing() => Assert.That(Findings("tele-sloppy-but-fine"), Is.Empty);

    private static Finding Cause(string fixture)
    {
        var verdict = Analyzer.Run(Load(fixture), new("Mana"));
        Assert.That(verdict.Cause, Is.Not.Null);
        return verdict.Cause!;
    }

    private static List<Finding> Findings(string fixture)
    {
        var verdict = Analyzer.Run(Load(fixture), new("Mana"));
        return verdict.Chain.Concat(verdict.Others).Concat(verdict.Suspect is { } s ? [s] : [])
            .Where(f => f.Mechanic is "Tele-trouncing" or "Double-trouble Trap" or "Last Mystery Magic" or "End of phase 1").OrderBy(f => f.T).ToList();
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
