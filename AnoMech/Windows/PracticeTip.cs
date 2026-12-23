using System;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Postmortem.Stats;
using AnoMech.Scenarios;
using AnoMech.Scenarios.DmuNative.Trine;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Windows;

// The one mechanic worth practising, with a button that picks its scenario in the main window.
internal static class PracticeTip
{
    public static bool Practisable(Type scenario, string? strategy) => Of(scenario) is { } found && Has(found, strategy);

    // Trine is played the same way in every strategy.
    internal static bool Has(IScenario scenario, string? strategy)
        => strategy == null || scenario is DmuTrineScenario || scenario.AiStrats.Any(ai => ai.Group == strategy);

    private static IScenario? Of(Type? scenario) => Plugin.Game.Catalog.Scenarios.FirstOrDefault(s => s.GetType() == scenario);

    public static void Draw(Practice practice, PartyRole? role)
    {
        if (practice.Advice != PracticeAdvice.Practise || Of(practice.Scenario) is not { } scenario)
        {
            if (practice.Advice != PracticeAdvice.Practise) ImGui.TextDisabled(practice.Text(""));
            return;
        }
        var blocked = Plugin.MainWindow.PractiseBlockedReason();
        ImGui.BeginDisabled(blocked != null);
        if (ImGui.Button("Practise it")) Plugin.MainWindow.Practise(scenario, practice.Strategy, role ?? practice.Seat);
        ImGui.EndDisabled();
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(blocked ?? "Picks this scenario in the simulator. Nothing starts until you press Start there.\nPractice doesn't change your Fluffiness; only real pulls do.");
        ImGui.SameLine();
        ImGui.AlignTextToFramePadding();
        ImGui.TextWrapped(practice.Text(scenario.Name));
    }
}
