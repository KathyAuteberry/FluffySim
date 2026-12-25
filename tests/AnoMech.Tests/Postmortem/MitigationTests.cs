using AnoMech.Postmortem;

namespace AnoMech.Tests.Postmortem;

public sealed class MitigationTests
{
    private const uint Tank = 0x10000001, Boss = 0x40000001;

    private static (Pull Pull, Hit Hit) Buster(int damage, int hp, params (uint Id, string Name, uint On, double From, double To)[] statuses)
    {
        var pull = new Pull { Index = 1, Territory = 1363, Start = DateTimeOffset.UnixEpoch, Outcome = Outcome.Wipe, WipeAt = 100, Length = 100 };
        pull.Party.Add(new() { Id = Tank, Name = "Player 1", Job = 32 });
        foreach (var (id, name, on, from, to) in statuses) pull.Statuses.Add(new(id, name, on, Tank, "Player 1", from, (float)(to - from), 0) { Lost = to });
        var hit = new Hit(18.2, 1, Boss, "Boss", 0xC4E1, "Buster", Tank, 0, 1, HitKind.Damage, damage, hp, 325_000, null, null, 0);
        pull.Hits.Add(hit);
        return (pull, hit);
    }

    [Test]
    public void ListsWhatWasUpWhatTheBossHadAndWhatHadJustEnded()
    {
        var (pull, hit) = Buster(284_000, 254_000, (0xEFB, "Shadowed Vigil", Tank, 5, 20), (0x4AB, "Feint", Boss, 10, 25), (0x4A7, "Rampart", Tank, -1.9, 18.1), (0x2EB, "Shadow Wall", Tank, 0, 10));
        pull.Shields[Tank] = [(17, 14, 325_000), (18.5, 0, 325_000)];

        Assert.That(Mitigation.Describe(pull, hit), Is.EqualTo("Up: Shadowed Vigil. Shield: 45,500. On Boss: Feint. Ran out just before: Rampart (0.1 s)."));
    }

    [Test]
    public void SaysWhetherWhatRanOutWouldHaveBeenEnough()
    {
        var rampart = (0x4A7u, "Rampart", Tank, -1.9, 18.1);
        var (near, nearHit) = Buster(284_000, 254_000, rampart);
        var (far, farHit) = Buster(400_000, 254_000, rampart);

        Assert.That(Mitigation.Missed(near, nearHit)!.Value.Name, Is.EqualTo("Rampart"));
        Assert.That(Mitigation.Missed(far, farHit), Is.Null);
    }

    [Test]
    public void ReadyMeansNotPressedSinceItWasLastBack()
    {
        var (pull, hit) = Buster(300_000, 254_000, (0xEFB, "Shadowed Vigil", Tank, -80, -65), (0x4A7, "Rampart", Tank, -30, -10));
        var late = hit with { T = 45 };

        Assert.That(Mitigation.Unused(pull, hit), Is.Empty, "too early in the pull to know");
        Assert.That(Mitigation.Unused(pull, late).Select(u => u.Name), Is.EqualTo(new[] { "Shadowed Vigil" }));
        Assert.That(Mitigation.Enough(pull, late), Is.EqualTo("Shadowed Vigil was ready and not used; with it, Player 1 would have lived."));
        Assert.That(Mitigation.Enough(pull, late with { Damage = 600_000 }), Is.Null);
    }

    [TestCase(100, 110, "shield or mitigation was missing")]
    [TestCase(50, 60, "healing was missing")]
    [TestCase(50, 95, "more healing, shields or mitigation")]
    public void TheMissingKindFollowsFromHealthAndDamage(int hp, int damage, string expected)
        => Assert.That(Mitigation.Gap([(hp, damage, 100)]), Does.Contain(expected));

    // Used up or removed early is not the same as running out.
    [Test]
    public void AShieldThatBrokeDidNotRunOut()
    {
        var (pull, hit) = Buster(284_000, 254_000);
        pull.Statuses.Add(new(0x4C2, "Divine Benison", Tank, Tank, "Player 1", 10, 15, 0) { Lost = 17.5 });

        Assert.That(Mitigation.JustEnded(pull, hit), Is.Empty);
    }
}
