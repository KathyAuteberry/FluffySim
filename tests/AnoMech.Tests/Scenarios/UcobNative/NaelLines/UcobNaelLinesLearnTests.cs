using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.UcobNative;
using AnoMech.Scenarios.UcobNative.NaelLines;

namespace AnoMech.Tests;

public class UcobNaelLinesLearnTests
{
    private static (ScenarioRun Run, PlayerGuidance? Guidance, UcobNaelLinesScenario Scenario) Learn(int seed, PartyRole? seat = null, Takeover[]? takeovers = null)
    {
        PlayerGuidance? guidance = null;
        var scenario = new UcobNaelLinesScenario();
        var run = ScenarioRun.Execute(typeof(UcobNaelLinesScenario), 0, seed, new()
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
        => string.Join("\n", guidance.Steps.Select(s => $"{s.Label} {s.Kind} issued {s.IssuedAt:F2} due {s.Deadline:F2} -> {s.Grade} at {s.GradedAt:F2}"));

    [TestCaseSource(nameof(SeatsAndSeeds))]
    public void AStudentWhoFollowsEveryInstructionIsOnTimeEverywhere(PartyRole seat, int seed)
    {
        var (run, guidance, _) = Learn(seed, seat);

        Assert.That(run.Passed, run.ToString);
        Assert.That(guidance!.Cleared, Is.True);
        Assert.That(guidance.Steps.Count(s => s.Grade == StepGrade.OnTime), Is.GreaterThan(5), Describe(guidance));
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
    public void TheSheetListsTheQuotesAndTheSeatsOwnDebuffsInResolveOrder(PartyRole seat)
    {
        var (_, _, scenario) = Learn(seed: 30 + (int)seat, seat);
        var state = scenario.LastState!;
        var rows = scenario.LearnSheet!.Rows;
        var own = state.Lightnings.Count(l => l.Contains(seat)) + state.Fires.Count(f => f == seat)
                  + state.Dooms.Count(d => d.Contains(seat)) + (state.RavenDive == seat ? 1 : 0);
        Assert.That(rows, Has.Count.EqualTo(3 + own));
        Assert.That(rows.Select(r => r.ResolvesAt), Is.Ordered);
    }

    [TestCase(true, 41)]
    [TestCase(false, 42)]
    public void LearnModePausesOnEachQuoteDecodesItAndResumes(bool chariots, int seed)
    {
        FakeGame? native = null;
        var pauses = new System.Collections.Generic.Dictionary<float, LearnNote[]>();
        var scenario = new UcobNaelLinesScenario();
        var run = ScenarioRun.Execute(typeof(UcobNaelLinesScenario), 0, seed, new()
        {
            Learn = true,
            PlayerRole = PartyRole.RegenHealer,
            WriteArtifactsOnFailure = false,
            ScenarioFactory = () => scenario,
            ConfigureNative = game => native = game,
            Overrides = o =>
            {
                var nael = (UcobNaelLinesStateOverrides)o;
                (nael.FirstLineChariot, nael.SecondLineChariot, nael.ThirdLineChariot) = (chariots, chariots, chariots);
            },
            Probe = p =>
            {
                if (p.Game.LearnAssist is { AutoPaused: true, PausedForNotes.Count: > 0 } assist)
                    pauses.TryAdd(p.Time, assist.PausedForNotes.ToArray());
            },
        });

        Assert.That(run.Passed, run.ToString);
        var spoken = native!.Timeline.Rows.Where(r => r["kind"] == "npc_yell").Select(r => ushort.Parse(r["id"])).ToArray();
        Assert.That(spoken, Has.Length.EqualTo(3));
        var quoteTimes = new[] { UcobNaelLinesScenario.FirstQuoteAt, UcobNaelLinesScenario.SecondQuoteAt, UcobNaelLinesScenario.ThirdQuoteAt };
        var firstAttacks = new[] { UcobNaelLinesScenario.DynamoAt, UcobNaelLinesScenario.BeamAt, UcobNaelLinesScenario.RavenDiveAt };
        Assert.That(pauses.Keys, Has.Count.EqualTo(3));
        foreach (var ((time, notes), i) in pauses.OrderBy(p => p.Key).Select((p, i) => (p, i)))
        {
            Assert.That(time, Is.InRange(quoteTimes[i] + LearnAssist.PauseDelay - 0.05f, firstAttacks[i] - 2f));
            var quote = UcobNaelQuotes.All[spoken[i]];
            Assert.That(notes, Has.Length.EqualTo(1));
            var text = string.Join("\n", notes[0].Lines);
            Assert.That(text, Does.Contain(quote.Text));
            foreach (var keyword in quote.Keywords) Assert.That(text, Does.Contain($"\"{keyword.Word}\" = {keyword.Mechanic.Name}"));
            Assert.That(text, Does.Contain($"So: {UcobNaelQuotes.Order(quote)}."));
        }
    }

    [Test]
    public void TheTimelineIsInResolveOrder()
        => Assert.That(new UcobNaelLinesScenario().LearnTimeline.Select(m => m.Time), Is.Ordered);

    private static PartyRole[] AllSeats => System.Enum.GetValues<PartyRole>();

    private static System.Collections.Generic.IEnumerable<object[]> SeatsAndSeeds
        => AllSeats.SelectMany(seat => new[] { 1, 2, 3 }.Select(seed => new object[] { seat, seed + 10 * (int)seat }));
}
