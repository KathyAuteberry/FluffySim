using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using LuminaAction = Lumina.Excel.Sheets.Action;

namespace AnoMech.Windows.Learn;

// The in-world half of Learn Mode:
// - a ring on the ground where the strat wants the player next, numbered 1, with the time left as
//   a shrinking arc and a number;
// - the steps shown ahead of their order as fainter rings numbered 2, 3, linked in order;
// - an arrow from the player along the way round the obstacles, which are drawn as danger rings;
// - the actions to press as big icons in the middle of the screen, each with a countdown ring;
// - body cues on the ring: an arrow with an eye where to face for a gaze, a hand to stand still,
//   a runner to keep moving, an arrow to face along (a monitor), green once the player is doing it.
// Ring, arc and arrow follow AsuMech's GuidanceOverlay (see THIRD-PARTY-NOTICES.md).
internal static class LearnOverlay
{
    private const int RingSegments = 64;
    private const float ProximityPx = 8f;
    private const float TimerPx = 12f;
    private const float GazeArrowReach = 2.5f;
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
            Ring(draw, Ground(step.Aim), guidance.ReachFor(step), color, 2.5f * scale);
            Dashed(draw, Ground(chain[i - 1].Aim), Ground(step.Aim), color, 2f * scale);
            Number(draw, Ground(step.Aim), i + 1, color, scale * 1.2f);
        }

        var cues = guidance.ActiveCues.ToList();
        var ringOuter = current is not null ? guidance.ReachFor(current) : PlayerGuidance.DefaultReachTolerance;
        if (current is not null)
        {
            var spot = Ground(current.Aim);
            var remaining = current.Deadline is { } due ? due - guidance.Now : (float?)null;
            var color = LearnColors.ForStep(current.Reached, remaining, UrgentSeconds);
            var yalmsPerPx = YalmsPerPixel(spot, guidance.ReachFor(current)) * scale;
            var proximity = ProximityPx * yalmsPerPx;
            var timer = TimerPx * yalmsPerPx;
            var inner = MathF.Max(0f, guidance.ReachFor(current) - proximity / 2f);
            Band(draw, spot, inner, inner + proximity, 1f, color);
            ringOuter = inner + proximity;
            if (remaining is { } left && current.Deadline is { } deadline)
            {
                var span = MathF.Max(0.1f, deadline - current.IssuedAt);
                Band(draw, spot, ringOuter, ringOuter + timer, Math.Clamp(left / span, 0f, 1f), LearnColors.Timer);
                ringOuter += timer;
                Countdown(draw, spot, left, color, scale);
            }
            if (chain.Count > 1 && cues.Count == 0) Number(draw, spot, 1, color, scale * 1.2f);
            if (!current.Reached) RouteArrow(draw, guidance.Route(player.Position, current).Select(Ground).ToList(), guidance.ReachFor(current), color, scale);
        }

        var anchor = current?.Aim ?? player.Position;
        foreach (var cue in cues)
            DrawCue(draw, cue, player, anchor, current is null, ringOuter, guidance.Now, Ground, scale);

        DrawActions(draw, guidance, scale);
    }

    private static void DrawObstacles(ImDrawListPtr draw, IReadOnlyList<IObstacle> obstacles, Func<Vector3, Vector3> ground, float scale)
    {
        var color = ImGui.GetColorU32(LearnColors.Urgent with { W = 0.6f });
        foreach (var obstacle in obstacles)
            if (obstacle is CircleObstacle circle)
                Ring(draw, ground(new Vector3(circle.Center.X, 0f, circle.Center.Y)), circle.Radius, color, 2f * scale);
    }

    private static void DrawCue(ImDrawListPtr draw, GuidanceCue cue, SimCharacter player, Vector3 anchor, bool noRing,
        float ringOuter, float now, Func<Vector3, Vector3> ground, float scale)
    {
        var centre = ground(anchor);
        if (noRing) Countdown(draw, centre, cue.ResolvesAt - now, ImGui.GetColorU32(LearnColors.Go), scale);
        if (cue.IsFacing)
        {
            if (cue.FacingFrom(player.Position) is not { } facing) return;
            var right = cue.IsFacingRight(player.Placement());
            var color = ImGui.GetColorU32(right ? LearnColors.There : LearnColors.Gaze);
            var tip = ground(anchor + facing * (ringOuter + GazeArrowReach));
            if (!Plugin.GameGui.WorldToScreen(centre, out var from) || !Plugin.GameGui.WorldToScreen(tip, out var to)) return;
            Arrow(draw, from, to, color, scale);
            var dir = to - from;
            var away = dir.LengthSquared() > 1e-3f ? Vector2.Normalize(dir) : Vector2.UnitY;
            var icon = to + away * 26f * scale;
            Text(draw, icon, (cue.IsGaze ? FontAwesomeIcon.Eye : FontAwesomeIcon.LocationArrow).ToIconString(), 2.2f, color, scale);
            Text(draw, icon + new Vector2(0f, 34f * scale), cue.Kind switch { CueKind.LookAway => "LOOK AWAY", CueKind.LookAt => "LOOK AT IT", _ => "FACE THIS WAY" }, 1.2f, color, scale);
            return;
        }
        var acting = player is SimPlayer self && self.IsActing;
        var still = cue.Kind == CueKind.StandStill;
        var complying = still ? !acting : acting;
        var pulse = 0.65f + 0.35f * MathF.Sin(now * 8f);
        var tint = complying ? LearnColors.There : still ? LearnColors.Urgent : LearnColors.Go;
        var stanceColor = ImGui.GetColorU32(tint with { W = complying ? 1f : pulse });
        if (!Plugin.GameGui.WorldToScreen(centre, out var at)) return;
        Text(draw, at, (still ? FontAwesomeIcon.HandPaper : FontAwesomeIcon.Running).ToIconString(), 2.2f, stanceColor, scale);
        Text(draw, at + new Vector2(0f, 36f * scale), still ? "STOP" : "KEEP MOVING", 1.2f, stanceColor, scale);
    }

    private static void Arrow(ImDrawListPtr draw, Vector2 from, Vector2 tip, uint color, float scale)
    {
        var dir = tip - from;
        var length = dir.Length();
        if (length < 1e-3f) return;
        dir /= length;
        var head = MathF.Min(ArrowHeadPx * 1.4f * scale, length);
        var neck = tip - dir * head;
        draw.AddLine(from, neck, LearnColors.Shadow, (ArrowThicknessPx * 1.5f + 2f) * scale);
        draw.AddLine(from, neck, color, ArrowThicknessPx * 1.5f * scale);
        var normal = new Vector2(-dir.Y, dir.X);
        draw.AddTriangleFilled(tip, neck + normal * head * 0.6f, neck - normal * head * 0.6f, color);
    }

    // How many yalms one screen pixel spans at the ring, along its least foreshortened axis.
    private static float YalmsPerPixel(Vector3 centre, float radius)
    {
        if (!Plugin.GameGui.WorldToScreen(centre, out var c)) return 0.05f;
        var widest = 0f;
        for (var i = 0; i < 8; i++)
            if (Plugin.GameGui.WorldToScreen(centre + Offset(i * MathF.Tau / 8f, radius), out var p))
                widest = MathF.Max(widest, Vector2.Distance(p, c));
        return widest > 1f ? radius / widest : 0.05f;
    }

    // A band on the ground between two radii, clockwise from north for `fraction` of a turn.
    // Ground quads rather than screen lines, so neighbouring bands meet flush at any camera angle.
    private static void Band(ImDrawListPtr draw, Vector3 centre, float inner, float outer, float fraction, uint color)
    {
        var turn = RingSegments * fraction;
        var segments = (int)MathF.Ceiling(turn);
        var step = MathF.Tau / RingSegments;
        for (var i = 0; i < segments; i++)
        {
            var a0 = MathF.PI - i * step;
            var a1 = MathF.PI - MathF.Min(i + 1, turn) * step;
            if (Plugin.GameGui.WorldToScreen(centre + Offset(a0, inner), out var i0)
                && Plugin.GameGui.WorldToScreen(centre + Offset(a0, outer), out var o0)
                && Plugin.GameGui.WorldToScreen(centre + Offset(a1, outer), out var o1)
                && Plugin.GameGui.WorldToScreen(centre + Offset(a1, inner), out var i1))
                draw.AddQuadFilled(i0, o0, o1, i1, color);
        }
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
        Text(draw, at, number.ToString(CultureInfo.InvariantCulture), 1.6f, color, scale);
    }

    private static void Countdown(ImDrawListPtr draw, Vector3 centre, float left, uint color, float scale)
    {
        if (!Plugin.GameGui.WorldToScreen(centre + new Vector3(0f, 1.2f, 0f), out var at)) return;
        Text(draw, at, MathF.Max(0f, left).ToString("0.0", CultureInfo.InvariantCulture), 2f, color, scale);
    }

    // Along the way a bot would walk, so it never points through a hazard; the head sits on the
    // ring's edge.
    private static void RouteArrow(ImDrawListPtr draw, List<Vector3> route, float reach, uint color, float scale)
    {
        if (route.Count < 2) return;
        var target = route[^1];
        var points = new List<Vector2>();
        foreach (var point in route)
        {
            if (Vector2.Distance(new Vector2(point.X, point.Z), new Vector2(target.X, target.Z)) < reach) break;
            if (Plugin.GameGui.WorldToScreen(point, out var screen)) points.Add(screen);
        }
        var before = points.Count > 0 ? route[Math.Min(points.Count, route.Count - 1) - 1] : route[0];
        var edgeWorld = target + Offset(MathF.Atan2(before.X - target.X, before.Z - target.Z), reach);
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
        => Text(draw, centre, text, fontScale, LearnColors.Text, scale);

    // Centred on `centre`, in a font built at that size.
    private static void Text(ImDrawListPtr draw, Vector2 centre, string text, float fontScale, uint color, float scale)
    {
        using var font = LearnFonts.Push(fontScale);
        var origin = centre - ImGui.CalcTextSize(text) / 2f;
        draw.AddText(ImGui.GetFont(), ImGui.GetFontSize(), origin + new Vector2(2f, 2f) * scale, LearnColors.Shadow, text);
        draw.AddText(ImGui.GetFont(), ImGui.GetFontSize(), origin, color, text);
    }

    private static Vector3 Offset(float angle, float radius) => new(MathF.Sin(angle) * radius, 0f, MathF.Cos(angle) * radius);
}
