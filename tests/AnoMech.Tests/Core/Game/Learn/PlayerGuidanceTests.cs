using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Geometry;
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
    public void ATighterReachToleranceRejectsAHalfYalmMiss()
    {
        var guidance = new PlayerGuidance(() => now, () => null, position: () => here, reachTolerance: 0.25f);
        using (guidance.Order("DodgeSlap", 5f)) guidance.Moved(new Vector3(9f, 0f, 0f));
        At(guidance, 4f, new Vector3(8.5f, 0f, 0f));
        At(guidance, 5f);
        At(guidance, 5f + PlayerGuidance.LateGraceSeconds + 0.1f);
        Assert.That(guidance.Steps.Single().Grade, Is.EqualTo(StepGrade.WrongPlace));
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

    [Test]
    public void APlannedStepBecomesTheStepWhenItsOrderComes()
    {
        var guidance = Guidance();
        using (guidance.Order("DodgeImplosion", 3f)) guidance.Moved(new Vector3(5f, 0f, 5f));
        guidance.Plan("DodgeSlap", 6f, new Vector3(9f, 0f, 0f));
        Assert.That(guidance.Upcoming, Has.Count.EqualTo(1));
        At(guidance, 3f, new Vector3(5f, 0f, 5f));
        now = 4f;
        using (guidance.Order("DodgeSlap", 6f)) guidance.Moved(new Vector3(9.5f, 0f, 0f));
        Assert.That(guidance.Upcoming, Is.Empty);
        Assert.That(guidance.CurrentMove!.Label, Is.EqualTo("DodgeSlap"));
        Assert.That(guidance.CurrentMove.IssuedAt, Is.EqualTo(0f), "keeps the time it was first shown");
        Assert.That(guidance.CurrentMove.Spot.X, Is.EqualTo(9.5f));
    }

    [Test]
    public void APlannedStepNeverOrderedIsDroppedAfterItsDeadline()
    {
        var guidance = Guidance();
        guidance.Plan("DodgeSlap", 2f, new Vector3(9f, 0f, 0f));
        At(guidance, 2.1f);
        Assert.That(guidance.Upcoming, Is.Empty);
        Assert.That(guidance.Steps, Is.Empty);
    }

    [Test]
    public void AStandSpotInsideAnObstacleIsAimedJustOutsideIt()
    {
        var field = new ObstacleField();
        field.Add(new CircleObstacle(new Vector2(0f, 0f), 3f));
        var guidance = new PlayerGuidance(() => now, () => null, position: () => here, obstacles: field);
        using (guidance.Order("StackCentre", 5f)) guidance.Moved(new Vector3(0.5f, 0f, 0f));
        Assert.That(new Vector2(guidance.CurrentMove!.Aim.X, guidance.CurrentMove.Aim.Z).Length(), Is.GreaterThan(3f));
    }

    [Test]
    public void TheRouteGoesRoundAnObstacleInTheWay()
    {
        var field = new ObstacleField();
        field.Add(new CircleObstacle(new Vector2(0f, 0f), 3f));
        var guidance = new PlayerGuidance(() => now, () => null, position: () => here, obstacles: field);
        using (guidance.Order("Cross", 5f)) guidance.Moved(new Vector3(0f, 0f, 10f));
        var route = guidance.Route(new Vector3(0f, 0f, -10f), guidance.CurrentMove!);
        Assert.That(route.Min(p => new Vector2(p.X, p.Z).Length()), Is.GreaterThan(2.9f));
        Assert.That(route[^1].Z, Is.EqualTo(10f).Within(0.01f));
    }

    private const uint HallowedGround = 30;

    [Test]
    public void AnActionToPressDisappearsOncePressed()
    {
        var guidance = Guidance();
        using (guidance.Order("Invuln", 5f)) guidance.ActionOrdered(HallowedGround, null);
        At(guidance, 2f);
        Assert.That(guidance.OpenActions.Single().ActionId, Is.EqualTo(HallowedGround));
        guidance.ActionUsed(HallowedGround);
        Assert.That(guidance.OpenActions, Is.Empty);
        using (guidance.Order("Invuln", 5f)) guidance.ActionOrdered(HallowedGround, null);
        Assert.That(guidance.OpenActions, Is.Empty, "asked for again before its deadline");
        At(guidance, 5f);
        Assert.That(guidance.Steps.Single().Grade, Is.EqualTo(StepGrade.OnTime));
    }

    [Test]
    public void AnActionToPressDisappearsOnceItIsTooLate()
    {
        var guidance = Guidance();
        using (guidance.Order("Invuln", 5f)) guidance.ActionOrdered(HallowedGround, null);
        At(guidance, 5.1f);
        Assert.That(guidance.OpenActions, Is.Empty);
        guidance.ActionUsed(HallowedGround);
        At(guidance, 5.2f);
        Assert.That(guidance.Steps.Single().Grade, Is.EqualTo(StepGrade.Late));
    }

    [Test]
    public void AnActionAlreadyInEffectIsNotAskedFor()
    {
        var guidance = new PlayerGuidance(() => now, () => null, position: () => here, inEffect: id => id == HallowedGround);
        using (guidance.Order("Invuln", 5f)) guidance.ActionOrdered(HallowedGround, null);
        Assert.That(guidance.OpenActions, Is.Empty);
        At(guidance, 5f);
        Assert.That(guidance.Steps.Single().Grade, Is.EqualTo(StepGrade.OnTime));
    }
}
