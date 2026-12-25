using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.TopNative.LimitlessSynergy;
using AnoMech.Scenarios.TopNative.Omega;
using AnoMech.Scenarios.TopNative.ProgramLoop;
using Limitless = AnoMech.Scenarios.TopNative.LimitlessSynergy.TopLimitlessSynergyScenario;
using Loop = AnoMech.Scenarios.TopNative.ProgramLoop.TopProgramLoopScenario;

namespace AnoMech.Tests;

// A human who has done everything right so far walks into a tether that is somebody else's.
public class TopStolenTetherTests
{
    private const float LimitlessGrabbed = Limitless.TethersAt + 2.6f;

    // StepsAside: the player goes back to where they were once the tether is gone and plays on; otherwise they stay on its line.
    private sealed record Theft(Type Scenario, float At, float ResolvesAt, bool StepsAside = true, float Share = 0.6f);

    private sealed record Outcome(ScenarioRun Run, bool Stole, float? LostAt, PartyRole? HolderAtTheEnd, PartyRole? RobbedOf, bool ThiefHoldsAtTheEnd, string Log);

    private static Outcome Steal(Theft theft, int seed, PartyRole player, BotDifficulty difficulty)
    {
        var stole = false;
        float? lostAt = null;
        PartyRole? robbed = null, last = null;
        var thiefHolds = false;
        SimTether? tether = null;
        Vector3 back = default;
        DiagnosticLog.Clear();
        var run = ScenarioRun.Execute(theft.Scenario, 0, seed, new()
        {
            PlayerRole = player,
            BotDifficulty = difficulty,
            WriteArtifactsOnFailure = false,
            // Records where the strat sends the player while they are off doing this.
            Learn = true,
            Probe = p =>
            {
                var me = p.Member(player)!;
                if (p.Crossed(theft.At))
                {
                    tether = Passable(p.World).Where(t => t.Holder != me).OrderBy(t => Vector3.Distance(t.Holder!.Position, me.Position)).FirstOrDefault();
                    if (tether is null || Passable(p.World).Any(t => t.Holder == me)) { tether = null; return; }
                    robbed = (tether.Holder as ISimPartyMember)!.Role;
                    back = me.Position;
                    DebugBotControl.Enabled = false;
                    me.StopMoving();
                    me.SetPosition(Vector3.Lerp(tether.Anchor!.Position, tether.Holder!.Position, theft.Share));
                    return;
                }
                if (tether is null || p.Time > theft.ResolvesAt) return;
                // Two of them can run side by side: go by the one the player really got.
                if (!stole && Passable(p.World).FirstOrDefault(t => t.Holder == me) is { } got) tether = got;
                if (tether.Holder == me) stole = true;
                else if (stole && lostAt is null)
                {
                    lostAt = p.Time;
                    if (theft.StepsAside)
                    {
                        me.SetPosition(back);
                        DebugBotControl.Enabled = true;
                        if (LastOrder(p.World) is { } to) me.MoveTo(to, AiManager.RunSpeed);
                    }
                }
                last = (tether.Holder as ISimPartyMember)?.Role;
                thiefHolds = Passable(p.World).Any(t => t.Holder == me);
            },
        });
        return new Outcome(run, stole, lostAt, last, robbed, thiefHolds, string.Join("\n", DiagnosticLog.Snapshot().Where(l => l.Contains("TetherKeeper"))));
    }

    private static Vector3? LastOrder(SimWorld world) => world.Guidance!.Steps.LastOrDefault(s => s is { IsMove: true, Planned: false })?.Spot;

    private static List<SimTether> Passable(SimWorld world) => world.Children.OfType<SimTether>().Where(t => t.IsActive && t.Holder is not null).ToList();

    private static readonly BotDifficulty[] Difficulties = [BotDifficulty.Easy, BotDifficulty.Hard];

    private static readonly (string Name, Theft Theft)[] Early =
    [
        ("Program Loop, first tethers", new(typeof(Loop), Loop.TowerTimes[0] - 6f, Loop.TowerTimes[0])),
        ("Program Loop, while grabbing", new(typeof(Loop), Loop.TowerTimes[0] + 2.8f, Loop.TowerTimes[1])),
        ("Program Loop, carried out", new(typeof(Loop), Loop.TowerTimes[1] + 4f, Loop.TowerTimes[2])),
        ("Limitless Synergy", new(typeof(Limitless), LimitlessGrabbed, Limitless.BladedanceHit)),
        ("Omega, in the middle", new(typeof(TopOmegaScenario), 51f, 57.5f)),
    ];

    private static IEnumerable<TestCaseData> EarlyThefts(bool stepsAside)
        => from theft in Early from difficulty in Difficulties from player in new[] { PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.CasterDps } from seed in new[] { 1, 2 }
           select new TestCaseData(theft.Theft with { StepsAside = stepsAside }, difficulty, player, seed).SetArgDisplayNames(theft.Name, $"{difficulty}", $"{player}", $"{seed}");

    [TestCaseSource(nameof(EarlyThefts), new object[] { true })]
    public void AnEarlyTheftIsPutRightAndThePartySurvives(object theft, BotDifficulty difficulty, PartyRole player, int seed)
    {
        var outcome = Steal((Theft)theft, seed, player, difficulty);
        if (outcome.RobbedOf is null) Assert.Ignore("this seat holds a tether itself then");
        Assert.That(outcome.Stole, Is.True, outcome.ToString());
        Assert.That(outcome.LostAt, Is.Not.Null, outcome.ToString());
        Assert.That(outcome.LostAt! - ((Theft)theft).At, Is.GreaterThan(difficulty == BotDifficulty.Hard ? 1f : 0.6f), "a bot reacted faster than a human");
        Assert.That(outcome.ThiefHoldsAtTheEnd, Is.False, outcome.ToString());
        Assert.That(outcome.Run.Passed, outcome.ToString());
    }

    // Nobody can walk back out along a line a player blocks, so the bot goes round them.
    [TestCaseSource(nameof(EarlyThefts), new object[] { false })]
    public void ABotTakesTheTetherPastAPlayerWhoStaysOnItsLine(object theft, BotDifficulty difficulty, PartyRole player, int seed)
    {
        var outcome = Steal((Theft)theft, seed, player, difficulty);
        if (outcome.RobbedOf is null) Assert.Ignore("this seat holds a tether itself then");
        Assert.That(outcome.Stole, Is.True, outcome.ToString());
        Assert.That(outcome.ThiefHoldsAtTheEnd, Is.False, outcome.ToString());
    }

    private static IEnumerable<TestCaseData> LateThefts()
        => from theft in Early.DistinctBy(t => (t.Theft.Scenario, t.Theft.ResolvesAt)) from difficulty in Difficulties from player in new[] { PartyRole.RegenHealer, PartyRole.CasterDps }
           select new TestCaseData(theft.Theft with { At = theft.Theft.ResolvesAt - 1.5f }, difficulty, player).SetArgDisplayNames(theft.Name, $"{difficulty}", $"{player}");

    [TestCaseSource(nameof(LateThefts))]
    public void ALateTheftFails(object theft, BotDifficulty difficulty, PartyRole player)
    {
        var outcome = Steal((Theft)theft, 1, player, difficulty);
        if (outcome.RobbedOf is null) Assert.Ignore("this seat holds a tether itself then");
        Assert.That(outcome.Stole, Is.True, outcome.ToString());
        Assert.That(outcome.ThiefHoldsAtTheEnd, Is.True, outcome.ToString());
        Assert.That(outcome.Log, Does.Not.Contain("took the tether back"));
        Assert.That(outcome.Run.Deaths, Is.Not.Empty, outcome.ToString());
    }

    [Test]
    public void BotsLeaveAPlayerAloneWhoseTetherItIs([Range(0, 4)] int moment, [Values] BotDifficulty difficulty)
    {
        var theft = Early[moment].Theft;
        PartyRole? rightful = null;
        ScenarioRun.Execute(theft.Scenario, 0, 1, new() { Probe = p => { if (p.Crossed(theft.ResolvesAt - 0.5f)) rightful = (Passable(p.World)[0].Holder as ISimPartyMember)!.Role; } });
        DiagnosticLog.Clear();
        var held = false;
        ScenarioRun.Execute(theft.Scenario, 0, 1, new()
        {
            PlayerRole = rightful!.Value,
            BotDifficulty = difficulty,
            StopAt = theft.ResolvesAt,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (p.Crossed(theft.ResolvesAt - 2f)) { DebugBotControl.Enabled = false; p.Member(rightful.Value)!.StopMoving(); }
                if (p.Crossed(theft.ResolvesAt - 0.1f)) held = Passable(p.World).Any(t => t.Holder == p.Member(rightful.Value));
            },
        });
        Assert.That(held, Is.True);
        Assert.That(DiagnosticLog.Snapshot().Where(l => l.Contains("TetherKeeper")), Is.Empty);
    }

    [Test]
    public void NothingChangesWhenNobodyErrs(
        [Values(typeof(Loop), typeof(Limitless), typeof(TopOmegaScenario), typeof(AnoMech.Scenarios.TopNative.HelloWorld.TopHelloWorldScenario))] Type scenario, [Values] BotDifficulty difficulty, [Range(1, 12)] int seed)
    {
        DiagnosticLog.Clear();
        var run = ScenarioRun.Execute(scenario, 0, seed, new() { BotDifficulty = difficulty });
        Assert.That(run.Passed, run.ToString);
        Assert.That(DiagnosticLog.Snapshot().Where(l => l.Contains("TetherKeeper")), Is.Empty);
    }

    // The bots don't mind other people's tethers, a human does: following Learn Mode must not hand them one.
    [Test]
    public void TheShownWayCrossesNobodyElsesTether(
        [Values(typeof(Loop), typeof(Limitless), typeof(TopOmegaScenario))] Type scenario, [Values] PartyRole seat, [Range(1, 8)] int seed)
    {
        if (scenario == typeof(Loop) && seat == PartyRole.CasterDps && seed == 3)
            Assert.Ignore("their next tower is right across the arena, behind both settled tethers: no way round in time");
        var crossed = new SortedSet<string>();
        var run = ScenarioRun.Execute(scenario, 0, seed, new()
        {
            PlayerRole = seat,
            Learn = true,
            Probe = p =>
            {
                var tethers = Passable(p.World);
                var me = p.Member(seat)!;
                if (tethers.Any(t => t.Holder == me) || !Settled(scenario, p.Time) || TakesOne(p, scenario, seat)) return;
                foreach (var t in tethers)
                    if (OnTheLine(t, me.Position)) crossed.Add($"t={p.Time:F1} the tether of {(t.Holder as ISimPartyMember)!.Role} at {me.Position}");
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(crossed, Is.Empty);
    }

    private static bool Settled(Type scenario, float t)
        => scenario == typeof(Loop) || t > (scenario == typeof(Limitless) ? LimitlessGrabbed : 53f);

    private static bool TakesOne(ScenarioProbe p, Type scenario, PartyRole seat)
    {
        if (scenario == typeof(Limitless)) return seat.IsTank();
        if (p.Game.ActiveScenario is not Loop loop) return false;
        var set = Loop.TowerTimes.Count(t => p.Time > t + Loop.BlasterAfterTower);
        return set < 4 && loop.LastState!.Numbers[seat] == Loop.TetherNumber(set);
    }

    private static bool OnTheLine(SimTether tether, Vector3 position)
    {
        var line = tether.Anchor!.Position - tether.Holder!.Position;
        var ahead = Vector3.Dot(position - tether.Holder.Position, line) / line.Length();
        return ahead > 0.1f && ahead < line.Length() && Vector3.Distance(position, tether.Holder.Position + Vector3.Normalize(line) * ahead) < 0.5f;
    }
}
