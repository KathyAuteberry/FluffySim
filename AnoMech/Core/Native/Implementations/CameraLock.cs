using System;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Control;

namespace AnoMech.Core.Native.Implementations;

// Holds one camera angle for a whole run so a game recording and a web recording can share it.
// The engine recomputes the camera every frame from input, smoothing, collision and zoom easing,
// so the lock is re-applied every tick rather than set once.
//
// UNVERIFIED against retail: the web camera and this one describe the same orbit with opposite
// signs. The web yaw is the direction the camera looks from (yaw = PI puts the camera south of the
// player) and its pitch is positive with the camera above; DirH is 0 at north and grows clockwise
// and DirV is positive looking up. The mapping below assumes DirH is the compass bearing of the
// camera's position around its target. /fluffysim cam prints the raw angles to calibrate against.
internal sealed unsafe class CameraLock : IDisposable
{
    private const float Deg2Rad = (float)(Math.PI / 180);

    private Camera* camera;
    private CameraSnapshot? saved;
    private float yaw = float.NaN;
    private float pitch = float.NaN;
    private float distance = float.NaN;

    // yaw/pitch in degrees, distance in metres, all in the web camera's convention.
    public bool Begin(float yawDeg, float pitchDeg, float distance)
    {
        var manager = CameraManager.Instance();
        if (manager == null || manager->Camera == null) return false;
        End();
        camera = manager->Camera;
        saved = CameraSnapshot.Capture(camera);
        yaw = -yawDeg * Deg2Rad;
        pitch = -pitchDeg * Deg2Rad;
        this.distance = distance;
        Apply();
        return true;
    }

    public void Tick() => Apply();

    private void Apply()
    {
        if (camera == null || saved == null) return;
        if (!float.IsNaN(yaw)) camera->DirH = yaw;
        if (!float.IsNaN(pitch)) camera->DirV = pitch;
        if (!float.IsNaN(distance))
        {
            camera->Distance = distance;
            camera->InterpDistance = distance;
            camera->SavedDistance = distance;
        }
    }

    public void End()
    {
        var manager = CameraManager.Instance();
        if (saved is { } keep && manager != null && manager->Camera == camera)
            keep.Restore(camera);
        saved = null;
        camera = null;
        yaw = pitch = distance = float.NaN;
    }

    // The live camera's raw angles, for calibrating the mapping above.
    public static string Describe()
    {
        var manager = CameraManager.Instance();
        if (manager == null || manager->Camera == null) return "no camera available";
        var c = manager->Camera;
        return FormattableString.Invariant($"DirH {c->DirH * 180 / Math.PI:F1}° (raw {c->DirH:F3}), DirV {c->DirV * 180 / Math.PI:F1}° (raw {c->DirV:F3}), Distance {c->Distance:F2}, FoV {c->FoV * 180 / Math.PI:F1}°");
    }

    public void Dispose() => End();
}
