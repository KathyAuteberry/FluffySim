using System;

namespace AnoMech.Core.Native.Policies;

// Tells a client whose game time has stopped while frames still run. Casts, animations, the UI, zone
// loads and the sim all tick on that time, so a stay in it can neither play nor load the inn again.
internal sealed class ClockStall
{
    public const int FramesToConfirm = 30;
    // Well below ClientClock.MinSpeed, so slow motion never reads as a stall.
    private const float StalledShare = 0.02f;
    private const float MaxFrameSeconds = 0.1f;
    private const float FallbackFrameSeconds = 1f / 60f;

    private int frames;

    // Holds until Reset: once the clock is being driven, its reading says nothing about the cause.
    public bool Stalled { get; private set; }

    // True on the frame that confirms the stall.
    public bool Observe(float realSeconds, float gameSeconds)
    {
        if (Stalled) return false;
        if (!(realSeconds > 0f)) return false;
        frames = gameSeconds >= realSeconds * StalledShare ? 0 : frames + 1;
        return Stalled = frames >= FramesToConfirm;
    }

    public void Reset()
    {
        frames = 0;
        Stalled = false;
    }

    public static float FrameSeconds(float realSeconds)
        => float.IsFinite(realSeconds) && realSeconds > 0f ? MathF.Min(realSeconds, MaxFrameSeconds) : FallbackFrameSeconds;

    // The client reads a factor of 0 as "unused", so only a tiny one stops it.
    public static float UsableFactor(float factor) => factor == 0f || factor >= StalledShare ? factor : 1f;
}
