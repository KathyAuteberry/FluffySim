using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Learn;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace AnoMech.Windows.Learn;

// The scenario's mechanics on one horizontal bar, to scale, with a marker moving at a constant
// speed through it. Only the next two mechanics are named, one above the bar and one below, so
// labels never pile up; the ones already resolved shrink to faint ticks.
internal static class LearnTimelineBar
{
    private const float TailSeconds = 3f;
    private const float BarHeightPx = 8f;
    private const float TickHeightPx = 7f;
    private const int NamedAhead = 2;

    internal static void Draw(IReadOnlyList<LearnMarker> markers, float start, float now, float width)
    {
        if (markers.Count == 0) return;
        var scale = ImGuiHelpers.GlobalScale;
        var draw = ImGui.GetWindowDrawList();
        var line = ImGui.GetTextLineHeight();
        var barHeight = BarHeightPx * scale;
        var tick = TickHeightPx * scale;
        var origin = ImGui.GetCursorScreenPos();
        var top = origin.Y + line + tick;
        var left = origin.X;
        var right = origin.X + width;
        var end = markers[^1].Time + TailSeconds;
        if (float.IsNaN(start) || start >= end) start = 0f;

        float X(float time) => left + Math.Clamp((time - start) / (end - start), 0f, 1f) * width;

        var muted = ImGui.GetColorU32(LearnColors.Muted with { W = 0.45f });
        var upcoming = ImGui.GetColorU32(LearnColors.Go);
        draw.AddRectFilled(new Vector2(left, top), new Vector2(right, top + barHeight), ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.10f)), barHeight / 2f);
        draw.AddRectFilled(new Vector2(left, top), new Vector2(X(now), top + barHeight), ImGui.GetColorU32(LearnColors.Accent with { W = 0.55f }), barHeight / 2f);

        var next = markers.Select((m, i) => (m, i)).Where(x => x.m.Time >= now).Take(NamedAhead).ToList();
        foreach (var marker in markers)
        {
            var x = X(marker.Time);
            var passed = marker.Time < now;
            draw.AddLine(new Vector2(x, top - (passed ? 0f : tick * 0.5f)), new Vector2(x, top + barHeight + (passed ? 0f : tick * 0.5f)),
                passed ? muted : upcoming, (passed ? 1f : 2f) * scale);
        }

        for (var k = 0; k < next.Count; k++)
        {
            var (marker, _) = next[k];
            var x = X(marker.Time);
            var text = $"{marker.Name}  {(marker.Time - now).ToString("0.0", CultureInfo.InvariantCulture)}s";
            var size = ImGui.CalcTextSize(text);
            var textX = Math.Clamp(x - size.X / 2f, left, right - size.X);
            var above = k == 0;
            var y = above ? top - tick - size.Y : top + barHeight + tick;
            var color = ImGui.GetColorU32(above ? LearnColors.Go : LearnColors.Go with { W = 0.7f });
            draw.AddLine(new Vector2(x, above ? top - tick : top + barHeight), new Vector2(x, above ? top : top + barHeight + tick), color, 1.5f * scale);
            draw.AddText(new Vector2(textX, y), color, text);
        }

        var cx = X(now);
        var cy = top + barHeight / 2f;
        var r = barHeight * 0.95f;
        draw.AddQuadFilled(new Vector2(cx, cy - r), new Vector2(cx + r, cy), new Vector2(cx, cy + r), new Vector2(cx - r, cy), LearnColors.Text);
        draw.AddQuad(new Vector2(cx, cy - r), new Vector2(cx + r, cy), new Vector2(cx, cy + r), new Vector2(cx - r, cy), LearnColors.Shadow, 1.5f * scale);

        ImGui.Dummy(new Vector2(width, line * 2f + tick * 2f + barHeight));
    }
}
