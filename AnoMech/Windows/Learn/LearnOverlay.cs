using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Native.Interfaces;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using LuminaAction = Lumina.Excel.Sheets.Action;

namespace AnoMech.Windows.Learn;

// The in-world half of Learn Mode:
// - a ring on the ground where the strat wants the player next, numbered 1, with the time left as
//   a shrinking arc and a number;
// - the steps shown ahead of their order as fainter rings numbered 2, 3, linked in order;
// - an arrow from the player along the way round the obstacles, which are drawn as danger rings;
// - the actions to press as big icons in the middle of the screen, each with a countdown ring.
// Ring, arc and arrow follow AsuMech's GuidanceOverlay (see THIRD-PARTY-NOTICES.md).
internal static class LearnOverlay
{
    private const int RingSegments = 64;
    private const float ArcGap = 0.45f;
    private const float ArrowThicknessPx = 4f;
    private const float ArrowHeadPx = 14f;
    private const float UrgentSeconds = 1.5f;
    private const int UpcomingShown = 2;
    private const float ActionIconPx = 96f;
    private const float ActionGapPx = 28f;

    internal static void Draw()
    {
        Confetti.Draw();
        var world = Plugin.Game.World;
        if (world.Guidance is not { } guidance || guidance.Finished) return;
        if (world.Party.Player is not { } player || player.Dead) return;

        var draw = ImGui.GetForegroundDrawList();
        var scale = ImGuiHelpers.GlobalScale;
        var feet = world.Coordinates.ToGlobal(player.Position);
        Vector3 Ground(Vector3 local) => world.Coordinates.ToGlobal(local) with { Y = feet.Y };

        DrawObstacles(draw, guidance.Obstacles, Ground, scale);

        var current = guidance.CurrentMove;
        var chain = new List<GuidanceStep>();
        if (current is not null) chain.Add(current);
        chain.AddRange(guidance.Upcoming.Take(UpcomingShown));

        for (var i = chain.Count - 1; i >= 1; i--)
        {
            var step = chain[i];
            var fade = i == 1 ? 0.55f : 0.3f;
            var color = ImGui.GetColorU32(LearnColors.Accent with { W = fade });
            Ring(draw, Ground(step.Aim), PlayerGuidance.ReachTolerance, color, 2.5f * scale);
            Dashed(draw, Ground(chain[i - 1].Aim), Ground(step.Aim), color, 2f * scale);
            Number(draw, Ground(step.Aim), i + 1, color, scale * 1.2f);
        }

        if (current is not null)
        {
            var spot = Ground(current.Aim);
            var remaining = current.Deadline is { } due ? due - guidance.Now : (float?)null;
            var color = LearnColors.ForStep(current.Reached, remaining, UrgentSeconds);
            Ring(draw, spot, PlayerGuidance.ReachTolerance, color, 4f * scale);
            if (remaining is { } left && current.Deadline is { } deadline)
            {
                var span = MathF.Max(0.1f, deadline - current.IssuedAt);
                Arc(draw, spot, PlayerGuidance.ReachTolerance + ArcGap, Math.Clamp(left / span, 0f, 1f), LearnColors.Text, 3f * scale);
                Countdown(draw, spot, left, color, scale);
            }
            if (chain.Count > 1) Number(draw, spot, 1, color, scale * 1.2f);
            if (!current.Reached) RouteArrow(draw, guidance.Route(player.Position, current).Select(Ground).ToList(), color, scale);
        }

        DrawActions(draw, guidance, scale);
    }

    private static void DrawObstacles(ImDrawListPtr draw, IReadOnlyList<IObstacle> obstacles, Func<Vector3, Vector3> ground, float scale)
    {
        var color = ImGui.GetColorU32(LearnColors.Urgent with { W = 0.6f });
        foreach (var obstacle in obstacles)
            if (obstacle is CircleObstacle circle)
                Ring(draw, ground(new Vector3(circle.Center.X, 0f, circle.Center.Y)), circle.Radius, color, 2f * scale);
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

    private static void Dashed(ImDrawListPtr draw, Vector3 from, Vector3 to, uint color, float thickness)
    {
        const int dashes = 10;
        for (var i = 0; i < dashes; i += 2)
        {
            var a = Vector3.Lerp(from, to, i / (float)dashes);
            var b = Vector3.Lerp(from, to, (i + 1) / (float)dashes);
            if (Plugin.GameGui.WorldToScreen(a, out var sa) && Plugin.GameGui.WorldToScreen(b, out var sb)) draw.AddLine(sa, sb, color, thickness);
        }
    }

    private static void Number(ImDrawListPtr draw, Vector3 centre, int number, uint color, float scale)
    {
        if (!Plugin.GameGui.WorldToScreen(centre, out var at)) return;
        var text = number.ToString(CultureInfo.InvariantCulture);
        var size = ImGui.GetFontSize() * 1.6f;
        var origin = at - new Vector2(ImGui.CalcTextSize(text).X * 0.8f, size / 2f);
        draw.AddText(ImGui.GetFont(), size, origin + new Vector2(2f, 2f) * scale, LearnColors.Shadow, text);
        draw.AddText(ImGui.GetFont(), size, origin, color, text);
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

    // Along the way a bot would walk, so it never points through a hazard; the head sits on the
    // ring's edge.
    private static void RouteArrow(ImDrawListPtr draw, List<Vector3> route, uint color, float scale)
    {
        if (route.Count < 2) return;
        var target = route[^1];
        var points = new List<Vector2>();
        foreach (var point in route)
        {
            if (Vector2.Distance(new Vector2(point.X, point.Z), new Vector2(target.X, target.Z)) < PlayerGuidance.ReachTolerance) break;
            if (Plugin.GameGui.WorldToScreen(point, out var screen)) points.Add(screen);
        }
        var before = points.Count > 0 ? route[Math.Min(points.Count, route.Count - 1) - 1] : route[0];
        var edgeWorld = target + Offset(MathF.Atan2(before.X - target.X, before.Z - target.Z), PlayerGuidance.ReachTolerance);
        if (!Plugin.GameGui.WorldToScreen(edgeWorld, out var tip)) return;
        points.Add(tip);
        if (points.Count < 2) return;

        var head = ArrowHeadPx * scale;
        var last = points[^2];
        var dir = tip - last;
        var length = dir.Length();
        if (length < 1e-3f) return;
        dir /= length;
        var neck = tip - dir * MathF.Min(head, length);
        points[^1] = neck;
        for (var i = 0; i + 1 < points.Count; i++)
        {
            draw.AddLine(points[i], points[i + 1], LearnColors.Shadow, (ArrowThicknessPx + 2f) * scale);
            draw.AddLine(points[i], points[i + 1], color, ArrowThicknessPx * scale);
        }
        var normal = new Vector2(-dir.Y, dir.X);
        draw.AddTriangleFilled(tip, neck + normal * head * 0.6f, neck - normal * head * 0.6f, color);
    }

    // Big and central on purpose: a press is easy to miss in a side panel.
    private static void DrawActions(ImDrawListPtr draw, PlayerGuidance guidance, float scale)
    {
        var actions = guidance.OpenActions.ToList();
        if (actions.Count == 0) return;
        var display = ImGui.GetIO().DisplaySize;
        var size = ActionIconPx * scale;
        var gap = ActionGapPx * scale;
        var total = actions.Count * size + (actions.Count - 1) * gap;
        var x = (display.X - total) / 2f;
        var y = display.Y * 0.30f;
        var now = guidance.Now;
        var pulse = 0.5f + 0.5f * MathF.Sin(now * 10f);

        foreach (var action in actions)
        {
            var min = new Vector2(x, y);
            var centre = min + new Vector2(size / 2f, size / 2f);
            var left = action.Deadline is { } due ? due - now : (float?)null;
            var urgent = left is { } l && l <= UrgentSeconds;
            var glow = ImGui.GetColorU32((urgent ? LearnColors.Urgent : LearnColors.Go) with { W = 0.35f + 0.4f * pulse });
            draw.AddCircleFilled(centre, size * 0.78f, glow, 48);

            if (Plugin.DataManager.GetExcelSheet<LuminaAction>().GetRowOrDefault(action.ActionId) is { Icon: var icon and > 0 }
                && Plugin.TextureProvider.GetFromGameIcon((uint)icon).GetWrapOrEmpty() is { Handle: var handle } && handle != 0)
                draw.AddImageRounded(handle, min, min + new Vector2(size, size), Vector2.Zero, Vector2.One, 0xFFFFFFFF, 12f * scale);
            else
                draw.AddRectFilled(min, min + new Vector2(size, size), ImGui.GetColorU32(LearnColors.Muted), 12f * scale);

            if (left is { } seconds && action.Deadline is { } deadline)
            {
                var fraction = Math.Clamp(seconds / MathF.Max(0.1f, deadline - action.IssuedAt), 0f, 1f);
                var radius = size * 0.66f;
                draw.PathArcTo(centre, radius, -MathF.PI / 2f, -MathF.PI / 2f + MathF.Tau * fraction, 48);
                draw.PathStroke(urgent ? ImGui.GetColorU32(LearnColors.Urgent) : LearnColors.Text, ImDrawFlags.None, 6f * scale);
                Label(draw, centre + new Vector2(0f, size * 0.5f + 22f * scale), MathF.Max(0f, seconds).ToString("0.0", CultureInfo.InvariantCulture), 2f, scale);
            }
            Label(draw, new Vector2(centre.X, y - 24f * scale), $"PRESS {Natives.Data.ActionName(action.ActionId).ToUpperInvariant()}!", 1.4f, scale);
            x += size + gap;
        }
    }

    private static void Label(ImDrawListPtr draw, Vector2 centre, string text, float fontScale, float scale)
    {
        var size = ImGui.GetFontSize() * fontScale;
        var width = ImGui.CalcTextSize(text).X * fontScale;
        var origin = centre - new Vector2(width / 2f, size / 2f);
        draw.AddText(ImGui.GetFont(), size, origin + new Vector2(2f, 2f) * scale, LearnColors.Shadow, text);
        draw.AddText(ImGui.GetFont(), size, origin, LearnColors.Text, text);
    }

    private static Vector3 Offset(float angle, float radius) => new(MathF.Sin(angle) * radius, 0f, MathF.Cos(angle) * radius);
}
