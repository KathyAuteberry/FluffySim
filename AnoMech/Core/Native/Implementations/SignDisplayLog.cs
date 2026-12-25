using System;
using System.Collections.Generic;
using AnoMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.System.Framework;
using FFXIVClientStructs.FFXIV.Client.UI;

namespace AnoMech.Core.Native.Implementations;

// Diagnostic: when the client really draws a party sign over a head after it was placed, and if it
// doesn't, whether it lost the sign or has no nameplate to draw it on.
internal static unsafe class SignDisplayLog
{
    private const float GivesUpAfter = 8f;

    private sealed class Pending(Sign sign, ulong target, long at)
    {
        public Sign Sign { get; } = sign;
        public ulong Target { get; } = target;
        public long At { get; } = at;
    }

    private static readonly List<Pending> pending = [];

    public static void Placed(Sign sign, ulong target, bool cleared)
    {
        pending.RemoveAll(p => p.Sign == sign);
        if (!cleared) pending.Add(new Pending(sign, target, Environment.TickCount64));
    }

    public static void Tick()
    {
        for (var i = pending.Count - 1; i >= 0; i--)
        {
            var sign = pending[i];
            var waited = (Environment.TickCount64 - sign.At) / 1000f;
            var plate = Nameplate(sign.Target);
            var drawn = plate != null && plate->MarkerIcon != null && plate->IsVisible && plate->MarkerIcon->IsVisible();
            if (!drawn && waited < GivesUpAfter) continue;
            pending.RemoveAt(i);
            if (drawn) DiagnosticLog.Info($"[SignDisplay] {sign.Sign} drawn over 0x{sign.Target:X} {waited:F2}s after it was placed.");
            else DiagnosticLog.Warn($"[SignDisplay] {sign.Sign} still not drawn over 0x{sign.Target:X} after {waited:F1}s: client holds it={Holds(sign)}, "
                + $"nameplate={(plate == null ? "none (off screen or hidden)" : plate->IsVisible ? "visible without the sign" : "invisible")}.");
        }
    }

    private static bool Holds(Pending sign)
    {
        var controller = MarkingController.Instance();
        return controller != null && (ulong)controller->Markers[(int)sign.Sign] == sign.Target;
    }

    private static AddonNamePlate.NamePlateObject* Nameplate(ulong target)
    {
        var framework = Framework.Instance();
        var ui = framework == null ? null : framework->GetUIModule();
        var manager = RaptureAtkUnitManager.Instance();
        var addon = manager == null ? null : (AddonNamePlate*)manager->GetAddonByName("NamePlate");
        if (ui == null || addon == null || addon->NamePlateObjectArray == null) return null;
        var plates = ui->GetUI3DModule();
        for (var i = 0; i < plates->NamePlateObjectInfoCount; i++)
        {
            var info = plates->NamePlateObjectInfoPointers[i].Value;
            if (info == null || info->GameObject == null || (ulong)info->GameObject->GetGameObjectId() != target) continue;
            return info->NamePlateIndex < AddonNamePlate.NumNamePlateObjects ? addon->NamePlateObjectArray + info->NamePlateIndex : null;
        }
        return null;
    }
}
