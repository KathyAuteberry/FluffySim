using AnoMech.Postmortem;
using AnoMech.Postmortem.Checks.Dmu;
using AnoMech.Tests.Postmortem.Live;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Tests.Postmortem;

public sealed class GivingUpTests
{
    [Test]
    public void Damage_down_comes_from_the_attack_that_spared_everyone_without_it()
        => Assert.That(P1Fixtures.Cause("blizzard-beside-gravitas").Mechanic, Is.EqualTo("Blizzard III Blowout"));

    [Test]
    public void APartyThatRestartsOverADamageDownNamesWhoGotItAndFromWhat()
    {
        var verdict = P1Fixtures.Run("p1-restart-after-damage-down");

        Assert.That(verdict.Cause!.AtFault.Select(m => m.Name), Is.EqualTo(new[] { "Player 2" }));
        Assert.That(verdict.Cause.Mechanic, Is.EqualTo("Blizzard III Blowout"));
        Assert.That(verdict.Cause.Detail, Does.StartWith("The Blizzard Kefka showed was "));
        Assert.That(verdict.Chain.Select(f => f.Key), Does.Contain(Judge.ResetKey));
    }

    [Test]
    public void TwoAreasOnePartyFailedAtDifferentTimesAreEachToldWithTheirs()
    {
        const uint player = 0x10000001, boss = 0x40000001;
        var pull = new Pull { Index = 1, Territory = 1363, Start = DateTimeOffset.UnixEpoch, Outcome = Outcome.Wipe, WipeAt = 70, Length = 70 };
        pull.Party.Add(new() { Id = player, Name = "Player 1", Job = 19 });
        pull.Party.Add(new() { Id = player + 1, Name = "Player 2", Job = 24 });
        foreach (var (target, t, action) in new[] { (player, 37.0, ActionId.BlizzardShown), (player + 1, 53.0, ActionId.BlizzardHidden) })
        {
            pull.Hits.Add(new(t - 0.5, 1, boss, "Kefka", action, "Blizzard III Blowout", target, 0, 1, HitKind.Damage, 1000, 100_000, 100_000, null, null, 0));
            pull.Statuses.Add(new(0xB5F, "Damage Down", target, boss, "Kefka", t, 180, 0));
        }

        Assert.That(GivingUp.Explain(pull, 60, 70)!.Detail, Is.EqualTo("At 0:37, the Blizzard Kefka showed was real. At 0:53, the Blizzard Kefka showed was a lie, so the gaps in it were dangerous."));
    }

    [TestCase("ダメージ低下", true, false)]
    [TestCase("Damage Down", true, false)]
    [TestCase("被魔法ダメージ増加", false, true)]
    [TestCase("斬属性耐性低下［強］", false, true)]
    [TestCase("Magic Vulnerability Up", false, true)]
    [TestCase("被ダメージ低下", false, false)]
    public void DebuffsAreRecognisedInJapaneseLogsToo(string name, bool damageDown, bool vulnerability)
    {
        Assert.That(GivingUp.IsDamageDown(new(1, name, 1, 1, "", 0, 0, 0)), Is.EqualTo(damageDown));
        Assert.That(DeathCause.IsVulnerability(name), Is.EqualTo(vulnerability));
    }

    [TestCase(5, true)]
    [TestCase(1, false)]
    public void ARestartAfterAPullTooSoonSaysWhoPulled(double early, bool named)
    {
        using var log = new LogWriter();
        log.Zone(0, LogWriter.Duty);
        log.Line(268, 10, $"{LogWriter.Id(3)}|002C|15|00|{LogWriter.Name(3)}");
        log.Line(21, 24 - early, $"{LogWriter.Id(4)}|{LogWriter.Name(4)}|1D6D|Provoke|40000001|Boss|0|0|{string.Join('|', Enumerable.Repeat("0", 14))}|100|100|10000|10000|||100|100|0|0|100|100|10000|10000|||100|100|0|0|00000001|0|1");
        log.Open(25 - early);
        for (var i = 1; i <= 8; i++) log.Hit(26 - early + i * 0.1, i, damage: 1);
        for (var i = 1; i <= 8; i++) log.Death(33 + i * 0.3, i, killer: "");
        log.Wipe(36);
        log.CombatEnds(36.05);
        var cause = Analyzer.Run(PullReader.ReadAll(Directory.GetFiles(log.Folder).Single(), t => t == LogWriter.Duty).Single()).Cause;

        Assert.That(cause?.Mechanic == "Early pull", Is.EqualTo(named));
        if (named) Assert.That(cause!.Summary, Does.StartWith("Player 4 pulled 5.0 s before the countdown ended"));
    }

    [TestCase(20, Confidence.Certain)]
    [TestCase(45, Confidence.Likely)]
    [TestCase(70, null)]
    public void AnOlderDamageDownIsOnlyTheLikelyReasonForARestart(double before, Confidence? expected)
    {
        const uint player = 0x10000001;
        var pull = new Pull { Index = 1, Territory = 1363, Start = DateTimeOffset.UnixEpoch, Outcome = Outcome.Wipe, WipeAt = 110, Length = 110 };
        pull.Party.Add(new() { Id = player, Name = "Player 1", Job = 19 });
        pull.Statuses.Add(new(0xB5F, "Damage Down", player, 0x40000001, "Boss", 100 - before, 180, 0));

        Assert.That(GivingUp.Explain(pull, 100, 110)?.Confidence, Is.EqualTo(expected));
    }

    [TestCase(900_000, 7u, true)]
    [TestCase(1_100_000, 7u, false)]
    [TestCase(900_000, 200u, false)]
    public void DamageDownIsOnlyBlamedForAnEnrageItDecided(int missing, uint action, bool blamed)
    {
        const uint player = 0x10000001, boss = 0x40000001;
        var pull = new Pull { Index = 1, Territory = 1363, Start = DateTimeOffset.UnixEpoch, Outcome = Outcome.Wipe, WipeAt = 200, Length = 200 };
        pull.Party.Add(new() { Id = player, Name = "Player 1", Job = 19 });
        pull.Statuses.Add(new(0xB5F, "Damage Down", player, boss, "Boss", 50, 180, 0) { Lost = 100 });
        foreach (var (t, damage) in new[] { (40, 900_000), (60, 60_000), (90, 50_000), (120, 900_000) })
            pull.Hits.Add(new(t, 1, player, "Player 1", action, "attack", boss, 0, 1, HitKind.Damage, damage, 1, 1, null, null, 0));

        Assert.That(MarkedDamage.Decisive(pull, 0, 190, missing, "enrage") != null, Is.EqualTo(blamed));
    }
}
