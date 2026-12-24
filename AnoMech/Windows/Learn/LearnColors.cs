using System.Numerics;
using AnoMech.Core.Game.Learn;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Windows.Learn;

internal static class LearnColors
{
    internal static readonly Vector4 Go = new(1.00f, 0.82f, 0.25f, 1f);
    internal static readonly Vector4 Urgent = new(1.00f, 0.40f, 0.30f, 1f);
    internal static readonly Vector4 There = new(0.35f, 0.90f, 0.45f, 1f);
    internal static readonly Vector4 Muted = new(0.65f, 0.65f, 0.70f, 1f);
    internal static readonly Vector4 Accent = new(0.55f, 0.75f, 1.00f, 1f);
    internal static readonly Vector4 Gaze = new(0.80f, 0.55f, 1.00f, 1f);

    internal static uint Text => ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.95f));
    internal static uint Timer => ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 1f));
    internal static uint Shadow => ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.75f));

    internal static uint ForStep(bool reached, float? remaining, float urgentSeconds)
        => ImGui.GetColorU32(reached ? There : remaining is { } left && left <= urgentSeconds ? Urgent : Go);

    internal static Vector4 ForGrade(StepGrade grade) => grade switch
    {
        StepGrade.OnTime => There,
        StepGrade.Late => Go,
        StepGrade.WrongPlace or StepGrade.WrongFacing or StepGrade.Failed => Urgent,
        _ => Muted,
    };

    internal static string Label(StepGrade grade) => grade switch
    {
        StepGrade.OnTime => "On time",
        StepGrade.Late => "Late",
        StepGrade.WrongPlace => "Wrong place",
        StepGrade.WrongFacing => "Wrong facing",
        StepGrade.Failed => "Failed",
        StepGrade.Skipped => "Skipped",
        _ => "...",
    };
}
