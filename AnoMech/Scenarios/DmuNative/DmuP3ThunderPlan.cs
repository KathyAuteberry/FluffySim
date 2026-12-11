using System;
using AnoMech.Scenarios.Umad.P3BlackHole;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.DmuNative;

// The tank bots' plan for a Thunder III set, picked from a dropdown so the panel fits the
// fixed-width main window. Only the host's plan is read.
public static class DmuP3ThunderPlan
{
    private static readonly (ThunderIIIAssignment Value, string Name)[] Choices =
    [
        (ThunderIIIAssignment.MtInvulnsBoth, "MT invulns both"),
        (ThunderIIIAssignment.OtInvulnsBoth, "ST invulns both"),
        (ThunderIIIAssignment.ShareMtFirst, "Share, MT first"),
        (ThunderIIIAssignment.ShareOtFirst, "Share, ST first"),
    ];

    public static bool Begin(string id)
    {
        ImGui.Separator();
        ImGui.TextUnformatted("Thunder III plan");
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Tank bots follow this plan.");
        ImGui.BeginDisabled(IsGuest);
        if (SettingsGrid.Begin(id)) return true;
        ImGui.EndDisabled();
        return false;
    }

    public static void End(string? note = null)
    {
        SettingsGrid.End();
        if (note != null) ImGui.TextWrapped(note);
        ImGui.EndDisabled();
        if (IsGuest && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip("Only the host's plan is used in multiplayer.");
    }

    // otherSet: the plan's other set, whose invuln or shared cooldowns this one can't reuse.
    public static void Row(string label, string id, ThunderIIIAssignment current, ThunderIIIAssignment? otherSet, Action<ThunderIIIAssignment> set)
    {
        SettingsGrid.Row(label);
        SettingsGrid.ItemWidth(160);
        if (!ImGui.BeginCombo(id, Name(current))) return;
        foreach (var (value, name) in Choices)
        {
            var blocked = otherSet is { } other ? BlockedBy(value, other) : null;
            if (ImGui.Selectable($"{name}{id}{value}", value == current, blocked != null ? ImGuiSelectableFlags.Disabled : ImGuiSelectableFlags.None))
                set(value);
            if (blocked != null && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) ImGui.SetTooltip(blocked);
        }
        ImGui.EndCombo();
    }

    private static bool IsGuest => Plugin.Multiplayer is { IsConnected: true, IsHost: false };

    private static string Name(ThunderIIIAssignment value) => Array.Find(Choices, c => c.Value == value).Name;

    private static bool IsShare(ThunderIIIAssignment value) => value is ThunderIIIAssignment.ShareMtFirst or ThunderIIIAssignment.ShareOtFirst;

    // Invuln and Share are separate pools: neither an invuln nor the big self-mit cooldowns
    // recover in the ~41s between sets.
    private static string? BlockedBy(ThunderIIIAssignment option, ThunderIIIAssignment otherSet)
    {
        if (IsShare(option))
            return IsShare(otherSet)
                ? "Both tanks already shared the other set -- their own mitigation kit's big cooldowns (120s/90s) can't recover in ~41s, so neither can reach the required mitigation again."
                : null;
        return option == otherSet ? "That tank already invulns the other set -- no tank invuln recovers in ~41s, so they can't do both." : null;
    }
}
