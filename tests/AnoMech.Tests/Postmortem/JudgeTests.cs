using AnoMech.Postmortem;

namespace AnoMech.Tests.Postmortem;

public sealed class JudgeTests
{
    private const uint Tank = 0x10000001, Healer = 0x10000002, Melee = 0x10000003;

    private static Pull Wipe(params (double T, uint Victim)[] deaths)
    {
        var pull = new Pull { Index = 1, Territory = 1363, Start = DateTimeOffset.UnixEpoch, Outcome = Outcome.Wipe, WipeAt = 100, Length = 100 };
        foreach (var id in new[] { Tank, Healer, Melee }) pull.Party.Add(new() { Id = id, Name = $"Player {id & 0xF}" });
        foreach (var (t, victim) in deaths) pull.Deaths.Add(new(t, victim, 0x40000001, "Boss"));
        return pull;
    }

    private static void Raise(Pull pull, uint who, double t)
        => pull.Hits.Add(new(t, 1, who, "", 7, "attack", 0x40000001, 0, 1, HitKind.Damage, 1, 1, 1, null, null, 0));

    [Test]
    public void Being_off_without_a_consequence_is_not_reported()
    {
        var pull = Wipe((90, Healer));
        var verdict = Judge.Decide(pull, [new(20, "Spread", "Player 1 stood off their spot") { AtFault = [pull.Party[0]], Victims = [Tank], Until = 30 }]);

        Assert.That(verdict.Cause, Is.Null);
        Assert.That(verdict.Suspect, Is.Null);
        Assert.That(verdict.Others, Is.Empty);
        Assert.That(ReportText.Lines(verdict), Has.None.Contains("Player 1"));
    }

    [Test]
    public void A_recovered_death_is_kept_but_is_not_the_cause()
    {
        var pull = Wipe((21, Tank), (90, Healer));
        Raise(pull, Tank, 40);
        var early = new Finding(20, "Spread", "early") { Victims = [Tank], Until = 30 };
        var late = new Finding(88, "Stack", "late") { Victims = [Healer], Until = 95 };
        var verdict = Judge.Decide(pull, [early, late]);

        Assert.That(verdict.Cause, Is.EqualTo(late));
        Assert.That(verdict.Others, Is.EqualTo(new[] { early }));
    }

    [Test]
    public void Dying_again_right_after_a_raise_is_still_the_same_collapse()
    {
        var pull = Wipe((21, Tank), (45, Tank), (90, Healer));
        Raise(pull, Tank, 40);

        Assert.That(Judge.Collapse(pull)!.T, Is.EqualTo(21));
    }

    // The tank is back at 40. The healer's death shows at `line`, but their health ran out at `fatal`.
    [TestCase(39, 41, 21)]
    [TestCase(45, 47, 21)]
    [TestCase(49, 51, 51)]
    public void The_party_has_recovered_once_everyone_was_steady_when_the_fatal_hit_landed(double fatal, double line, double collapse)
    {
        var pull = Wipe((21, Tank), (line, Healer));
        Raise(pull, Tank, 40);
        pull.Hits.Add(new(fatal, 2, 0x40000001, "Boss", 9, "Blast", Healer, 0, 1, HitKind.Damage, 200, 100, 100, null, null, 0));

        Assert.That(Judge.Collapse(pull)!.T, Is.EqualTo(collapse));
    }

    [Test]
    public void A_failed_mechanic_counts_without_a_death()
    {
        var pull = Wipe((90, Healer));
        var finding = new Finding(20, "Towers", "a tower stayed empty") { Impact = Impact.Hurts, MechanicFailed = true };

        Assert.That(Judge.Decide(pull, [finding]).Others, Is.EqualTo(new[] { finding }));
    }

    [Test]
    public void An_early_mistake_counts_through_the_one_it_led_to()
    {
        var pull = Wipe((90, Healer));
        var early = new Finding(40, "Tethers", "wrong tether") { LeadsTo = ["blast"] };
        var late = new Finding(88, "Tethers", "blast") { Key = "blast", Victims = [Healer], Until = 95 };
        var verdict = Judge.Decide(pull, [late, early]);

        Assert.That(verdict.Cause, Is.EqualTo(early));
        Assert.That(verdict.Chain, Is.EqualTo(new[] { early, late }));
    }
}
