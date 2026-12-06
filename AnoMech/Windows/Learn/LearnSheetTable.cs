using System;
using System.Globalization;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Learn;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using LuminaStatus = Lumina.Excel.Sheets.Status;

namespace AnoMech.Windows.Learn;

// A scenario's LearnSheet as a table: rows fill in as their debuffs are handed out, sit dimmed
// while far off, brighten over the last stretch and pulse once it's time to act on them.
internal static class LearnSheetTable
{
    private const float AttentionSeconds = 5f;
    private const float RampSeconds = 12f;
    private const float NewRowFlashSeconds = 1.5f;
    private const float IconPx = 22f;

    internal static void Draw(LearnSheet sheet, float now, float width)
    {
        var rows = sheet.Rows.Where(r => r.GivenAt <= now).OrderBy(r => r.ResolvesAt).ToList();
        if (rows.Count == 0) return;
        var scale = ImGuiHelpers.GlobalScale;
        var columns = sheet.Columns.Count + 1;
        ImGui.Spacing();
        if (!ImGui.BeginTable("###learn-sheet", columns, ImGuiTableFlags.Borders | ImGuiTableFlags.SizingStretchProp, new Vector2(width, 0f))) return;
        foreach (var column in sheet.Columns) ImGui.TableSetupColumn(column);
        ImGui.TableSetupColumn("In", ImGuiTableColumnFlags.WidthFixed, 52f * scale);
        ImGui.TableHeadersRow();

        var pulse = 0.5f + 0.5f * MathF.Sin(now * MathF.PI * 2f);
        foreach (var row in rows)
        {
            var left = row.ResolvesAt - now;
            var done = left < 0f;
            var soon = !done && left <= AttentionSeconds;
            var alpha = done ? 0.35f : soon ? 1f : 0.55f + 0.45f * Math.Clamp(1f - (left - AttentionSeconds) / RampSeconds, 0f, 1f);
            var text = (soon ? LearnColors.Go : new Vector4(1f, 1f, 1f, 1f)) with { W = alpha };

            ImGui.TableNextRow(ImGuiTableRowFlags.None, (IconPx + 4f) * scale);
            if (soon)
                ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg1, ImGui.GetColorU32(LearnColors.Urgent with { W = 0.18f + 0.22f * pulse }));
            else if (now - row.GivenAt <= NewRowFlashSeconds)
                ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg1, ImGui.GetColorU32(LearnColors.Accent with { W = 0.35f * (1f - (now - row.GivenAt) / NewRowFlashSeconds) }));

            for (var c = 0; c < sheet.Columns.Count; c++)
            {
                ImGui.TableNextColumn();
                if (c == sheet.IconColumn && row.StatusId != 0) DrawIcon(row.StatusId, alpha, scale);
                ImGui.TextColored(text, c < row.Cells.Count ? row.Cells[c] : "");
            }
            ImGui.TableNextColumn();
            ImGui.TextColored(done ? LearnColors.Muted with { W = alpha } : soon ? LearnColors.Urgent : text,
                done ? "done" : $"{left.ToString("0.0", CultureInfo.InvariantCulture)}s");
        }
        ImGui.EndTable();
    }

    private static void DrawIcon(ushort statusId, float alpha, float scale)
    {
        if (Plugin.DataManager.GetExcelSheet<LuminaStatus>().GetRowOrDefault(statusId) is not { Icon: var icon and > 0 }) return;
        var texture = Plugin.TextureProvider.GetFromGameIcon(icon).GetWrapOrEmpty();
        if (texture.Handle == 0) return;
        // Status icons are 24x32.
        ImGui.Image(texture.Handle, new Vector2(IconPx * 0.75f, IconPx) * scale, Vector2.Zero, Vector2.One, new Vector4(1f, 1f, 1f, alpha));
        ImGui.SameLine();
    }
}
