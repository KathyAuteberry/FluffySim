using System;
using Dalamud.Hooking;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Common.Math;

namespace AnoMech.Core.Native.Implementations;

// A true free camera: parks the scene camera at one world pose — a position and a look-at point —
// for the whole replay, independent of the player and of the orbit math. The engine recomputes the
// scene camera from its orbit target every frame, so this hooks CameraBase.Update, lets the engine
// run, then overwrites the scene camera's position, look-at and rotation.
//
// CameraBase.Update also hides every model the camera is inside, before the overwrite: that check
// sees the orbit camera, which still follows a party member into the bosses. It is answered from
// the parked pose instead, or large bosses vanish whenever the party stacks on them.
//
// UNVERIFIED against retail: that CameraBase.Update (VF3) is the virtual that writes the scene
// camera (UpdateState, VF2, is the next suspect), and that the scene object's rotation convention
// matches CreateWorld's. If the framing comes out wrong, those are the first things to revisit.
internal sealed unsafe class FreeCamera : IDisposable
{
    private delegate void UpdateDelegate(CameraBase* camera);

    private Hook<UpdateDelegate>? updateHook;
    private Hook<CameraBase.Delegates.ShouldDrawGameObject>? shouldDrawHook;
    private Camera* ownedCamera;
    private Vector3 position;
    private Vector3 lookAt;
    private Quaternion rotation;
    private bool active;

    public bool Begin(Vector3 position, Vector3 lookAt)
    {
        var manager = CameraManager.Instance();
        if (manager == null || manager->Camera == null) return false;
        End();
        ownedCamera = manager->Camera;
        this.position = position;
        this.lookAt = lookAt;
        var forward = lookAt - position;
        if (forward.X * forward.X + forward.Y * forward.Y + forward.Z * forward.Z < 1e-6f) forward = new Vector3(0, 0, 1);
        forward = Vector3.Normalize(forward);
        rotation = Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateWorld(position, forward, new Vector3(0, 1, 0)));
        updateHook ??= Plugin.GameInterop.HookFromAddress<UpdateDelegate>(
            (nint)ownedCamera->VirtualTable->Update, UpdateDetour);
        shouldDrawHook ??= Plugin.GameInterop.HookFromAddress<CameraBase.Delegates.ShouldDrawGameObject>(
            CameraBase.Addresses.ShouldDrawGameObject.Value, ShouldDrawDetour);
        try
        {
            shouldDrawHook.Enable();
            updateHook.Enable();
        }
        catch { End(); throw; }
        active = true;
        return true;
    }

    private void UpdateDetour(CameraBase* camera)
    {
        updateHook!.Original(camera);
        if (!active || camera != ownedCamera) return;
        var scene = &camera->SceneCamera;
        scene->Position = position;
        scene->LookAtVector = lookAt;
        scene->Rotation = rotation;
    }

    private bool ShouldDrawDetour(CameraBase* camera, GameObject* gameObject, Vector3* cameraPosition, Vector3* cameraLookAt)
    {
        if (!active || camera != ownedCamera)
            return shouldDrawHook!.Original(camera, gameObject, cameraPosition, cameraLookAt);
        var parkedPosition = position;
        var parkedLookAt = lookAt;
        return shouldDrawHook!.Original(camera, gameObject, &parkedPosition, &parkedLookAt);
    }

    public void End()
    {
        active = false;
        try { updateHook?.Disable(); }
        finally
        {
            try { shouldDrawHook?.Disable(); }
            finally { ownedCamera = null; }
        }
    }

    public void Dispose()
    {
        End();
        updateHook?.Dispose();
        updateHook = null;
        shouldDrawHook?.Dispose();
        shouldDrawHook = null;
    }

    // The live scene camera's world pose, so a good framing can be read off and fed back as pose=.
    // The engine writes the scene camera every frame, so this is the camera's current coordinates.
    public static string DescribePose()
    {
        var manager = CameraManager.Instance();
        if (manager == null || manager->Camera == null) return "no camera available";
        var scene = &manager->Camera->SceneCamera;
        var p = scene->Position;
        var l = scene->LookAtVector;
        return FormattableString.Invariant($"pose={p.X:F2},{p.Y:F2},{p.Z:F2},{l.X:F2},{l.Y:F2},{l.Z:F2}");
    }
}
