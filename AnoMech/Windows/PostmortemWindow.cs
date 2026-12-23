using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Live;
using Dalamud.Bindings.ImGui;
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

    public PostmortemWindow(PostmortemService service, Action openSettings) : base("Wipe Review###FluffySimPostmortem")
    {
        this.service = service;
        this.openSettings = openSettings;
        Size = new Vector2(520, 380);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(360, 200), MaximumSize = new Vector2(float.MaxValue, float.MaxValue) };
        service.Wiped += OnWiped;
    }

    public void Dispose() => service.Wiped -= OnWiped;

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
        }
        ImGui.Separator();
        if (ImGui.Button("Settings")) openSettings();
    }

    private void DrawFile(FileAnalysis file)
    {
        ImGui.TextDisabled(Path.GetFileName(file.Path));
        ImGui.SameLine();
        if (ImGui.SmallButton("Back to this session"))
        {
            service.CloseFile();
            picked = null;
        }
        if (file.Error != null) TextWrappedColored(MultiplayerUi.BadColor, file.Error);
        else if (!file.Done) ImGui.ProgressBar(file.Progress, new Vector2(-1, 0), "Reading the log...");
    }

    private void DrawPicker(IReadOnlyList<PullReport> pulls, PullReport shown)
    {
        ImGui.SetNextItemWidth(-1);
        if (!ImGui.BeginCombo("##pull", shown.Title)) return;
        for (var i = pulls.Count - 1; i >= 0; i--)
        {
            if (ImGui.Selectable($"{pulls[i].Title}##{i}", pulls[i] == shown)) picked = i == pulls.Count - 1 ? null : pulls[i];
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(pulls[i].Names.Plain(pulls[i].Headline, Plugin.Config.PostmortemHideNames));
        }
        ImGui.EndCombo();
    }

    private static void DrawReport(PullReport report)
    {
        if (report.Mechanic != "") ImGui.TextDisabled(report.Mechanic);
        DrawText(report, report.Headline);
        if (report.AtFault != "")
        {
            ImGui.Spacing();
            DrawText(report, $"Made by: {report.AtFault}");
        }
        if (report.Expected != "")
        {
            ImGui.Spacing();
            ImGui.TextDisabled("What should have happened");
            DrawText(report, report.Expected);
        }
        if (report.Chain.Count > 0)
        {
            ImGui.Spacing();
            ImGui.TextDisabled("How it ended");
            DrawSteps(report, report.Chain);
        }
        if (report.MaybeEarlier != "")
        {
            ImGui.Spacing();
            ImGui.TextDisabled("May have started earlier (not certain)");
            DrawText(report, report.MaybeEarlier);
        }
        ImGui.Spacing();
        if (report.Others.Count > 0 && ImGui.CollapsingHeader($"Also went wrong ({report.Others.Count})###others")) DrawSteps(report, report.Others);
        if (report.Evidence.Count > 0 && ImGui.CollapsingHeader("What the log shows###evidence")) DrawSteps(report, report.Evidence);
    }

    private static void DrawSteps(PullReport report, IReadOnlyList<ReportStep> steps)
    {
        foreach (var step in steps) DrawText(report, $"{ReportText.Clock(step.T)}  {step.Text}");
    }

    // ImGui can't change colour inside wrapped text, so the words are placed one by one.
    private static void DrawText(PullReport report, string text)
    {
        var left = ImGui.GetCursorPosX();
        var right = left + ImGui.GetContentRegionAvail().X;
        var x = left;
        var space = ImGui.CalcTextSize(" ").X;
        var first = true;
        foreach (var part in report.Names.Split(text, Plugin.Config.PostmortemHideNames))
        {
            var words = part.Text.Split(' ');
            for (var i = 0; i < words.Length; i++)
            {
                if (i > 0) x += space;
                if (words[i].Length == 0) continue;
                var width = ImGui.CalcTextSize(words[i]).X;
                if (!first && x + width <= right) ImGui.SameLine(x, 0);
                else x = left;
                first = false;
                if (part.IsPlayer) ImGui.TextColored(part.IsYou ? YouColor : PlayerColor, words[i]);
                else ImGui.TextUnformatted(words[i]);
                x += width;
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
