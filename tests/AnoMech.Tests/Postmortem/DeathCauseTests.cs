using AnoMech.Postmortem;

namespace AnoMech.Tests.Postmortem;

public sealed class DeathCauseTests
{
    private const uint Boss = 0x40000001, First = 0x10000001;
    private uint seq;

    private static Pull Wipe()
    {
        var pull = new Pull { Index = 1, Territory = 1, Start = DateTimeOffset.UnixEpoch, Outcome = Outcome.Wipe, WipeAt = 100, Length = 100 };
        for (uint i = 0; i < 8; i++) pull.Party.Add(new() { Id = First + i, Name = $"Player {i + 1}" });
        return pull;
    }

    private void Strike(Pull pull, double t, uint target, string name, int damage, int hp, uint source = Boss, uint action = 100, bool kills = false)
    {
        pull.Hits.Add(new(t, ++seq, source, source == Boss ? "Boss" : pull.NameOf(source), action, name, target, 0, 1, HitKind.Damage, damage, hp, 1000, null, null, 0));
        if (!pull.Health.TryGetValue(target, out var track)) pull.Health[target] = track = [];
        track.Add((t, hp, 1000, 0));
        if (!kills) return;
        track.Add((t + 0.6, 0, 1000, seq));
        pull.Deaths.Add(new(t + 2.6, target, source, "Boss"));
    }

    private static DeathReason Explain(Pull pull) => DeathCause.First(pull, Judge.Collapse(pull), [], null)!;

    [Test]
    public void Two_attacks_at_once_are_both_named()
    {
        var pull = Wipe();
        Strike(pull, 50, First, "Wave", 200, 1000);
        Strike(pull, 50, First, "Stack", 4000, 1000, action: 101, kills: true);
        Assert.That(Explain(pull).Text, Does.Contain("died to Stack at 0:52").And.Contain("Wave as well at the same moment"));
    }

    [Test]
    public void A_vulnerability_from_an_earlier_hit_is_named_with_its_source()
    {
        var pull = Wipe();
        Strike(pull, 48, First, "Bait", 100, 1000);
        pull.Statuses.Add(new(1, "Magic Vulnerability Up", First, Boss, "Boss", 48.1, 5, 0));
        Strike(pull, 50, First, "Stack", 4000, 1000, action: 101, kills: true);
        Assert.That(Explain(pull).Text, Does.EndWith("they still had Magic Vulnerability Up from Bait"));
    }

    [Test]
    public void Missing_healing_is_named()
    {
        var pull = Wipe();
        Strike(pull, 40, First, "Raidwide", 700, 1000);
        Strike(pull, 50, First, "Second", 400, 300, action: 101, kills: true);
        Assert.That(Explain(pull).Text, Does.Contain("only 30% HP left, with no healing for"));
    }

    [Test]
    public void A_confused_party_member_is_named_as_the_attacker()
    {
        var pull = Wipe();
        pull.Statuses.Add(new(2, "Confused", First + 1, Boss, "Boss", 45, 15, 0));
        Strike(pull, 50, First, "attack", 1200, 1000, source: First + 1, kills: true);
        Assert.That(Explain(pull), Has.Property("Kind").EqualTo(DeathKind.Ally).And.Property("Text").Contains("Player 2, who was confused"));
    }

    [Test]
    public void Walking_off_together_is_not_taken_for_a_fall()
    {
        var pull = Wipe();
        for (uint i = 0; i < 8; i++) pull.Deaths.Add(new(80 + i, First + i, 0, ""));
        Assert.That(Explain(pull).Kind, Is.EqualTo(DeathKind.GaveUp));
    }

    [Test]
    public void One_fall_the_party_went_on_after_is_a_fall()
    {
        var pull = Wipe();
        Strike(pull, 38, First, "Push", 10, 1000);
        pull.Deaths.Add(new(40, First, 0, ""));
        Assert.That(Explain(pull), Has.Property("Kind").EqualTo(DeathKind.Fell).And.Property("Text").Contains("2 s after Push hit them"));
    }

    [Test]
    public void The_attack_that_hit_before_the_first_jump_comes_first()
    {
        var pull = Wipe();
        Strike(pull, 80, First, "Trap", 3000, 1000, kills: true);
        for (uint i = 1; i < 8; i++) pull.Deaths.Add(new(81 + i, First + i, 0, ""));
        Assert.That(Judge.Collapse(pull)!.Victim, Is.Not.EqualTo(First));
        Assert.That(Explain(pull).Death.Victim, Is.EqualTo(First));
    }
}
