using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace AnoMech.Windows;

// Louder than any other button on purpose: multiplayer is easy to miss next to Start.
internal static class MultiplayerButton
{
    private const string Label = "Multiplayer";
    private static readonly string Icon = FontAwesomeIcon.Users.ToIconString();
    private const float ShineEverySeconds = 4f;
    private const float ShineSeconds = 1.1f;
    private static readonly Vector4 Left = new(0.42f, 0.24f, 0.90f, 1f);
    private static readonly Vector4 Right = new(0.86f, 0.22f, 0.58f, 1f);

    internal static bool Draw(Vector2 size)
    {
        var scale = ImGuiHelpers.GlobalScale;
        if (size == default) size = new Vector2(140f, 32f) * scale;
        // The run buttons shrink with the window; the icon and label need their room at any width.
        var icon = IconSize();
        var gap = 8f * scale;
        size.X = MathF.Max(size.X, MathF.Ceiling(icon.X + gap + ImGui.CalcTextSize(Label).X + 2f * 16f * scale));
        var clicked = ImGui.InvisibleButton("##multiplayer", size);
        var hovered = ImGui.IsItemHovered();
        var held = ImGui.IsItemActive();
        var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        var draw = ImGui.GetWindowDrawList();
        var time = (float)(ImGui.GetTime() % 3600.0);
        var rounding = 6f * scale;

        var pulse = hovered ? 1f : 0.5f + 0.5f * MathF.Sin(time * 2.2f);
        for (var ring = 3; ring >= 1; ring--)
        {
            var spread = new Vector2(ring * 1.2f * scale);
            var glow = Vector4.Lerp(Left, Right, 0.6f) with { W = (0.10f + 0.20f * pulse) * (4 - ring) / 3f };
            draw.AddRect(min - spread, max + spread, ImGui.GetColorU32(glow), rounding + spread.X, ImDrawFlags.None, 1.8f * scale);
        }
        DrawGradient(draw, min, max, rounding, time, held ? 0.82f : hovered ? 1.15f : 1f);
        draw.AddRect(min, max, ImGui.GetColorU32(new Vector4(1f, 0.85f, 1f, 0.45f + 0.35f * pulse)), rounding, ImDrawFlags.None, 1.4f * scale);
        DrawLabel(draw, min, max, icon, gap);

        if (hovered)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            ImGui.SetTooltip("Practice together with up to seven friends.\nBots play the empty seats.");
        }
        return clicked;
    }

    // In strips, because ImGui can't round the corners of a gradient.
    private static void DrawGradient(ImDrawListPtr draw, Vector2 min, Vector2 max, float rounding, float time, float brightness)
    {
        var width = max.X - min.X;
        var shine = time % ShineEverySeconds / ShineSeconds * 1.4f - 0.2f;
        const float strip = 2f;
        for (var x = 0f; x < width; x += strip)
        {
            var right = MathF.Min(x + strip, width);
            var middle = (x + right) / 2f;
            var inCorner = MathF.Max(0f, rounding - MathF.Min(middle, width - middle));
            var inset = rounding - MathF.Sqrt(rounding * rounding - inCorner * inCorner);
            var at = middle / width;
            var light = 0.35f * MathF.Exp(-MathF.Pow((at - shine) / 0.07f, 2f));
            var color = Vector4.Lerp(Vector4.Lerp(Left, Right, at) * brightness, Vector4.One, light);
            draw.AddRectFilled(new Vector2(min.X + x, min.Y + inset), new Vector2(min.X + right, max.Y - inset),
                ImGui.GetColorU32(Vector4.Clamp(color, Vector4.Zero, Vector4.One) with { W = 1f }));
        }
    }

    private static Vector2 IconSize()
    {
        ImGui.PushFont(UiBuilder.IconFont);
        var size = ImGui.CalcTextSize(Icon);
        ImGui.PopFont();
        return size;
    }

    private static void DrawLabel(ImDrawListPtr draw, Vector2 min, Vector2 max, Vector2 iconSize, float gap)
    {
        var textSize = ImGui.CalcTextSize(Label);
        var x = MathF.Floor((min.X + max.X - iconSize.X - gap - textSize.X) / 2f);
        var middle = (min.Y + max.Y) / 2f;
        ImGui.PushFont(UiBuilder.IconFont);
        Shadowed(draw, new Vector2(x, MathF.Floor(middle - iconSize.Y / 2f)), Icon);
        ImGui.PopFont();
        Shadowed(draw, new Vector2(x + iconSize.X + gap, MathF.Floor(middle - textSize.Y / 2f)), Label);
    }

    private static void Shadowed(ImDrawListPtr draw, Vector2 at, string text)
    {
        draw.AddText(at + Vector2.One, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.6f)), text);
        draw.AddText(at, ImGui.GetColorU32(Vector4.One), text);
    }
}
