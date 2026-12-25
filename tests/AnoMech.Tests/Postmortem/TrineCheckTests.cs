using System.IO.Compression;
using System.Numerics;
using AnoMech.Scenarios;
using AnoMech.Core.Game.Party;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Checks.Dmu;
using AnoMech.Postmortem.Log;
using AnoMech.Scenarios.DmuNative.Trine;

namespace AnoMech.Tests.Postmortem;

public sealed class TrineCheckTests
{
    [Test]
    public void A_burst_that_hits_someone_running_for_the_edge_is_no_mistake()
    {
        var verdict = P1Fixtures.Run("trine-while-leaving");
        Assert.That(verdict.Others.Append(verdict.Cause).Where(f => f?.Mechanic == "Trine"), Is.Empty);
    }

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
        var pull = Seated("trine-far-buster-lured");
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

    // The party stood in the southernmost triangle and the tanks went to the northernmost one.
    [Test]
    public void The_old_version_is_recognised_by_how_the_party_stands()
    {
        var pull = Seated("trine-far-buster-lured");
        var (trine, t) = Moment(pull);
        var spots = TrineSpots.Of(new(pull, "Mana"), trine, t)!;
        var old = TrineSpots.Of(new(pull, "Mana", TrineVersion.Old), trine, t)!;

        Assert.That(PerRole.All.Select(spots), Is.EqualTo(PerRole.All.Select(old)));
        Assert.That(pull.Party.Count(m => Vector2.Distance(pull.At(m.Id, t)!.Value.At, old(m.Role!.Value)) > TrineSpots.Spread(m.Role!.Value)), Is.LessThanOrEqualTo(1));
    }

    [Test]
    public void The_new_version_is_recognised_by_how_the_party_stands()
    {
        var pull = Seated("trine-clean");
        var (trine, t) = Moment(pull);
        Assert.That(PerRole.All.Select(TrineSpots.Of(new(pull, "Mana"), trine, t)!), Is.EqualTo(PerRole.All.Select(TrineSpots.Of(new(pull, "Mana", TrineVersion.New), trine, t)!)));
    }

    [TestCase(null)]
    [TestCase(TrineVersion.Old)]
    public void A_far_buster_in_the_old_version_is_blamed_on_who_drew_it_and_not_on_the_new_spots(TrineVersion? version)
    {
        var finding = new TrineCheck().Check(new(Seated("trine-far-buster-lured"), "Mana", version)).Single(f => f.Mechanic == "Wings of Destruction");

        Assert.That(finding.Summary, Does.Contain("drew the far wing buster and brought it into the party"));
        Assert.That(finding.Detail, Does.Not.Contain("belonged"));
    }

    // Three stand by the new version and three by the old one.
    [Test]
    public void A_party_split_between_the_versions_has_no_spots_unless_the_version_is_known()
    {
        var pull = Seated("trine-far-buster-lured");
        var (trine, t) = Moment(pull);
        var now = TrineSpots.Of(new(pull, "Mana", TrineVersion.New), trine, t)!;
        foreach (var member in pull.Party.Where(m => !m.IsTank).Take(3).Concat(pull.Party.Where(m => m.IsTank).Take(1)))
            pull.Tracks[member.Id] = [(t - 1, now(member.Role!.Value), 0f), (t + 1, now(member.Role!.Value), 0f)];

        Assert.That(TrineSpots.Of(new(pull, "Mana"), trine, t), Is.Null);
        Assert.That(TrineSpots.Of(new(pull, "Mana", TrineVersion.Old), trine, t), Is.Not.Null);
    }

    // Nobody is near any spot, but the party's triangle is the same in both versions.
    [Test]
    public void Where_both_versions_agree_the_party_is_judged_even_when_the_version_is_unclear()
    {
        var pull = new Pull { Index = 1, Territory = 1363, Start = DateTimeOffset.UnixEpoch };
        var outer = DmuTrineLayout.Outer;
        var trine = new TrineWaves(0, [(16, [outer[3], outer[4], outer[5]]), (18, [outer[0]]), (20, [outer[1], outer[2], DmuTrineLayout.Centre(true)])]);

        Assert.That(TrineSpots.Of(new(pull, "Mana"), trine, 20)!(PartyRole.RegenHealer), Is.EqualTo(outer[3].Centre));
    }

    [Test]
    public void Outside_mana_there_are_no_spots()
    {
        var pull = Seated("trine-far-buster-lured");
        var (trine, t) = Moment(pull);
        Assert.That(TrineSpots.Of(new(pull, "Elemental"), trine, t), Is.Null);
        Assert.That(TrineSpots.Of(new(pull), trine, t), Is.Null);
    }

    // North to south in the first set decides, so the eastern triangle comes before the western one.
    [Test]
    public void The_old_version_sends_the_tanks_north_and_the_others_south()
    {
        var outer = DmuTrineLayout.Outer;
        var pull = new Pull { Index = 1, Territory = 1363, Start = DateTimeOffset.UnixEpoch };
        TrineTriangle[] Pick(params int[] at) => [.. at.Select(i => outer[i])];
        var (east, southEast, west) = (outer[1], outer[2], outer[4]);
        var trine = new TrineWaves(0, [(16, Pick(1, 2, 4)), (18, Pick(0)), (20, [.. Pick(3, 5), DmuTrineLayout.Centre(true)])]);
        var spots = TrineSpots.Of(new(pull, "Mana", TrineVersion.Old), trine, 20)!;

        Assert.That(spots(PartyRole.RegenHealer), Is.EqualTo(southEast.Centre));
        Assert.That(Vector2.Distance(Vector2.Normalize(spots(PartyRole.OffTank)), Vector2.Normalize(east.Centre)), Is.LessThan(0.01f));
        Assert.That(spots(PartyRole.MainTank).Length(), Is.LessThan(spots(PartyRole.OffTank).Length()));
        Assert.That(west.Centre.Y, Is.GreaterThan(east.Centre.Y));
    }

    // The fixtures start too late to show which tank and which melee is which.
    private static Pull Seated(string fixture)
    {
        var pull = Load(fixture);
        Analyzer.Run(pull, new("Mana"));
        var melee = pull.Party.Where(m => m.IsMelee).ToList();
        var near = pull.HitsOf(0xBACF).First(h => pull.Get(h.Target)!.IsTank).Target;
        foreach (var member in pull.Party)
            member.Role = member.IsTank ? member.Id == near ? PartyRole.MainTank : PartyRole.OffTank : member.IsMelee ? member == melee[0] ? PartyRole.MeleeDpsA : PartyRole.MeleeDpsB : member.Role;
        return pull;
    }

    private static (TrineWaves Trine, double T) Moment(Pull pull) => (TrineWaves.Read(pull)!, pull.HitsOf(0xBACF).Min(h => h.T));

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
