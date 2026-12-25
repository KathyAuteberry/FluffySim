using System.Numerics;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Checks.Fru;
using AnoMech.Postmortem.Norms;

namespace AnoMech.Tests.Postmortem.Fru;

// Which player belongs where differs between the strategies, so a name needs the right one.
public sealed class FruStrategyTests
{
    private const string Mana = "Mana", Elemental = "Elemental";
    private const uint Paladin = 19, WhiteMage = 24, Monk = 20, Boss = 0x40000001;
    private const uint Cones = 40145, SmallTower = 40131, PairTower = 40122, TrioTower = 40123, TowerFailed = 40132, Line = 40163, Tethered = 40166, Stack = 40167;
    private const double Opening = 5, Moment = 60;

    [TestCase("fru-p1-clean", Mana)]
    [TestCase("fru-elemental-akh-morn", null)]
    public void A_pull_shows_its_strategy_only_by_its_opening(string fixture, string? strategy)
        => Assert.That(Analyzer.Context(FruFixtures.Load(fixture)).Strategy, Is.EqualTo(strategy));

    [Test]
    public void The_opening_shows_which_strategy_the_party_plays([Values(Mana, Elemental)] string strategy)
        => Assert.That(Analyzer.Context(Party(strategy), new(LastPicked: strategy == Mana ? Elemental : Mana)), Has.Property("Strategy").EqualTo(strategy).And.Property("StrategyIsGuess").False);

    [Test]
    public void An_opening_with_two_players_swapped_shows_neither([Values(Mana, Elemental)] string strategy, [Values(0, 2, 4, 6)] int spot)
    {
        var pull = Party(strategy);
        (pull.Tracks[At(spot)], pull.Tracks[At(1)]) = (pull.Tracks[At(1)], pull.Tracks[At(spot)]);
        Assert.That(Analyzer.Context(pull).Strategy, Is.Null);
        Assert.That(Analyzer.Context(pull, new(LastPicked: strategy)), Has.Property("Strategy").EqualTo(strategy).And.Property("StrategyIsGuess").True);
    }

    [Test]
    public void The_given_strategy_comes_before_the_one_the_pull_shows()
        => Assert.That(Analyzer.Context(Party(Mana), new(Elemental)).Strategy, Is.EqualTo(Elemental));

    [TestCase("fru-towers-wrong-tower")]
    [TestCase("fru-bound-wrong-stack")]
    public void Nobody_is_named_by_an_order_the_party_does_not_play(string fixture)
    {
        Assert.That(FruFixtures.Cause(fixture).AtFault, Is.Not.Empty);
        var cause = Analyzer.Run(FruFixtures.Load(fixture), new(Elemental)).Cause;
        Assert.That(cause?.AtFault, Is.Empty);
        Assert.That(cause?.Detail, Does.Contain("Nobody is named"));
    }

    [TestCase(Mana, 5)]
    [TestCase(Elemental, 5)]
    [TestCase(null, null)]
    public void The_player_in_the_wrong_tower_is_named_by_the_partys_own_order(string? strategy, int? named)
    {
        var pull = Party(strategy ?? Elemental);
        int[] keepers = strategy == Mana ? [6, 2, 1] : [6, 1, 4];
        Towers(pull, (SmallTower, [keepers[0]]), (PairTower, [keepers[1]]), (TrioTower, [keepers[2], 3, 7, 5]));

        Assert.That(Named(new FruTowersCheck(), pull, strategy), Is.EqualTo(named is { } n ? new[] { n } : []));
    }

    // Whether the third player to fill up is the south-eastern or the north-western one depends on the party.
    [Test]
    public void Elemental_names_nobody_where_its_parties_differ()
    {
        var pull = Party(Elemental);
        Towers(pull, (PairTower, [6, 5]), (PairTower, [1, 3, 7]), (PairTower, [4]));

        Assert.That(Named(new FruTowersCheck(), pull, Elemental), Is.Empty);
    }

    // The second tank and the western healer are tethered, so that tank and the south-western player trade.
    [TestCase(Elemental, new[] { 5 })]
    [TestCase(null, new int[0])]
    public void The_player_who_did_not_swap_is_named_by_the_partys_own_order(string? strategy, int[] named)
    {
        var pull = Party(Elemental);
        Hit(pull, Moment - 10, 10, Line, Boss, null);
        Hit(pull, Moment - 1, 11, Tethered, At(2), null);
        Hit(pull, Moment - 1, 12, Tethered, At(6), null);
        foreach (var spot in new[] { 0, 4, 6 }) Hit(pull, Moment, 20, Stack, At(spot), null, deadly: true);
        foreach (var spot in new[] { 1, 3, 7, 2, 5 }) Hit(pull, Moment, 21, Stack, At(spot), null, deadly: true);
        Kill(pull);

        Assert.That(Named(new FruBoundOfFaithCheck(), pull, strategy), Is.EqualTo(named));
    }

    // The other tank took the first one alone, which is as good.
    [TestCase(Mana, true)]
    [TestCase(Elemental, false)]
    [TestCase(null, false)]
    public void Only_mana_expects_the_same_tank_to_take_akh_morn_alone(string? strategy, bool odd)
    {
        var deviations = NormCheck.Deviations(PullDigest.Of(FruFixtures.Load("fru-elemental-akh-morn")), NormSet.For(1238)!, strategy).ToList();
        Assert.That(deviations.Any(d => d.Volley.Name == "Akh Morn"), Is.EqualTo(odd));
        Assert.That(deviations.Any(d => d.Volley.Name.EndsWith("'s Design")), Is.EqualTo(odd));
    }

    // Players are numbered by where they open, clockwise from north.
    private static uint At(int spot) => 0x10000001 + (uint)spot;

    private static Pull Party(string opening)
    {
        var pull = new Pull { Index = 1, Territory = 1238, Start = DateTimeOffset.UnixEpoch };
        for (var spot = 0; spot < 8; spot++)
        {
            var job = spot % 2 == 1 ? Monk : spot == 0 || spot == (opening == Mana ? 4 : 2) ? Paladin : WhiteMage;
            pull.Party.Add(new() { Id = At(spot), Name = $"Player {spot}", Job = job });
            var angle = spot * MathF.PI / 4;
            var at = 6 * new Vector2(MathF.Sin(angle), -MathF.Cos(angle));
            pull.Tracks[At(spot)] = [.. Enumerable.Range(0, 80).Select(t => ((double)t, at, 0f))];
        }
        Hit(pull, Opening, 1, Cones, At(0), null);
        return pull;
    }

    private static void Hit(Pull pull, double t, uint seq, uint action, uint target, Vector2? from, bool deadly = false)
        => pull.Hits.Add(new(t, seq, Boss, "Boss", action, "", target, 0, 1, HitKind.Damage, deadly ? 200 : 1, 100, 100, null, from, 0));

    // From north to south.
    private static void Towers(Pull pull, params (uint Action, int[] In)[] towers)
    {
        for (var i = 0; i < towers.Length; i++)
            foreach (var spot in towers[i].In) Hit(pull, Moment, 30 + (uint)i, towers[i].Action, At(spot), new(10, 8 * (i - 1)));
        foreach (var member in pull.Party) Hit(pull, Moment + 0.5, 40, TowerFailed, member.Id, null, deadly: true);
        Kill(pull);
    }

    private static void Kill(Pull pull)
    {
        foreach (var member in pull.Party) pull.Deaths.Add(new(Moment + 1.5, member.Id, Boss, "Boss"));
        pull.Outcome = Outcome.Wipe;
        pull.WipeAt = Moment + 2;
    }

    private static int[] Named(IMechanicCheck check, Pull pull, string? strategy)
        => check.Check(new(pull, strategy)).Single().AtFault.Select(m => (int)(m.Id - At(0))).ToArray();
}
