using System;
using System.Globalization;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Native.Interfaces;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using LuminaAction = Lumina.Excel.Sheets.Action;

namespace AnoMech.Windows.Learn;

// The 2D half of Learn Mode: what to do next and by when, actions to press with their icons,
// the grade of the step just resolved, the fight's timeline bar, anything the scenario adds
// below it, and the report (and confetti) once the run is over.
internal sealed class LearnPanelWindow : Window
{
    private const float BarWidthPx = 560f;
    private const float GradeFlashSeconds = 2f;
    private const float IconPx = 40f;

    private PlayerGuidance? celebrated;

    public LearnPanelWindow() : base("Learn Mode###FluffySimLearnPanel")
    {
        Flags = ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoFocusOnAppearing
                | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoScrollbar;
        RespectCloseHotkey = false;
        ShowCloseButton = false;
        DisableWindowSounds = true;
        IsOpen = true;
    }

    public override bool DrawConditions() => Plugin.Game.World.Guidance is not null;

    public override void PreDraw()
    {
        var display = ImGui.GetIO().DisplaySize;
        Position = new Vector2((display.X - (BarWidthPx + 32f) * ImGuiHelpers.GlobalScale) / 2f, 60f * ImGuiHelpers.GlobalScale);
        PositionCondition = ImGuiCond.FirstUseEver;
    }

    public override void Draw()
    {
        if (Plugin.Game.World.Guidance is not { } guidance) return;
        var width = BarWidthPx * ImGuiHelpers.GlobalScale;
        if (guidance.Cleared && !ReferenceEquals(celebrated, guidance))
        {
            celebrated = guidance;
            Confetti.Launch();
        }

        if (guidance.Finished || guidance.PlayerDown || Plugin.Game.Status is SessionStatus.Failed or SessionStatus.Frozen) DrawReport(guidance, width);
        else
        {
            DrawPause(width);
            DrawNotes(guidance, width);
            DrawInstructions(guidance, width);
        }

        ImGui.Spacing();
        LearnTimelineBar.Draw(guidance.Timeline, guidance.StartedAt, guidance.Now, width);
        if (Plugin.Game.ActiveScenario?.LearnSheet is { } sheet) LearnSheetTable.Draw(sheet, guidance.Now, width);
        Plugin.Game.ActiveScenario?.DrawLearnPanel(guidance);
    }

    // The main window is collapsed during a run, so Resume lives here too.
    private static void DrawPause(float width)
    {
        var game = Plugin.Game;
        if (!game.Paused) return;
        var pause = Windows.ScenarioPauseControls.Evaluate(game, Plugin.Multiplayer.InSession);
        using (LearnFonts.Push(1.35f))
            ImGui.TextColored(LearnColors.Accent, game.LearnAssist switch
            {
                { AutoPaused: true, PausedForNotes: [var note, ..], PausedForRows.Count: 0 } => $"Paused: {note.Title}. Read it below, then resume.",
                { AutoPaused: true, PausedForNotes.Count: > 0 } => "Paused: read the line and your debuffs below, then resume.",
                { AutoPaused: true } => "Paused: new debuffs. Read them below, then resume.",
                _ => "Paused.",
            });
        ImGui.BeginDisabled(!pause.Enabled);
        using (LearnFonts.Push(1.2f))
            if (ImGui.Button("Resume##learn-resume", new Vector2(width, 0f)))
                Windows.ScenarioPauseControls.Press(game, Plugin.Multiplayer.InSession);
        ImGui.EndDisabled();
        ImGui.Spacing();
    }

    private static void DrawNotes(PlayerGuidance guidance, float width)
    {
        if (Plugin.Game.LearnAssist is not { } assist) return;
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
        foreach (var note in assist.NotesShownAt(guidance.Now))
        {
            using (LearnFonts.Push(1.2f))
                ImGui.TextColored(LearnColors.Accent, note.Title);
            foreach (var line in note.Lines) ImGui.TextUnformatted(line);
            ImGui.Spacing();
        }
        ImGui.PopTextWrapPos();
    }

    private static void DrawInstructions(PlayerGuidance guidance, float width)
    {
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
        if (guidance.CurrentMove is { } step)
        {
            var left = step.Deadline is { } due ? due - guidance.Now : (float?)null;
            using (LearnFonts.Push(1.35f))
                ImGui.TextColored(step.Reached ? LearnColors.There : LearnColors.Go, Describe(guidance, step));
            if (left is { } seconds)
                ImGui.TextColored(seconds <= 1.5f && !step.Reached ? LearnColors.Urgent : LearnColors.Muted,
                    step.Reached ? $"In place. Hold it for {Seconds(seconds)}."
                        : step is { Facing: not null, InPlace: true } ? $"Turn along the arrow: {Seconds(seconds)} left"
                        : $"{Seconds(seconds)} to get there");
            if (step.Sprint && !step.Reached)
            {
                ImGui.SameLine();
                ImGui.TextColored(LearnColors.Accent, " Sprint!");
            }
        }
        else
        {
            ImGui.TextColored(LearnColors.Muted, "Nothing to do yet: watch the next mechanic.");
        }

        var number = guidance.CurrentMove is null ? 1 : 2;
        foreach (var next in guidance.Upcoming.Take(2))
        {
            var label = number == 2 ? "Next" : "Then";
            var due = next.Deadline is { } nextDue ? $" (by {Seconds(nextDue - guidance.Now)})" : "";
            ImGui.TextColored(LearnColors.Accent with { W = number == 2 ? 0.9f : 0.6f }, $"{number}. {label}: {Describe(guidance, next)}{due}");
            number++;
        }

        foreach (var action in guidance.OpenActions)
            DrawAction(guidance, action);

        if (guidance.Steps.LastOrDefault(s => s.Grade is not (StepGrade.Pending or StepGrade.Skipped)) is { GradedAt: { } at } graded
            && guidance.Now - at <= GradeFlashSeconds)
            ImGui.TextColored(LearnColors.ForGrade(graded.Grade), $"{GuidanceText.Title(graded.Label)}: {LearnColors.Label(graded.Grade)}");
        ImGui.PopTextWrapPos();
    }

    private static void DrawAction(PlayerGuidance guidance, GuidanceStep action)
    {
        var size = new Vector2(IconPx, IconPx) * ImGuiHelpers.GlobalScale;
        if (Plugin.DataManager.GetExcelSheet<LuminaAction>().GetRowOrDefault(action.ActionId) is { Icon: var icon and > 0 })
        {
            var texture = Plugin.TextureProvider.GetFromGameIcon((uint)icon).GetWrapOrEmpty();
            if (texture.Handle != 0)
            {
                ImGui.Image(texture.Handle, size);
                ImGui.SameLine();
            }
        }
        ImGui.BeginGroup();
        using (LearnFonts.Push(1.2f))
            ImGui.TextColored(LearnColors.Go, Describe(guidance, action));
        if (action.Deadline is { } due) ImGui.TextColored(LearnColors.Muted, $"within {Seconds(due - guidance.Now)}");
        ImGui.EndGroup();
    }

    private static void DrawReport(PlayerGuidance guidance, float width)
    {
        var graded = guidance.Steps.Where(s => s.Grade is not (StepGrade.Pending or StepGrade.Skipped)).ToList();
        using (LearnFonts.Push(1.35f))
        {
            if (guidance.Cleared) ImGui.TextColored(LearnColors.There, "Mechanic cleared!");
            else if (guidance.PlayerDown) ImGui.TextColored(LearnColors.Urgent, "You went down.");
            else ImGui.TextColored(LearnColors.Muted, "Run over.");
        }

        foreach (var grade in new[] { StepGrade.OnTime, StepGrade.Late, StepGrade.WrongPlace, StepGrade.WrongFacing, StepGrade.Failed })
        {
            ImGui.TextColored(LearnColors.ForGrade(grade), $"{LearnColors.Label(grade)}: {graded.Count(s => s.Grade == grade)}");
            ImGui.SameLine(0f, 18f * ImGuiHelpers.GlobalScale);
        }
        ImGui.NewLine();

        var misses = graded.Where(s => s.Grade != StepGrade.OnTime).ToList();
        if (misses.Count == 0 || !ImGui.CollapsingHeader($"What to work on ({misses.Count})###learn-misses")) return;
        if (!ImGui.BeginTable("###learn-report", 3, ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingFixedFit, new Vector2(width, 0f))) return;
        foreach (var step in misses)
        {
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(step.Deadline is { } due ? $"{due.ToString("0.0", CultureInfo.InvariantCulture)}s" : "");
            ImGui.TableNextColumn();
            ImGui.TextColored(LearnColors.ForGrade(step.Grade), LearnColors.Label(step.Grade));
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(Describe(guidance, step));
        }
        ImGui.EndTable();
    }

    private static string Describe(PlayerGuidance guidance, GuidanceStep step)
        => GuidanceText.Describe(step, guidance.Texts, id => Natives.Data.ActionName(id));

    private static string Seconds(float seconds) => $"{MathF.Max(0f, seconds).ToString("0.0", CultureInfo.InvariantCulture)} s";
}
