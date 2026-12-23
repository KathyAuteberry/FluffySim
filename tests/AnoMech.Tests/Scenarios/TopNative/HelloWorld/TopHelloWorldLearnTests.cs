using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.TopNative.HelloWorld;
using static AnoMech.Scenarios.TopNative.TopNativeConstants;

namespace AnoMech.Tests;

public class TopHelloWorldLearnTests
{
    private static (ScenarioRun Run, PlayerGuidance? Guidance, TopHelloWorldScenario Scenario) Learn(int seed, PartyRole? seat = null, Takeover[]? takeovers = null)
    {
        PlayerGuidance? guidance = null;
        var scenario = new TopHelloWorldScenario();
        var run = ScenarioRun.Execute(typeof(TopHelloWorldScenario), 0, seed, new()
        {
            Learn = true,
            PlayerRole = seat,
            Takeovers = takeovers ?? [],
            WriteArtifactsOnFailure = false,
            ScenarioFactory = () => scenario,
            Probe = p => guidance ??= p.World.Guidance,
        });
        return (run, guidance, scenario);
    }

    private static string Describe(PlayerGuidance guidance)
        => string.Join("\n", guidance.Steps.Select(s => $"{s.Label} {s.Kind} issued {s.IssuedAt:F2} due {s.Deadline:F2} -> {s.Grade} at {s.GradedAt:F2} spot {s.Spot}"));

    [TestCaseSource(nameof(SeatsAndSeeds))]
    public void AStudentWhoFollowsEveryInstructionIsOnTimeEverywhere(PartyRole seat, int seed)
    {
        var (run, guidance, _) = Learn(seed, seat);

        Assert.That(run.Passed, run.ToString);
        Assert.That(guidance!.Cleared, Is.True);
        Assert.That(guidance.Steps.Count(s => s.Grade == StepGrade.OnTime), Is.GreaterThanOrEqualTo(8), Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Grade is not (StepGrade.OnTime or StepGrade.Skipped)), Is.Empty, Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Deadline is null), Is.Empty, Describe(guidance));
    }

    [Test]
    public void AStudentWhoNeverMovesIsGradedAndDoesNotClear()
    {
        var (_, guidance, _) = Learn(seed: 3, PartyRole.MeleeDpsA, [new Takeover(At: 0f, TeleportTo: null)]);
        Assert.That(guidance!.Cleared, Is.False);
        Assert.That(guidance.Steps.Any(s => s.Grade is StepGrade.WrongPlace or StepGrade.Failed), Describe(guidance));
    }

    [TestCaseSource(nameof(AllSeats))]
    public void TheSheetShowsTheSeatsRoleInEveryLoop(PartyRole seat)
    {
        var (_, _, scenario) = Learn(seed: 30 + (int)seat, seat);
        var sheet = scenario.LearnSheet!;

        Assert.That(sheet.Rows, Has.Count.EqualTo(TopHelloWorldState.Loops));
        Assert.That(sheet.Rows.Select(r => r.ResolvesAt), Is.Ordered);
        Assert.That(sheet.Rows, Has.All.Matches<LearnSheetRow>(r => r.GivenAt < r.ResolvesAt && r.Cells.Count == sheet.Columns.Count));
    }

    // Bots shrug off a carrier they brush past, a human takes the Nisi: following the steps must not hand them one.
    [TestCaseSource(nameof(SeatsAndSeeds))]
    public void TheShownWayBrushesNoCarrier(PartyRole seat, int seed)
    {
        var brushed = new System.Collections.Generic.SortedSet<string>();
        var scenario = new TopHelloWorldScenario();
        ScenarioRun.Execute(typeof(TopHelloWorldScenario), 0, seed, new()
        {
            Learn = true,
            PlayerRole = seat,
            ScenarioFactory = () => scenario,
            Probe = p =>
            {
                var me = p.Member(seat)!;
                if (Nisis.Any(n => me.HasStatus(n.Nisi))) return;
                foreach (var role in AllSeats.Where(r => r != seat))
                foreach (var (nisi, debugger) in Nisis)
                {
                    if (!p.Member(role)!.HasStatus(nisi) || me.HasStatus(debugger) || MeantToTakeOne(p.Time, scenario.LastState!, seat)) continue;
                    var gap = System.Numerics.Vector3.Distance(me.Position, p.Member(role)!.Position);
                    if (gap <= TopHelloWorldScenario.TouchDistance) brushed.Add($"t={p.Time:F1} {role} at {gap:F1}y");
                }
            },
        });
        Assert.That(brushed, Is.Empty);
    }

    private static readonly (ushort Nisi, ushort Debugger)[] Nisis =
        [(StatusId.CriticalPerformanceBug, StatusId.PerformanceDebugger), (StatusId.CriticalUnderflowBug, StatusId.UnderflowDebugger)];

    private static bool MeantToTakeOne(float time, TopHelloWorldState state, PartyRole seat)
        => Enumerable.Range(0, TopHelloWorldState.Loops - 1).Any(loop => time >= TopHelloWorldScenario.ResolveTime(loop) && time <= TopHelloWorldScenario.ResolveTime(loop) + 6f
            && state.RoleOf(seat, loop) is (HelloRole.Local or HelloRole.Remote));

    private static PartyRole[] AllSeats => System.Enum.GetValues<PartyRole>();

    private static System.Collections.Generic.IEnumerable<object[]> SeatsAndSeeds
        => AllSeats.SelectMany(seat => new[] { 1, 2, 3 }.Select(seed => new object[] { seat, seed + 10 * (int)seat }));
}
