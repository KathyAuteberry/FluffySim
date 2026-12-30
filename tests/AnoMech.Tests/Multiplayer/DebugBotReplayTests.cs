using AnoMech.Multiplayer;
using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;

namespace AnoMech.Tests;

// Every seat but the host's played by a bot-controlled peer, each client rolling its own seed: a
// peer's Ai runs on the rolls the host broadcast, never on its own RNG, and on its own copy of the
// world, built from what its client was shown. Each has to head for the spot the host's Ai
// planned for that seat, and like any strat clear the fight. Every multiplayer scenario and strat,
// so a roll a replay message leaves out or garbles, or an actor a peer was never shown, shows up
// in whichever seat reads it.
// The moves are read back from the log, whose numbers follow the culture.
[Category("Extended"), SetCulture("")]
public partial class DebugBotReplayTests
{
    private const PartyRole HostSeat = PartyRole.MeleeDpsA;
    // The spot before AiManager's jitter, which each client rolls itself; logged to 0.01y.
    private const float SpotTolerance = 0.05f;

    private static IEnumerable<TestCaseData> Strats() =>
        from scenario in ScenarioCatalog.Create().Scenarios.Where(s => s.SupportsMultiplayer && s is IMultiplayerReplayable)
        from strat in scenario.AiStrats.Select((ai, index) => (ai, index))
        select new TestCaseData(scenario.GetType(), strat.index).SetArgDisplayNames(scenario.FullName(), strat.ai.Name);

    [TestCaseSource(nameof(Strats))]
    public void EveryBotPeerWalksWhereTheHostsAiSendsItsSeat(Type scenarioType, int strat) => Verify(scenarioType, strat, runs: 1);

    private static IEnumerable<TestCaseData> FirstStrats() =>
        from scenario in ScenarioCatalog.Create().Scenarios.Where(s => s.SupportsMultiplayer && s is IMultiplayerReplayable)
        select new TestCaseData(scenario.GetType()).SetArgDisplayNames(scenario.FullName());

    // The stay's next run: each peer's bot starts over on that run's rolls and clock.
    [TestCaseSource(nameof(FirstStrats))]
    public void EveryBotPeerWalksWhereTheHostsAiSendsItsSeatAfterAReset(Type scenarioType) => Verify(scenarioType, 0, runs: 2);

    private static void Verify(Type scenarioType, int strat, int runs)
    {
        var peers = Enum.GetValues<PartyRole>().Where(r => r != HostSeat).Select(r => new PlayerSeat(r)).ToList();
        var run = MultiplayerRun.Play(scenarioType, strat, 1, new PlayerSeat(HostSeat), peers, runs: runs);
        Assert.That(run.Failure, Is.Null);

        var wrong = new List<string>();
        var compared = 0;
        foreach (var peer in run.Peers)
        {
            var planned = Moves(run.Host, peer.Seat);
            var walked = Moves(peer, peer.Seat);
            compared += planned.Count;
            if (planned.Count != walked.Count)
                wrong.Add($"{peer.Seat}: the host's Ai moved it {planned.Count} times, its own peer {walked.Count}");
            for (var i = 0; i < Math.Min(planned.Count, walked.Count); i++)
                if (planned[i].At != walked[i].At || Vector2.Distance(planned[i].To, walked[i].To) > SpotTolerance)
                    wrong.Add($"{peer.Seat}: the host's Ai sent it to {planned[i]}, its peer went to {walked[i]}");
            wrong.AddRange(Reactions(run.Host, peer.Seat).Where(m => m.At != "0.0").Where(m => !WalkedTo(Reactions(peer, peer.Seat), m))
                .Select(m => $"{peer.Seat}: the host's Ai sent it to {m} after a cue, its peer never went there"));
            wrong.AddRange(Reactions(peer, peer.Seat).Where(m => m.At != "0.0").Where(m => !WalkedTo(Reactions(run.Host, peer.Seat), m))
                .Select(m => $"{peer.Seat}: its peer went to {m} after a cue, the host's Ai never sent it there"));
        }
        foreach (var line in wrong.Take(20)) TestContext.Out.WriteLine(line);
        TestContext.Out.WriteLine($"compared {compared} moves");
        Assert.That(wrong, Is.Empty, "seats a peer's Ai played differently from the host's");
        Assert.That(run.Deaths, Is.Empty, () => string.Join(", ", run.Deaths.Select(d => $"{d.Role}: {d.Cause} at {d.Time:F1}s")));
    }

    private sealed record Move(string At, Vector2 To)
    {
        public override string ToString() => $"({To.X:F2},{To.Y:F2}) at {At}s";
    }

    private static bool WalkedTo(List<Move> moves, Move spot) => moves.Any(m => Vector2.Distance(m.To, spot.To) <= SpotTolerance);

    // The scheduled time as AiManager logs it, so both clients' lines for one move name it alike.
    private static List<Move> Moves(TestClient client, PartyRole seat) => Moves(client, seat, reactions: false);

    // Moves timed from a cue (the log's time is then the wait since it) instead of the run's start.
    // Each client sees the cue at its own moment and rolls its own reaction, so only where they go
    // has to match; one made at once goes by what that client was shown just then (a doll near a boss).
    private static List<Move> Reactions(TestClient client, PartyRole seat) => Moves(client, seat, reactions: true);

    private static List<Move> Moves(TestClient client, PartyRole seat, bool reactions)
    {
        var moves = new List<Move>();
        foreach (var line in client.Log.Lines)
            if (AiMove().Match(line) is { Success: true } move && move.Groups["role"].Value == seat.ToString()
                && reactions == double.Parse(move.Groups["t"].Value, CultureInfo.InvariantCulture) - double.Parse(move.Groups["at"].Value, CultureInfo.InvariantCulture) > ReactionAfter)
                moves.Add(new Move(move.Groups["at"].Value,
                    new Vector2(float.Parse(move.Groups["x"].Value, CultureInfo.InvariantCulture), float.Parse(move.Groups["z"].Value, CultureInfo.InvariantCulture))));
        return moves;
    }

    // Above the start's hitches (0.1 s), below the earliest cue (Hello World's, 0.47 s in).
    private const double ReactionAfter = 0.3;

    [GeneratedRegex(@"t=\s*(?<t>[\d.]+) .*\[AiManager\] Move@(?<at>[\d.]+): (?<role>\w+) \([-\d.]+,[-\d.]+\) -> \([-\d.]+,[-\d.]+\) for \((?<x>-?[\d.]+),(?<z>-?[\d.]+)\)")]
    private static partial Regex AiMove();
}
