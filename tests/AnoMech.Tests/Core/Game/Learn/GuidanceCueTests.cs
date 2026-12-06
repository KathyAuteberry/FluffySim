using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Learn;

namespace AnoMech.Tests;

public class GuidanceCueTests
{
    private static GuidanceCue Gaze(CueKind kind, params Vector3[] sources) => new(kind, 0f, 1f, () => sources);

    [Test]
    public void ALookAwayGazePointsAwayFromItsSource()
    {
        var facing = Gaze(CueKind.LookAway, new Vector3(0f, 0f, 10f)).FacingFrom(Vector3.Zero);
        Assert.That(facing, Is.EqualTo(new Vector3(0f, 0f, -1f)));
    }

    [Test]
    public void ALookAtGazePointsAtItsSource()
    {
        var facing = Gaze(CueKind.LookAt, new Vector3(10f, 0f, 0f)).FacingFrom(Vector3.Zero);
        Assert.That(facing, Is.EqualTo(new Vector3(1f, 0f, 0f)));
    }

    [Test]
    public void AGazeHolderIgnoresTheSourceItStandsOn()
    {
        var cue = Gaze(CueKind.LookAway, new Vector3(0f, 0f, 2f), new Vector3(0f, 0f, -2f));
        Assert.That(cue.FacingFrom(new Vector3(0f, 0f, 2.2f)), Is.EqualTo(new Vector3(0f, 0f, 1f)));
    }

    [Test]
    public void FacingIsRightOnlyWhenNoSourceCatchesThePlayer()
    {
        var cue = Gaze(CueKind.LookAway, new Vector3(0f, 0f, 10f));
        Assert.That(cue.IsFacingRight(new Placement(Vector3.Zero, MathF.PI)), Is.True);
        Assert.That(cue.IsFacingRight(new Placement(Vector3.Zero, 0f)), Is.False);
    }
}
