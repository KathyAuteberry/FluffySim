using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Learn;

namespace AnoMech.Tests;

public class PlayerGuidanceTests
{
    private float now;
    private Vector3 here;

    private PlayerGuidance Guidance() => new(() => now, () => null, position: () => here);

    private void At(PlayerGuidance guidance, float time, Vector3? position = null)
    {
        now = time;
        if (position is { } p) here = p;
        guidance.Tick();
    }

    [SetUp]
    public void Reset()
    {
        now = 0f;
        here = Vector3.Zero;
    }

    [Test]
    public void StandingOnTheSpotAtTheDeadlineIsOnTime()
    {
        var guidance = Guidance();
        using (guidance.Order("DodgeSlap", 5f)) guidance.Moved(new Vector3(9f, 0f, 0f));
        At(guidance, 4f, new Vector3(8.5f, 0f, 0f));
        At(guidance, 5f);
        Assert.That(guidance.Steps.Single().Grade, Is.EqualTo(StepGrade.OnTime));
    }

    [Test]
    public void ArrivingWithinTheGraceIsLate()
    {
        var guidance = Guidance();
        using (guidance.Order("DodgeSlap", 5f)) guidance.Moved(new Vector3(9f, 0f, 0f));
        At(guidance, 5f);
        At(guidance, 5.5f, new Vector3(9f, 0f, 0f));
        Assert.That(guidance.Steps.Single().Grade, Is.EqualTo(StepGrade.Late));
    }

    [Test]
    public void NeverArrivingIsTheWrongPlace()
    {
        var guidance = Guidance();
        using (guidance.Order("DodgeSlap", 5f)) guidance.Moved(new Vector3(9f, 0f, 0f));
        At(guidance, 5f);
        At(guidance, 5f + PlayerGuidance.LateGraceSeconds + 0.1f);
        Assert.That(guidance.Steps.Single().Grade, Is.EqualTo(StepGrade.WrongPlace));
    }

    [Test]
    public void ANewOrderBeforeTheDeadlineSkipsTheOldStep()
    {
        var guidance = Guidance();
        using (guidance.Order("StackCentre", 10f)) guidance.Moved(Vector3.Zero);
        now = 3f;
        using (guidance.Order("GrabNewTether", 6f)) guidance.Moved(new Vector3(0f, 0f, -14f));
        Assert.That(guidance.Steps.Select(s => s.Grade), Is.EqualTo(new[] { StepGrade.Skipped, StepGrade.Pending }));
        Assert.That(guidance.CurrentMove!.Label, Is.EqualTo("GrabNewTether"));
    }

    [Test]
    public void ANewOrderOnTheDeadlineFrameStillGradesTheOldStep()
    {
        var guidance = Guidance();
        using (guidance.Order("GrabNewTether", 4f)) guidance.Moved(new Vector3(0f, 0f, -14f));
        At(guidance, 3.9f, new Vector3(0f, 0f, -14f));
        now = 4.01f;
        using (guidance.Order("PullTether", 7f)) guidance.Moved(new Vector3(10f, 0f, -10f));
        Assert.That(guidance.Steps[0].Grade, Is.EqualTo(StepGrade.OnTime));
    }

    [Test]
    public void AnOrderWithoutContextRefinesTheOpenStep()
    {
        var guidance = Guidance();
        using (guidance.Order("PullTether", 8f)) guidance.Moved(new Vector3(5f, 0f, 0f));
        now = 2f;
        guidance.Moved(new Vector3(6f, 0f, 0f));
        Assert.That(guidance.Steps, Has.Count.EqualTo(1));
        Assert.That(guidance.Steps[0].Spot, Is.EqualTo(new Vector3(6f, 0f, 0f)));
        Assert.That(guidance.Steps[0].Deadline, Is.EqualTo(8f));
    }

    [Test]
    public void TheSameOrderAgainUpdatesItsStep()
    {
        var guidance = Guidance();
        using (guidance.Order("KeepClearOfThunder", 4f)) guidance.Moved(new Vector3(10f, 0f, 0f));
        now = 0.4f;
        using (guidance.Order("KeepClearOfThunder", 4f)) guidance.Moved(new Vector3(11f, 0f, 0f));
        Assert.That(guidance.Steps, Has.Count.EqualTo(1));
        Assert.That(guidance.Steps[0].Spot.X, Is.EqualTo(11f));
    }

    [Test]
    public void TheOrderScopeRestoresTheOuterOne()
    {
        var guidance = Guidance();
        using (guidance.Order("Outer", 9f))
        {
            using (guidance.Order("Inner", 3f)) { }
            guidance.Moved(Vector3.Zero);
        }
        Assert.That(guidance.Steps.Single().Label, Is.EqualTo("Outer"));
    }

    [Test]
    public void AnActionPressedAfterItsDeadlineIsLate()
    {
        var guidance = Guidance();
        using (guidance.Order("InvulnIfThePlanSaysSo", 2f)) guidance.ActionOrdered(43, null);
        At(guidance, 2f);
        guidance.ActionUsed(43);
        At(guidance, 2.5f);
        Assert.That(guidance.Steps.Single().Grade, Is.EqualTo(StepGrade.Late));
    }

    [Test]
    public void ASprintBeforeTheWalkMarksTheNewStepNotTheOldOne()
    {
        var guidance = Guidance();
        using (guidance.Order("StackCentre", 2f)) guidance.Moved(Vector3.Zero);
        now = 1f;
        using (guidance.Order("DodgeSlap", 3f))
        {
            guidance.Sprinted();
            guidance.Moved(new Vector3(9f, 0f, 0f));
        }
        Assert.That(guidance.Steps.Select(s => s.Sprint), Is.EqualTo(new[] { false, true }));
    }

    [Test]
    public void SprintMarksTheCurrentMove()
    {
        var guidance = Guidance();
        using (guidance.Order("DodgeSlap", 2f))
        {
            guidance.Sprinted();
            guidance.Moved(new Vector3(9f, 0f, 0f));
            guidance.Sprinted();
        }
        Assert.That(guidance.CurrentMove!.Sprint, Is.True);
    }

    [Test]
    public void GoingDownFailsEveryOpenTimedStepAndBlocksTheClear()
    {
        var guidance = Guidance();
        using (guidance.Order("DodgeSlap", 5f)) guidance.Moved(new Vector3(9f, 0f, 0f));
        using (guidance.Order("Invuln", 5f)) guidance.ActionOrdered(43, null);
        guidance.OnPlayerDown();
        guidance.OnRunFinished();
        Assert.That(guidance.Steps.Select(s => s.Grade), Is.All.EqualTo(StepGrade.Failed));
        Assert.That(guidance.Cleared, Is.False);
    }
}
