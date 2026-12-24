using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.FruNative.UltimateRelativity;

namespace AnoMech.Tests;

public class FruUltimateRelativityLearnTests
{
    private static (ScenarioRun Run, PlayerGuidance? Guidance) Learn(int strat, int seed, PartyRole? seat = null, Takeover[]? takeovers = null)
    {
        PlayerGuidance? guidance = null;
        var run = ScenarioRun.Execute(typeof(FruUltimateRelativityScenario), strat, seed, new()
        {
            Learn = true,
            PlayerRole = seat,
            Takeovers = takeovers ?? [],
            WriteArtifactsOnFailure = false,
            Probe = p => guidance ??= p.World.Guidance,
        });
        return (run, guidance);
    }

    private static string Describe(PlayerGuidance guidance)
        => string.Join("\n", guidance.Steps.Select(s => $"{s.Label} {s.Kind} issued {s.IssuedAt:F2} due {s.Deadline:F2} -> {s.Grade} at {s.GradedAt:F2} spot {s.Spot}"));

    [TestCaseSource(nameof(StratsSeatsAndSeeds))]
    public void AStudentWhoFollowsEveryInstructionIsOnTimeEverywhere(int strat, PartyRole seat, int seed)
    {
        var (run, guidance) = Learn(strat, seed, seat);

        Assert.That(run.Passed, run.ToString);
        Assert.That(guidance!.Cleared, Is.True);
        Assert.That(guidance.Steps.Count(s => s.Grade == StepGrade.OnTime), Is.GreaterThanOrEqualTo(6), Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Grade is not (StepGrade.OnTime or StepGrade.Skipped)), Is.Empty, Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Deadline is null), Is.Empty, Describe(guidance));
    }

    [TestCase(PartyRole.MainTank)] [TestCase(PartyRole.CasterDps)]
    public void EveryoneButTheShadoweyeIsToldToLookAwayAndDoes(PartyRole seat)
    {
        bool? facingRight = null;
        GuidanceCue? cue = null;
        var run = ScenarioRun.Execute(typeof(FruUltimateRelativityScenario), 0, 7, new()
        {
            Learn = true,
            PlayerRole = seat,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (!p.Crossed(56.8f) || p.World.Guidance is not { } guidance) return;
                cue = guidance.ActiveCues.FirstOrDefault(c => c.IsGaze);
                if (cue is not null && p.World.Party.Player is { } player) facingRight = cue.IsFacingRight(player.Placement());
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(cue?.Kind, Is.EqualTo(CueKind.LookAway));
        Assert.That(facingRight, Is.True);
    }

    [TestCase(0)] [TestCase(1)]
    public void OnlyTheDebuffsPauseTheRun(int strat)
    {
        var pauses = new System.Collections.Generic.List<float>();
        var run = ScenarioRun.Execute(typeof(FruUltimateRelativityScenario), strat, 4, new()
        {
            Learn = true,
            PlayerRole = PartyRole.RegenHealer,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (p.Game.LearnAssist?.AutoPaused == true && !pauses.Contains(p.Time)) pauses.Add(p.Time);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(pauses, Has.Count.EqualTo(1), string.Join(", ", pauses));
        Assert.That(pauses[0], Is.EqualTo(FruUltimateRelativityLearnSheet.DebuffsAt + LearnAssist.PauseDelay).Within(0.05f));
    }

    [Test]
    public void AStudentWhoNeverMovesIsGradedAndDoesNotClear()
    {
        var (_, guidance) = Learn(0, seed: 3, PartyRole.MeleeDpsA, [new Takeover(At: 0f, TeleportTo: null)]);
        Assert.That(guidance!.Cleared, Is.False);
        Assert.That(guidance.Steps.Any(s => s.Grade is StepGrade.WrongPlace or StepGrade.Failed), Describe(guidance));
    }

    private static PartyRole[] AllSeats => System.Enum.GetValues<PartyRole>();

    private static System.Collections.Generic.IEnumerable<object[]> StratsSeatsAndSeeds
        => new[] { 0, 1 }.SelectMany(strat => AllSeats.SelectMany(seat =>
            new[] { 1, 2 }.Select(seed => new object[] { strat, seat, seed + 10 * (int)seat + 100 * strat })));
}
