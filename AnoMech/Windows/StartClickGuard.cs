using System;

namespace AnoMech.Windows;

// Start, Restart and Waiting share one place, so the second click of a double click on Start would
// restart the run it just started. Presses right after an accepted one are ignored.
public sealed class StartClickGuard
{
    private const float HoldSeconds = 1f;
    // Loading a run can stall a frame for longer than the hold; the queued click arrives right after.
    private const float LongestCountedFrame = 0.1f;

    private float remaining;

    // Once per drawn frame, before the button.
    public void Tick(float deltaSeconds)
        => remaining = MathF.Max(0f, remaining - MathF.Min(deltaSeconds, LongestCountedFrame));

    public bool Accept()
    {
        if (remaining > 0f) return false;
        remaining = HoldSeconds;
        return true;
    }
}
