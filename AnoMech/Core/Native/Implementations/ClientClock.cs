using System;
using System.Diagnostics;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.Native.Policies;
using CSFramework = FFXIVClientStructs.FFXIV.Client.System.Framework.Framework;

namespace AnoMech.Core.Native.Implementations;

// GameSpeedMultiplier is no control: the client recomputes it every frame. A near-zero factor also
// slows the camera, so pause doesn't use this.
internal sealed unsafe class ClientClock : IClientClock, IDisposable
{
    public const float MinSpeed = 0.1f;
    public const float MaxSpeed = 8f;
    private const double StateLogSeconds = 30;
    // Raised while the client shows its own error box; any value but 0 makes its game time 0.
    // Not in ClientStructs.
    private const int FreezeCountOffset = 0x17D0;

    private readonly ClockStall stall = new();
    private long stateLoggedAt;

    private float wanted = 1f;
    private bool applied;
    private float original;

    public float Speed => applied ? wanted : 1f;

    public void SetSpeed(float speed)
    {
        wanted = float.IsFinite(speed) ? Math.Clamp(speed, MinSpeed, MaxSpeed) : 1f;
        var fw = CSFramework.Instance();
        if (fw != null) ApplySpeed(fw);
    }

    public void Tick()
    {
        var fw = CSFramework.Instance();
        if (fw == null) return;
        KeepRunning(fw);
        ApplySpeed(fw);
    }

    // Through the lift, not only the session: the inn reload runs on the same clock.
    private void KeepRunning(CSFramework* fw)
    {
        if (!Natives.Zone.IsActive && !ZoneControl.GuardArmed)
        {
            if (stall.Stalled) DiagnosticLog.Info(Describe(fw, "Stay over; no longer driving the client's clock"));
            stall.Reset();
            stateLoggedAt = 0;
            return;
        }
        if (stall.Observe(fw->RealFrameDeltaTime, fw->FrameDeltaTime))
            LogState(fw, "The client's game time has stopped; driving it for the rest of the stay");
        else if (stateLoggedAt == 0 || Stopwatch.GetElapsedTime(stateLoggedAt).TotalSeconds >= StateLogSeconds)
            LogState(fw, stall.Stalled ? "Still driving the client's clock" : "Clock state");
        // The next-frame override outranks both the freeze count and the lasting override, and the
        // client clears it every frame, so nothing is left behind.
        if (stall.Stalled) fw->NextFrameDeltaTimeOverride = ClockStall.FrameSeconds(fw->RealFrameDeltaTime);
    }

    private void LogState(CSFramework* fw, string what)
    {
        stateLoggedAt = Stopwatch.GetTimestamp();
        DiagnosticLog.Info(Describe(fw, what));
    }

    private static string Describe(CSFramework* fw, string what)
        => $"[ClientClock] {what}: real frame {fw->RealFrameDeltaTime:G4}s, game frame {fw->FrameDeltaTime:G4}s, "
         + $"factor {fw->FrameDeltaFactor:G4}, override {fw->FrameDeltaTimeOverride:G4}, next override {fw->NextFrameDeltaTimeOverride:G4}, "
         + $"freeze count {*(int*)((byte*)fw + FreezeCountOffset)}, speed multiplier {fw->GameSpeedMultiplier:G4}.";

    private void ApplySpeed(CSFramework* fw)
    {
        if (!stall.Stalled && (!Natives.Zone.IsActive || MathF.Abs(wanted - 1f) < 0.001f))
        {
            Restore(fw);
            return;
        }
        if (!applied)
        {
            original = fw->FrameDeltaFactor;
            applied = true;
            DiagnosticLog.Info($"[ClientClock] Running the client at {wanted:0.##}x (factor was {original:0.###}).");
        }
        fw->FrameDeltaFactor = wanted;
    }

    private void Restore(CSFramework* fw)
    {
        if (!applied) return;
        applied = false;
        original = ClockStall.UsableFactor(original);
        fw->FrameDeltaFactor = original;
        DiagnosticLog.Info($"[ClientClock] Client clock handed back (factor {original:0.###}).");
    }

    public void Dispose()
    {
        wanted = 1f;
        stall.Reset();
        var fw = CSFramework.Instance();
        if (fw != null) Restore(fw);
    }
}
