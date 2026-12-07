using AnoMech.Core.Native.Interfaces;
using System.Linq;
using AnoMech.Core.SimObjects;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.DmuNative.KefkaSays;

namespace AnoMech.Tests;

public class DmuKefkaSaysLearnTests
{
    private static (ScenarioRun Run, PlayerGuidance? Guidance, DmuKefkaSaysScenario Scenario) Learn(int seed, PartyRole? seat = null, Takeover[]? takeovers = null,
        Action<ScenarioProbe>? probe = null, Action<Configuration>? configure = null)
    {
        PlayerGuidance? guidance = null;
        var scenario = new DmuKefkaSaysScenario();
        var run = ScenarioRun.Execute(typeof(DmuKefkaSaysScenario), 0, seed, new()
        {
            Learn = true,
            PlayerRole = seat,
            Takeovers = takeovers ?? [],
            WriteArtifactsOnFailure = false,
            ScenarioFactory = () => scenario,
            Configure = configure,
            Probe = p =>
            {
                guidance ??= p.World.Guidance;
                probe?.Invoke(p);
            },
        });
        return (run, guidance, scenario);
    }

    [TestCaseSource(nameof(AllSeats))]
    public void LearnModePausesOnceTheSeatsNewDebuffsAreOut(PartyRole seat)
    {
        var pauses = new List<(float At, IReadOnlyList<LearnSheetRow> Rows)>();
        var (run, guidance, scenario) = Learn(seed: 7, seat, probe: p =>
        {
            if (p.Game.Paused && p.Game.LearnAssist is { PausedForRows.Count: > 0 } assist && (pauses.Count == 0 || pauses[^1].At != p.Time))
                pauses.Add((p.Time, assist.PausedForRows));
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(guidance!.Cleared, Is.True);
        var handedOut = scenario.LearnSheet!.Rows.Select(r => r.GivenAt).Distinct().ToArray();
        Assert.That(pauses, Has.Count.InRange(handedOut.Length - 2, handedOut.Length), string.Join(", ", pauses.Select(x => x.At.ToString("F2"))));
        foreach (var (at, rows) in pauses)
        {
            Assert.That(rows, Is.Not.Empty);
            Assert.That(rows.Select(r => r.GivenAt).Distinct().Single(), Is.EqualTo(at - LearnAssist.PauseDelay).Within(0.05f));
        }
    }

    [Test]
    public void SlowMotionRunsWhileThePlayerIsOnTheWayAndNeverOtherwise()
    {
        var slowAt = new List<float>();
        var (run, guidance, _) = Learn(seed: 5, PartyRole.RegenHealer, probe: p =>
        {
            if (Natives.ClientClock.Speed < 1f) slowAt.Add(p.Time);
        });

        Assert.That(run.Passed, run.ToString);
        Assert.That(guidance!.Cleared, Is.True);
        Assert.That(slowAt, Is.Not.Empty);
        Assert.That(Natives.ClientClock.Speed, Is.EqualTo(1f));
        var windows = guidance.Steps.Where(s => s.Deadline is not null)
            .Select(s => (From: MathF.Max(s.IssuedAt, s.Deadline!.Value - LearnAssist.SlowLead), To: s.Deadline!.Value + PlayerGuidance.LateGraceSeconds)).ToArray();
        // The ramp back to 1 lasts a fraction of a second past the window.
        Assert.That(slowAt.Where(t => !windows.Any(w => t >= w.From && t <= w.To + 0.5f)), Is.Empty);
    }

    [Test]
    public void WithTheAssistsOffTheRunNeitherPausesNorSlows()
    {
        var paused = false;
        var slowed = false;
        var (run, _, _) = Learn(seed: 7, PartyRole.MainTank, configure: c => { c.LearnPauseOnNewDebuffs = false; c.LearnSlowMotion = false; }, probe: p =>
        {
            paused |= p.Game.Paused;
            slowed |= Natives.ClientClock.Speed < 1f;
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(paused, Is.False);
        Assert.That(slowed, Is.False);
    }

    private static string Describe(PlayerGuidance guidance)
        => string.Join("\n", guidance.Steps.Select(s => $"{s.Label} {s.Kind} issued {s.IssuedAt:F2} due {s.Deadline:F2} -> {s.Grade} at {s.GradedAt:F2}"));

    [TestCaseSource(nameof(SeatsAndSeeds))]
    public void AStudentWhoFollowsEveryInstructionIsOnTimeEverywhere(PartyRole seat, int seed)
    {
        var (run, guidance, _) = Learn(seed, seat);

        Assert.That(run.Passed, run.ToString);
        Assert.That(guidance!.Cleared, Is.True);
        Assert.That(guidance.Steps.Count(s => s.Grade == StepGrade.OnTime), Is.GreaterThan(8), Describe(guidance));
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

    [Test]
    public void AFakeAccelerationBombTellsThePlayerToKeepMoving()
    {
        for (var seed = 1; seed <= 40; seed++)
        {
            var (run, guidance, scenario) = Learn(seed, PartyRole.PhysRangedDps);
            if (scenario.LastState!.AccelerationBomb(PartyRole.PhysRangedDps) is not { Real: false } bomb) continue;
            Assert.That(run.Passed, run.ToString);
            var step = guidance!.Steps.Single(s => s.Label == "KeepMovingThroughFakeBomb");
            Assert.That(step.Deadline, Is.EqualTo(bomb.ResolvesAt));
            Assert.That(step.Grade, Is.EqualTo(StepGrade.OnTime), Describe(guidance));
            return;
        }
        Assert.Fail("no seed gave the ranged a fake bomb");
    }

    [TestCaseSource(nameof(AllSeats))]
    public void TheSheetListsEveryDebuffOfTheSeatInResolveOrder(PartyRole seat)
    {
        var (_, _, scenario) = Learn(seed: 30 + (int)seat, seat);
        var sheet = scenario.LearnSheet!;
        var bombs = scenario.LastState!.AccelerationBomb(seat) is null ? 0 : 1;

        Assert.That(sheet.Rows, Has.Count.EqualTo(7 + bombs));
        Assert.That(sheet.Rows.Select(r => r.ResolvesAt), Is.Ordered);
        Assert.That(sheet.Rows, Has.All.Matches<LearnSheetRow>(r => r.GivenAt < r.ResolvesAt && r.Cells.Count == sheet.Columns.Count));
    }

    [TestCaseSource(nameof(AllSeats))]
    public void TheSheetSendsThePlayerToTheSameAntilightAsTheStrat(PartyRole seat)
    {
        var (_, guidance, scenario) = Learn(seed: 50 + (int)seat, seat);
        var flood = guidance!.Steps.Single(s => s.Label == "FloodOfNaught");
        var row = scenario.LearnSheet!.Rows.Single(r => r.Cells[0] == "Flood of Naught");
        Assert.That(row.Cells[3], Does.EndWith($"({GuidanceText.Direction(flood.Spot)} side)"));
    }

    private static PartyRole[] AllSeats => System.Enum.GetValues<PartyRole>();

    private static System.Collections.Generic.IEnumerable<object[]> SeatsAndSeeds
        => AllSeats.SelectMany(seat => new[] { 1, 2, 3 }.Select(seed => new object[] { seat, seed + 10 * (int)seat }));

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void BothDeathShrieksTellTheStudentWhereToFaceAndTheStudentFacesThere(int seed)
    {
        var seen = new System.Collections.Generic.List<(float Time, bool Right)>();
        var run = ScenarioRun.Execute(typeof(DmuKefkaSaysScenario), 0, seed, new()
        {
            Learn = true,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (!p.Crossed(80.35f) && !p.Crossed(104.25f)) return;
                if (p.World.Guidance?.ActiveCues.FirstOrDefault(c => c.IsGaze) is { } cue && p.World.Party.Player is { } player)
                    seen.Add((p.Time, cue.IsFacingRight(player.Placement())));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(seen, Has.Count.EqualTo(2), string.Join(", ", seen));
        Assert.That(seen.All(s => s.Right), string.Join(", ", seen));
    }

    [Test]
    public void AnAccelerationBombHolderIsToldToStandStillOrKeepMoving()
    {
        var cued = new System.Collections.Generic.HashSet<CueKind>();
        foreach (var seat in System.Enum.GetValues<PartyRole>())
            ScenarioRun.Execute(typeof(DmuKefkaSaysScenario), 0, 5, new()
            {
                Learn = true,
                PlayerRole = seat,
                WriteArtifactsOnFailure = false,
                Probe = p =>
                {
                    foreach (var cue in p.World.Guidance?.ActiveCues ?? []) if (!cue.IsGaze) cued.Add(cue.Kind);
                },
            });
        Assert.That(cued, Is.Not.Empty);
    }
}

