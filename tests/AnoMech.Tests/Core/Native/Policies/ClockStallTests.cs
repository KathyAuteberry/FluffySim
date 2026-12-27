using AnoMech.Core.Native.Implementations;
using AnoMech.Core.Native.Policies;

namespace AnoMech.Tests;

public class ClockStallTests
{
    private const float Frame = 1f / 90f;

    private static bool Run(ClockStall stall, int frames, float real, float game)
    {
        var confirmed = false;
        for (var i = 0; i < frames; i++) confirmed |= stall.Observe(real, game);
        return confirmed;
    }

    [TestCase(0f)]
    [TestCase(1e-6f)]
    [TestCase(float.NaN)]
    public void ConfirmsStoppedGameTimeOnce(float game)
    {
        var stall = new ClockStall();
        Assert.That(Run(stall, ClockStall.FramesToConfirm - 1, Frame, game), Is.False);
        Assert.That(stall.Observe(Frame, game), Is.True);
        Assert.That(stall.Observe(Frame, game), Is.False);
        Assert.That(stall.Stalled, Is.True);
    }

    [TestCase(1f)]
    [TestCase(ClientClock.MinSpeed)]
    [TestCase(ClientClock.MaxSpeed)]
    public void NeverConfirmsASpeedTheSimAsksFor(float speed)
        => Assert.That(Run(new ClockStall(), 1000, Frame, Frame * speed), Is.False);

    [Test]
    public void ShortHitchIsNoStall()
    {
        var stall = new ClockStall();
        for (var i = 0; i < 10; i++)
        {
            Run(stall, ClockStall.FramesToConfirm - 1, Frame, 0f);
            stall.Observe(Frame, Frame);
        }
        Assert.That(stall.Stalled, Is.False);
    }

    [Test]
    public void HoldsWhileDrivenUntilReset()
    {
        var stall = new ClockStall();
        Run(stall, ClockStall.FramesToConfirm, Frame, 0f);
        Run(stall, 100, Frame, Frame);
        Assert.That(stall.Stalled, Is.True);
        stall.Reset();
        Assert.That(stall.Stalled, Is.False);
        Assert.That(stall.Observe(Frame, 0f), Is.False);
    }

    [TestCase(0.01f, 0.01f)]
    [TestCase(5f, 0.1f)]
    [TestCase(0f, 1f / 60f)]
    [TestCase(-1f, 1f / 60f)]
    [TestCase(float.NaN, 1f / 60f)]
    public void DrivesWithTheRealFrameTimeWithinBounds(float real, float expected)
        => Assert.That(ClockStall.FrameSeconds(real), Is.EqualTo(expected));

    [TestCase(0f, 0f)]
    [TestCase(1f, 1f)]
    [TestCase(0.5f, 0.5f)]
    [TestCase(1e-6f, 1f)]
    [TestCase(-1f, 1f)]
    [TestCase(float.NaN, 1f)]
    public void NeverHandsBackAFactorThatStopsTheClient(float factor, float expected)
        => Assert.That(ClockStall.UsableFactor(factor), Is.EqualTo(expected));
}
