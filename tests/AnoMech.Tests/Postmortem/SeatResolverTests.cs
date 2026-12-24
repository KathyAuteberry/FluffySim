using AnoMech.Core.Game.Party;
using AnoMech.Postmortem;

namespace AnoMech.Tests.Postmortem;

public sealed class SeatResolverTests
{
    private const uint Paladin = 19, Warrior = 21, WhiteMage = 24, Scholar = 28, Monk = 20, Ninja = 30, Bard = 23, BlackMage = 25;

    private static Pull Party()
    {
        var pull = new Pull { Index = 1, Territory = 1238, Start = DateTimeOffset.UnixEpoch };
        uint id = 0x10000001;
        foreach (var job in new[] { Paladin, Warrior, WhiteMage, Scholar, Monk, Ninja, Bard, BlackMage }) pull.Party.Add(new() { Id = id++, Name = $"Job {job}", Job = job });
        return pull;
    }

    private static Member Of(Pull pull, uint job) => pull.Party.Single(m => m.Job == job);

    // The boss opens on the warrior.
    private static void Autos(Pull pull)
    {
        for (var t = 3; t < 12; t += 3) pull.Hits.Add(new(t, (uint)t, 0x40000001, "Boss", 7, "attack", Of(pull, Warrior).Id, 0, 1, HitKind.Damage, 1, 100, 100, null, null, 0));
    }

    [Test]
    public void The_players_own_seat_settles_their_pair([Values] bool first)
    {
        var pull = Party();
        SeatResolver.Resolve(pull, [], Of(pull, Monk), first ? PartyRole.MeleeDpsA : PartyRole.MeleeDpsB);

        Assert.That(pull.Get(PartyRole.MeleeDpsA)!.Job, Is.EqualTo(first ? Monk : Ninja));
        Assert.That(pull.Get(PartyRole.MeleeDpsB)!.Job, Is.EqualTo(first ? Ninja : Monk));
    }

    [Test]
    public void It_comes_before_what_the_fight_suggests()
    {
        var pull = Party();
        Autos(pull);
        SeatResolver.Resolve(pull, []);
        Assert.That(pull.Get(PartyRole.MainTank)!.Job, Is.EqualTo(Warrior));

        SeatResolver.Resolve(pull, [], Of(pull, Warrior), PartyRole.OffTank);
        Assert.That(pull.Get(PartyRole.MainTank)!.Job, Is.EqualTo(Paladin));
    }

    [TestCase(Monk, PartyRole.MainTank)]
    [TestCase(Bard, PartyRole.MeleeDpsA)]
    [TestCase(WhiteMage, PartyRole.ShieldHealer)]
    public void A_seat_the_job_cannot_have_is_ignored(uint job, PartyRole seat)
    {
        var pull = Party();
        SeatResolver.Resolve(pull, [], Of(pull, job), seat);

        Assert.That(Of(pull, job).Role, Is.Not.EqualTo(seat));
        Assert.That(Of(pull, Monk).Role, Is.Null);
        Assert.That(Of(pull, WhiteMage).Role, Is.EqualTo(PartyRole.RegenHealer));
    }
}
