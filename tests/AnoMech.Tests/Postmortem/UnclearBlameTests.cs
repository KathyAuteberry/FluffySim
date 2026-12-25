using System.Numerics;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Checks.Dmu;
using AnoMech.Postmortem.Checks.Fru;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Tests.Postmortem;

// Pulls where the obvious name would be the wrong one. Players 1-4 are tanks and healers, 5-8 damage dealers.
public sealed class UnclearBlameTests
{
    private const uint Boss = 0x40000001;
    private static readonly Vector2 North = new(0, -8), South = new(0, 8), East = new(8, 0);
    private uint seq;

    private static uint Id(int player) => 0x10000000u + (uint)player;

    private static Pull Party(uint territory, Func<int, Vector2> at)
    {
        var pull = new Pull { Index = 1, Territory = territory, Start = DateTimeOffset.UnixEpoch, Outcome = Outcome.Wipe, WipeAt = 100, Length = 100 };
        uint[] jobs = [19, 21, 24, 28, 22, 30, 23, 25];
        for (var i = 1; i <= 8; i++)
        {
            pull.Party.Add(new() { Id = Id(i), Name = $"Player {i}", Job = jobs[i - 1] });
            pull.Tracks[Id(i)] = Enumerable.Range(0, 101).Select(t => ((double)t, at(i), 0f)).ToList();
        }
        return pull;
    }

    private List<Hit> Hit(Pull pull, double t, uint action, int damage, params int[] players)
    {
        seq++;
        var hits = players.Select((p, i) => new Hit(t, seq, Boss, "Boss", action, "attack", Id(p), i, players.Length, HitKind.Damage, damage, 100_000, 100_000, null, null, 0)).ToList();
        pull.Hits.AddRange(hits);
        return hits;
    }

    private static void Die(Pull pull, double t, params int[] players) => pull.Deaths.AddRange(players.Select(p => new AnoMech.Postmortem.Death(t, Id(p), Boss, "Boss")));

    private static int[] Named(Finding finding) => finding.AtFault.Select(m => (int)(m.Id & 0xF)).Order().ToArray();

    [TestCase(new[] { 8 }, true, new[] { 8 }, Confidence.Likely, TestName = "One alone while three stand together is the one named")]
    [TestCase(new[] { 7, 8 }, true, new int[0], Confidence.Likely, TestName = "Two against two names nobody")]
    [TestCase(new[] { 6, 7, 8 }, true, new[] { 5 }, Confidence.Certain, TestName = "One missing from an otherwise full stack is named")]
    [TestCase(new[] { 8 }, false, new[] { 5, 6, 7 }, Confidence.Certain, TestName = "Three missing in three places are named")]
    public void Uneven_stacks(int[] shared, bool together, int[] named, Confidence confidence)
    {
        var pull = Party(FruLog.Territory, i => i <= 4 ? North : shared.Contains(i) ? South : together ? East : new((i - 6) * 9, 0));
        var stacks = new List<List<Hit>> { Hit(pull, 50, 1, 50_000, 1, 2, 3, 4), Hit(pull, 50, 1, 200_000, shared) };
        Die(pull, 51, shared);
        var finding = FruLog.Uneven(pull, stacks, 4, "Stack", "Four each.")!;
        Assert.That(Named(finding), Is.EqualTo(named));
        Assert.That(finding.Confidence, Is.EqualTo(confidence));
    }

    [Test]
    public void A_pair_that_came_apart_in_banish_names_neither()
    {
        var pull = Party(FruLog.Territory, i => i <= 4 ? North : South);
        foreach (var pair in new int[][] { [1, 2], [3, 4], [5, 6] }) Hit(pull, 50, 40222, 50_000, pair);
        Hit(pull, 50, 40222, 200_000, 7);
        Die(pull, 51, 7);
        Assert.That(new FruBanishCheck().Check(new(pull)).Single().AtFault, Is.Empty);
    }

    [TestCase(7)]
    [TestCase(8)]
    public void In_cyclonic_break_the_one_out_of_line_is_named_whether_or_not_they_were_hit(int stray)
    {
        Vector2[] cross = [new(0, -6), new(6, 0), new(0, 6), new(-6, 0)];
        var pull = Party(FruLog.Territory, i => i == stray ? new(-4.5f, 4.5f) : cross[(i - 1) / 2]);
        for (var i = 1; i <= 8; i++) Hit(pull, 20, 40145, 1_000, i);
        foreach (var pair in new int[][] { [1, 2], [3, 4], [5, 6] }) Hit(pull, 22, 40147, 50_000, pair);
        Hit(pull, 22, 40147, 200_000, 7);
        Die(pull, 23, 7);
        Assert.That(Named(new FruCyclonicBreakCheck().Check(new(pull)).Single()), Is.EqualTo(new[] { stray }));
    }

    [Test]
    public void Alone_in_relativitys_middle_stack_does_not_blame_everybody_else()
    {
        var pull = Party(FruLog.Territory, i => i <= 2 ? new(0, 15) : i == 3 ? East : Vector2.Zero);
        Hit(pull, 10, 40266, 1_000, 1, 2, 3, 4, 5, 6, 7, 8);
        foreach (var fire in new[] { 1, 2 }) pull.Statuses.Add(new(2455, "Dark Fire III", Id(fire), Boss, "Boss", 10, 11.9f, 0) { Lost = 21.9 });
        Hit(pull, 21.9, 40277, 200_000, 3);
        Die(pull, 23, 3);
        Assert.That(Named(new FruRelativityCheck().Check(new(pull)).Single()), Is.EqualTo(new[] { 3 }));
    }

    [Test]
    public void Whoever_died_before_their_dragon_head_is_not_at_fault_for_it()
    {
        var pull = Party(FruLog.Territory, _ => North);
        Hit(pull, 10, 40298, 1_000, 1, 2, 3, 4, 5, 6, 7, 8);
        for (var i = 1; i <= 8; i++) pull.Statuses.Add(new(i <= 4 ? 3263u : 3264u, "", Id(i), Boss, "Boss", 10, 40, 0) { Lost = i <= 4 ? 30 : 32 });
        foreach (var taker in new[] { 1, 2, 3 }) Hit(pull, 24 + taker, 40241, 1_000, taker);
        Hit(pull, 20, 7, 200_000, 4);
        Die(pull, 21, 4);
        Hit(pull, 55, 40242, 900_000, 1, 2, 3, 5, 6, 7, 8);
        Die(pull, 56, 1, 2, 3, 5, 6, 7, 8);
        var finding = new FruCrystallizeTimeCheck().Check(new(pull)).Single(f => f.Summary.Contains("never took their dragon head"));
        Assert.That(finding.AtFault, Is.Empty);
        Assert.That(finding.Detail, Does.Contain("Nobody is named"));
    }

    [Test]
    public void A_fifth_stack_from_somebody_elses_puddle_names_both()
    {
        var pull = Party(FruLog.Territory, _ => North);
        Hit(pull, 10, 40212, 1_000, 1);
        foreach (var t in new[] { 12, 14, 16 }) Hit(pull, t, 40218, 1_000, 1);
        Hit(pull, 18, 40218, 1_000, 1, 5);
        pull.Statuses.Add(new(2257, "Lightsteeped", Id(5), Boss, "Boss", 30, 60, 4));
        Hit(pull, 40, 40216, 900_000, 1, 2, 3, 4, 5, 6, 7, 8);
        Die(pull, 41, 1, 2, 3, 4, 5, 6, 7, 8);
        var finding = new FruLightRampantCheck().Check(new(pull)).Single(f => f.Key == "fru-light-fifth");
        Assert.That(Named(finding), Is.EqualTo(new[] { 1, 5 }));
        Assert.That(finding.Confidence, Is.EqualTo(Confidence.Likely));
    }

    [Test]
    public void A_trap_holder_who_left_the_two_who_share_it_is_named()
    {
        var pull = Party(1363, i => i == 1 ? North : i <= 4 ? South : East);
        foreach (var holder in new[] { 1, 5 }) pull.Statuses.Add(new(StatusId.DoubleTroubleTrap, "Trap", Id(holder), Boss, "Boss", 30, 20, 0) { Lost = 50 });
        Hit(pull, 50, ActionId.DoubleTroubleTrapBurst, 200_000, 1);
        Hit(pull, 50, ActionId.DoubleTroubleTrapBurst, 1_000, 2, 5, 6, 7, 8);
        Die(pull, 51, 1);
        Assert.That(Named(new P1TrapCheck().Check(new(pull, "Mana")).Single()), Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public void The_fire_stack_holder_who_left_the_group_is_named()
    {
        var pull = Party(1363, i => i == 1 ? North : i <= 4 ? South : East);
        Hit(pull, 38, ActionId.FlagrantFireStack, 200_000, 1);
        Hit(pull, 38, ActionId.FlagrantFireStack, 1_000, 5, 6, 7, 8);
        Die(pull, 39, 1);
        Assert.That(Named(new P1MysteryMagicCheck().Check(new(pull, "Mana")).Single()), Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public void An_ultimate_embrace_taken_alone_is_never_certain()
    {
        var pull = Party(1363, i => i == 1 ? North : South);
        Hit(pull, 50, ActionId.UltimateEmbrace, 200_000, 1);
        Die(pull, 51, 1);
        Assert.That(new TrineCheck().Check(new(pull, "Mana")).Single(f => f.Mechanic == "Ultimate Embrace").Confidence, Is.EqualTo(Confidence.Likely));
    }

    [TestCase("fru-apocalypse-thrown")]
    [TestCase("fru-rampant-swapped")]
    public void Two_players_in_each_others_way_are_both_named_but_only_as_likely(string fixture)
    {
        var cause = Fru.FruFixtures.Cause(fixture);
        Assert.That(cause.AtFault, Has.Count.EqualTo(2));
        Assert.That(cause.Confidence, Is.EqualTo(Confidence.Likely));
    }

    [TestCase(1, new[] { 1 })]
    [TestCase(2, new[] { 1, 2 })]
    [TestCase(4, new int[0])]
    public void Damage_down_on_several_at_once_is_not_held_against_them(int marked, int[] named)
    {
        var pull = Party(1363, _ => North);
        for (var i = 1; i <= marked; i++)
        {
            pull.Statuses.Add(new(0xB5F, "Damage Down", Id(i), Boss, "Boss", 80, 180, 0));
            pull.Hits.Add(new(90, seq++, Id(i), "", 7, "attack", Boss, 0, 1, HitKind.Damage, 200_000, 1, 1, null, null, 0));
        }
        Assert.That(Named(GivingUp.Explain(pull, 95, 100)!), Is.EqualTo(named));
        Assert.That(Named(MarkedDamage.Decisive(pull, 0, 99, 1_000_000, "enrage")!), Is.EqualTo(named));
    }
}
