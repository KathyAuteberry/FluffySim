using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Stats;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace AnoMech.Windows;

// A rating in a table cell; hovering it shows where it comes from, duty by duty.
internal static class FluffinessCard
{
    // How far from average a bar is full. The same for everybody, so that two people's cards can be compared.
    private const float FullBar = 300;

    public static void Cell(string name, Rating shown, Rating overall, IReadOnlyList<DutyRating> duties)
    {
        // The whole cell, as the number alone is a small target.
        var at = ImGui.GetCursorScreenPos();
        var size = new Vector2(ImGui.GetContentRegionAvail().X, ImGui.GetTextLineHeight());
        Number(shown);
        if (duties.Count > 0 && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(at, at + size)) Draw(name, overall, duties);
    }

    // A question mark and no colour while it rests on too few pulls.
    private static void Number(Rating rating)
    {
        if (rating.Pulls == 0) ImGui.TextDisabled("-");
        else if (FluffinessColors.Of(rating) is { } color) ImGui.TextColored(color, RecordText.Number(rating));
        else ImGui.TextUnformatted(RecordText.Number(rating));
    }

    // -1 to 1, from the centre line.
    internal static float Bar(Rating rating) => Math.Clamp((rating.Value - Rating.Average) / FullBar, -1, 1);

    internal static string Origin(IReadOnlyList<DutyRating> duties) => duties.Count == 1
        ? "Overall is the same number, as this is the only duty on record."
        : "Overall rates the pulls of all these duties together, and newer pulls count more. Clears earn the most, one-pull clears a little extra. It is not the average of the numbers above.";

    internal static string Clears(Rating rating) => rating.Clears == 0 ? ""
        : RecordText.Count(rating.Clears, "clear") + (rating.OnePullClears == 0 ? "" : rating.OnePullClears == rating.Clears ? " in one pull" : $", {rating.OnePullClears} in one pull");

    private static void Draw(string name, Rating overall, IReadOnlyList<DutyRating> duties)
    {
        ImGui.BeginTooltip();
        ImGui.TextUnformatted(name);
        ImGui.SameLine();
        ImGui.TextDisabled("overall");
        ImGui.SameLine();
        Number(overall);
        ImGui.Separator();
        if (ImGui.BeginTable("##duties", 5, ImGuiTableFlags.SizingFixedFit))
        {
            foreach (var duty in duties)
            {
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                ImGui.TextUnformatted(RaidRecord.Duty(duty.Territory));
                ImGui.TableNextColumn();
                DrawBar(duty.Rating);
                ImGui.TableNextColumn();
                Number(duty.Rating);
                ImGui.TableNextColumn();
                ImGui.TextDisabled(RecordText.Count(duty.Rating.Pulls, "pull"));
                ImGui.TableNextColumn();
                ImGui.TextUnformatted(Clears(duty.Rating));
            }
            ImGui.EndTable();
        }
        ImGui.Separator();
        ImGui.PushTextWrapPos(360 * ImGuiHelpers.GlobalScale);
        ImGui.TextDisabled($"The line in the middle is {Rating.Average}, the average of everyone on record. {Origin(duties)}");
        ImGui.PopTextWrapPos();
        ImGui.EndTooltip();
    }

    private static void DrawBar(Rating rating)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var size = new Vector2(160 * scale, ImGui.GetTextLineHeight());
        var at = ImGui.GetCursorScreenPos();
        var centre = at.X + size.X / 2;
        var end = centre + Bar(rating) * size.X / 2;
        var draw = ImGui.GetWindowDrawList();
        var plain = ImGui.GetColorU32(ImGuiCol.TextDisabled);
        draw.AddRectFilled(new(at.X, at.Y + 3 * scale), new(at.X + size.X, at.Y + size.Y - 3 * scale), ImGui.GetColorU32(ImGuiCol.FrameBg));
        draw.AddRectFilled(new(Math.Min(centre, end), at.Y + 3 * scale), new(Math.Max(centre, end), at.Y + size.Y - 3 * scale),
            FluffinessColors.Of(rating) is { } color ? ImGui.GetColorU32(color) : plain);
        draw.AddLine(new(centre, at.Y), new(centre, at.Y + size.Y), plain, scale);
        ImGui.Dummy(size);
    }
}
