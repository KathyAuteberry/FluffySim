using System;
using AnoMech.Core.Native.Interfaces;
using CSFramework = FFXIVClientStructs.FFXIV.Client.System.Framework.Framework;

namespace AnoMech.Core.Native.Implementations;

// GameSpeedMultiplier is no control: the client recomputes it every frame. A near-zero factor also
// slows the camera, so pause doesn't use this.
internal sealed unsafe class ClientClock : IClientClock, IDisposable
{
    public const float MinSpeed = 0.1f;
    public const float MaxSpeed = 8f;

    private float wanted = 1f;
    private bool applied;
    private float original;

    public float Speed => applied ? wanted : 1f;

    public void SetSpeed(float speed)
    {
        wanted = float.IsFinite(speed) ? Math.Clamp(speed, MinSpeed, MaxSpeed) : 1f;
        Tick();
    }

    public void Tick()
    {
        var fw = CSFramework.Instance();
        if (fw == null) return;
        if (!Natives.Zone.IsActive || MathF.Abs(wanted - 1f) < 0.001f)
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
        fw->FrameDeltaFactor = original;
        DiagnosticLog.Info($"[ClientClock] Client clock handed back (factor {original:0.###}).");
    }

    public void Dispose()
    {
        wanted = 1f;
        var fw = CSFramework.Instance();
        if (fw != null) Restore(fw);
    }
}
