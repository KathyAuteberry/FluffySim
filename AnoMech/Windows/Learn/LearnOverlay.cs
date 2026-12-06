using System;
using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Learn;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace AnoMech.Windows.Learn;

// The in-world half of Learn Mode: a ring on the ground where the strat wants the player next,
// an arrow from the player to it, and the time left as a shrinking arc and a number. Ring, arc
// and arrow follow AsuMech's GuidanceOverlay (see THIRD-PARTY-NOTICES.md).
internal static class LearnOverlay
{
    private const int RingSegments = 64;
    private const float ArcGap = 0.45f;
    private const float ArrowThicknessPx = 4f;
    private const float ArrowHeadPx = 14f;
    private const float UrgentSeconds = 1.5f;

    internal static void Draw()
    {
        Confetti.Draw();
        var world = Plugin.Game.World;
        if (world.Guidance is not { } guidance || guidance.Finished) return;
        if (guidance.CurrentMove is not { } step || world.Party.Player is not { } player || player.Dead) return;

        var draw = ImGui.GetForegroundDrawList();
        var scale = ImGuiHelpers.GlobalScale;
        var feetWorld = world.Coordinates.ToGlobal(player.Position);
        var spotWorld = world.Coordinates.ToGlobal(step.Spot) with { Y = feetWorld.Y };
        var remaining = step.Deadline is { } due ? due - guidance.Now : (float?)null;
        var color = LearnColors.ForStep(step.Reached, remaining, UrgentSeconds);

        Ring(draw, spotWorld, PlayerGuidance.ReachTolerance, color, 4f * scale);
        if (remaining is { } left && step.Deadline is { } deadline)
        {
            var span = MathF.Max(0.1f, deadline - step.IssuedAt);
            Arc(draw, spotWorld, PlayerGuidance.ReachTolerance + ArcGap, Math.Clamp(left / span, 0f, 1f), LearnColors.Text, 3f * scale);
            Countdown(draw, spotWorld, left, color, scale);
        }
        if (!step.Reached) Arrow(draw, feetWorld, spotWorld, color, scale);
    }

    private static void Ring(ImDrawListPtr draw, Vector3 centre, float radius, uint color, float thickness)
    {
        for (var i = 0; i < RingSegments; i++)
        {
            var a = centre + Offset(i * MathF.Tau / RingSegments, radius);
            var b = centre + Offset((i + 1) * MathF.Tau / RingSegments, radius);
            if (Plugin.GameGui.WorldToScreen(a, out var sa) && Plugin.GameGui.WorldToScreen(b, out var sb)) draw.AddLine(sa, sb, color, thickness);
        }
    }

    // Clockwise from north, as much of the ring as time is left.
    private static void Arc(ImDrawListPtr draw, Vector3 centre, float radius, float fraction, uint color, float thickness)
    {
        var segments = (int)MathF.Ceiling(RingSegments * fraction);
        for (var i = 0; i < segments; i++)
        {
            var a = centre + Offset(MathF.PI - i * MathF.Tau / RingSegments, radius);
            var b = centre + Offset(MathF.PI - MathF.Min(i + 1, RingSegments * fraction) * MathF.Tau / RingSegments, radius);
            if (Plugin.GameGui.WorldToScreen(a, out var sa) && Plugin.GameGui.WorldToScreen(b, out var sb)) draw.AddLine(sa, sb, color, thickness);
        }
    }

    private static void Countdown(ImDrawListPtr draw, Vector3 centre, float left, uint color, float scale)
    {
        if (!Plugin.GameGui.WorldToScreen(centre + new Vector3(0f, 1.2f, 0f), out var at)) return;
        var text = MathF.Max(0f, left).ToString("0.0", CultureInfo.InvariantCulture);
        var size = ImGui.GetFontSize() * 2f;
        var font = ImGui.GetFont();
        var width = ImGui.CalcTextSize(text).X * 2f;
        var origin = at - new Vector2(width / 2f, size / 2f);
        draw.AddText(font, size, origin + new Vector2(2f, 2f) * scale, LearnColors.Shadow, text);
        draw.AddText(font, size, origin, color, text);
    }

    private static void Arrow(ImDrawListPtr draw, Vector3 fromWorld, Vector3 toWorld, uint color, float scale)
    {
        if (!Plugin.GameGui.WorldToScreen(fromWorld, out var feet) || !Plugin.GameGui.WorldToScreen(toWorld, out var target)) return;
        var edgeWorld = toWorld + Offset(MathF.Atan2(fromWorld.X - toWorld.X, fromWorld.Z - toWorld.Z), PlayerGuidance.ReachTolerance);
        if (!Plugin.GameGui.WorldToScreen(edgeWorld, out var tip)) tip = target;
        var dir = tip - feet;
        var length = dir.Length();
        var head = ArrowHeadPx * scale;
        if (length < head * 1.5f) return;
        dir /= length;
        var neck = tip - dir * head;
        var normal = new Vector2(-dir.Y, dir.X);
        draw.AddLine(feet, neck, LearnColors.Shadow, (ArrowThicknessPx + 2f) * scale);
        draw.AddLine(feet, neck, color, ArrowThicknessPx * scale);
        draw.AddTriangleFilled(tip, neck + normal * head * 0.6f, neck - normal * head * 0.6f, color);
    }

    private static Vector3 Offset(float angle, float radius) => new(MathF.Sin(angle) * radius, 0f, MathF.Cos(angle) * radius);
}
