using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Native.Implementations;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Live;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Components;
using Dalamud.Interface.ImGuiFileDialog;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;

namespace AnoMech.Windows;

internal sealed class PostmortemWindow : Window, IDisposable
{
    private static readonly Vector4 PlayerColor = new(0.45f, 0.7f, 1f, 1f);
    private static readonly Vector4 YouColor = new(1f, 0.85f, 0.3f, 1f);

    private readonly PostmortemService service;
    private readonly Action openSettings;
    // Null follows the newest pull.
    private PullReport? picked;
    private Grouping grouping;
    private bool wholeDuty;
    private readonly FileDialogManager dialogs = new();

    public PostmortemWindow(PostmortemService service, Action openSettings) : base("Wipe Review###FluffySimPostmortem")
    {
        this.service = service;
        this.openSettings = openSettings;
        Size = new Vector2(520, 380);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(360, 200), MaximumSize = new Vector2(float.MaxValue, float.MaxValue) };
        service.Wiped += OnWiped;
        service.LinkClicked += OpenPull;
    }

    public void Dispose()
    {
        service.Wiped -= OnWiped;
        service.LinkClicked -= OpenPull;
    }

    private void OpenPull(PullReport report)
    {
        service.CloseFile();
        picked = report;
        IsOpen = true;
        BringToFront();
    }

    public void OpenFile(string path)
    {
        service.Analyse(path);
        picked = null;
        IsOpen = true;
        BringToFront();
    }

    private void OnWiped(PullReport report)
    {
        if (!Plugin.Config.PostmortemAutoOpen) return;
        service.CloseFile();
        picked = null;
        IsOpen = true;
    }

    public override void Draw()
    {
        var file = service.File;
        var pulls = file?.Pulls ?? service.Pulls;
        if (file != null) DrawFile(file);
        else if (service.Status is { IsProblem: true } problem) TextWrappedColored(MultiplayerUi.WarnColor, problem.Text);

        if (pulls.Count == 0)
        {
            if (file is { Done: true, Error: null }) ImGui.TextWrapped("This log has no pulls of a supported duty.");
            else if (file == null && !service.Status.IsProblem) TextWrappedColored(MultiplayerUi.MutedColor, service.Status.Text);
        }
        else
        {
            var shown = Contains(pulls, picked) ? picked! : pulls[^1];
            DrawPicker(pulls, shown);
            ImGui.Separator();
            DrawReport(shown);
            DrawTally(pulls, shown);
        }
        ImGui.Separator();
        if (ImGui.Button("Open a log...")) PickFile();
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Review the pulls in any log. Starts in the folder your logs are read from.");
        ImGui.SameLine();
        if (ImGui.Button("Settings")) openSettings();
        dialogs.Draw();
    }

    private void PickFile() => dialogs.OpenFileDialog("Open a log", "Logs{.log},.*", (chosen, paths) =>
    {
        if (chosen && paths.Count > 0) OpenFile(paths[0]);
    }, 1, service.Status.Folder);

    private void DrawFile(FileAnalysis file)
    {
        ImGui.TextDisabled(Path.GetFileName(file.Path));
        ImGui.SameLine();
        if (ImGui.SmallButton("Back to current session"))
        {
            service.CloseFile();
            picked = null;
        }
        if (file.Error != null) TextWrappedColored(MultiplayerUi.BadColor, file.Error);
        else if (!file.Done) ImGui.ProgressBar(file.Progress, new Vector2(-1, 0), "Reading the log...");
    }

    private void DrawPicker(IReadOnlyList<PullReport> pulls, PullReport shown)
    {
        var at = 0;
        while (pulls[at] != shown) at++;
        if (StepButton("##previous", FontAwesomeIcon.ChevronLeft, "Previous pull", at > 0)) Pick(pulls, at - 1);
        ImGui.SameLine();
        if (StepButton("##next", FontAwesomeIcon.ChevronRight, "Next pull", at < pulls.Count - 1)) Pick(pulls, at + 1);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(-1);
        if (!ImGui.BeginCombo("##pull", shown.Title)) { ImGui.TextDisabled(shown.Instance); return; }
        for (var i = pulls.Count - 1; i >= 0; i--)
        {
            if (i == pulls.Count - 1 || pulls[i].Entered != pulls[i + 1].Entered) ImGui.TextDisabled(pulls[i].Instance);
            if (ImGui.Selectable($"{pulls[i].Title}{(pulls[i].CauseOf == "" ? "" : $" · {pulls[i].CauseOf}")}##{i}", pulls[i] == shown)) Pick(pulls, i);
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(pulls[i].Names.Plain(pulls[i].Headline, Plugin.Config.PostmortemHideNames));
        }
        ImGui.EndCombo();
        ImGui.TextDisabled(shown.Instance);
    }

    private void Pick(IReadOnlyList<PullReport> pulls, int i) => picked = i == pulls.Count - 1 ? null : pulls[i];

    private static bool StepButton(string id, FontAwesomeIcon icon, string tooltip, bool enabled)
    {
        ImGui.BeginDisabled(!enabled);
        var clicked = ImGuiComponents.IconButton(id, icon);
        ImGui.EndDisabled();
        if (enabled && ImGui.IsItemHovered()) ImGui.SetTooltip(tooltip);
        return clicked;
    }

    private void DrawTally(IReadOnlyList<PullReport> all, PullReport shown)
    {
        var duty = all.Where(p => p.Duty == shown.Duty).ToList();
        var instance = duty.Where(p => p.Entered == shown.Entered).ToList();
        var pulls = wholeDuty ? duty : instance;
        if (duty.Count < 2 || PullReport.Tally(duty).Count == 0 || !ImGui.CollapsingHeader("What ended the pulls###tally")) return;
        if (duty.Count > instance.Count)
        {
            if (ImGui.RadioButton("This instance", !wholeDuty)) wholeDuty = false;
            ImGui.SameLine();
            if (ImGui.RadioButton("All instances of this duty", wholeDuty)) wholeDuty = true;
        }
        GroupingButton("By mechanic", Grouping.Mechanic);
        ImGui.SameLine();
        GroupingButton("By phase", Grouping.Phase);
        ImGui.SameLine();
        GroupingButton("By player", Grouping.Player);
        var tally = PullReport.Tally(pulls, grouping);
        if (tally.Count == 0) TextWrappedColored(MultiplayerUi.MutedColor, grouping == Grouping.Phase ? "The phases of this duty aren't known yet." : "No causes found in these pulls.");
        foreach (var (name, ended) in tally)
        {
            ImGui.TextUnformatted($"{ended.Count}x {ended[^1].Names.Plain(name, Plugin.Config.PostmortemHideNames)}:");
            foreach (var pull in ended)
            {
                ImGui.SameLine();
                if (ImGui.GetContentRegionAvail().X < ImGui.CalcTextSize("0000").X) ImGui.NewLine();
                if (ImGui.SmallButton($"{pull.Number}##{pull.Start.UtcTicks}")) picked = pull == all[^1] ? null : pull;
                if (ImGui.IsItemHovered()) ImGui.SetTooltip(pull.Names.Plain(pull.Headline, Plugin.Config.PostmortemHideNames));
            }
        }
    }

    private void GroupingButton(string label, Grouping by)
    {
        if (ImGui.RadioButton(label, grouping == by)) grouping = by;
    }

    private static void DrawReport(PullReport report)
    {
        if (report.Mechanic != "") ImGui.TextDisabled(report.Mechanic);
        DrawLine(report, "headline", report.Headline, report.Summary);
        if (report.AtFault != "") DrawLine(report, "fault", $"Blamed on: {report.AtFault}");
        if (report.Expected != "")
        {
            ImGui.Spacing();
            ImGui.TextDisabled("What should have happened");
            DrawLine(report, "expected", report.Expected);
        }
        if (report.Chain.Count > 0)
        {
            ImGui.Spacing();
            ImGui.TextDisabled("How it ended");
            DrawSteps(report, "chain", report.Chain);
        }
        if (report.MaybeEarlier != "")
        {
            ImGui.Spacing();
            ImGui.TextDisabled("May have started earlier (not certain)");
            DrawLine(report, "earlier", report.MaybeEarlier);
        }
        ImGui.Spacing();
        if (report.Deaths.Count > 0 && ImGui.CollapsingHeader("Mitigation at each death###deaths")) DrawSteps(report, "deaths", report.Deaths);
        if (report.Others.Count > 0 && ImGui.CollapsingHeader($"Also went wrong ({report.Others.Count})###others")) DrawSteps(report, "others", report.Others);
        if (report.Evidence.Count > 0 && ImGui.CollapsingHeader("What the log shows###evidence")) DrawSteps(report, "evidence", report.Evidence);
    }

    private static void DrawSteps(PullReport report, string id, IReadOnlyList<ReportStep> steps)
    {
        for (var i = 0; i < steps.Count; i++) DrawLine(report, $"{id}{i}", $"{ReportText.Clock(steps[i].T)}  {steps[i].Text}");
    }

    private static void DrawLine(PullReport report, string id, string text, string? shared = null)
    {
        ImGui.PushID(id);
        var line = report.Names.Shared(shared ?? text, Plugin.Config.PostmortemHideNames);
        if (LineIcon("copy", FontAwesomeIcon.Copy, true, "Copy this line")) ImGui.SetClipboardText(line);
        ImGui.SameLine(0, 4 * ImGuiHelpers.GlobalScale);
        var canSend = PartyChat.Available;
        if (LineIcon("party", FontAwesomeIcon.CommentDots, canSend && ImGui.GetIO().KeyShift, canSend ? "Shift+click: send this line to party chat" : "Party chat is off inside a simulated arena"))
            PartyChat.Send(line);
        ImGui.SameLine();
        ImGui.BeginGroup();
        DrawText(report, text);
        ImGui.EndGroup();
        ImGui.PopID();
    }

    private static bool LineIcon(string id, FontAwesomeIcon icon, bool armed, string tooltip)
    {
        var size = new Vector2(ImGui.GetTextLineHeight() * 1.2f, ImGui.GetTextLineHeight());
        var at = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, size) && armed;
        var hovered = ImGui.IsItemHovered();
        ImGui.PushFont(UiBuilder.IconFont);
        var glyph = icon.ToIconString();
        var offset = (size - ImGui.CalcTextSize(glyph)) / 2;
        ImGui.GetWindowDrawList().AddText(at + offset, ImGui.GetColorU32(hovered && armed ? ImGuiCol.Text : ImGuiCol.TextDisabled), glyph);
        ImGui.PopFont();
        if (hovered) ImGui.SetTooltip(tooltip);
        return clicked;
    }

    // ImGui can't change colour inside wrapped text, so the words are placed one by one. Only the gap to
    // the previous word is given: inside a group, SameLine counts an absolute offset from the group.
    private static void DrawText(PullReport report, string text)
    {
        var room = ImGui.GetContentRegionAvail().X;
        var space = ImGui.CalcTextSize(" ").X;
        var used = 0f;
        var gap = 0f;
        var first = true;
        foreach (var part in report.Names.Split(text, Plugin.Config.PostmortemHideNames))
        {
            var words = part.Text.Split(' ');
            for (var i = 0; i < words.Length; i++)
            {
                if (i > 0) gap += space;
                if (words[i].Length == 0) continue;
                var width = ImGui.CalcTextSize(words[i]).X;
                if (!first && (gap == 0 || used + gap + width <= room))
                {
                    ImGui.SameLine(0, gap);
                    used += gap + width;
                }
                else used = width;
                (first, gap) = (false, 0);
                if (part.IsPlayer) ImGui.TextColored(part.IsYou ? YouColor : PlayerColor, words[i]);
                else ImGui.TextUnformatted(words[i]);
            }
        }
    }

    private static bool Contains(IReadOnlyList<PullReport> pulls, PullReport? report)
    {
        foreach (var pull in pulls)
            if (pull == report) return true;
        return false;
    }

    private static void TextWrappedColored(Vector4 color, string text)
    {
        ImGui.PushStyleColor(ImGuiCol.Text, color);
        ImGui.TextWrapped(text);
        ImGui.PopStyleColor();
    }
}
