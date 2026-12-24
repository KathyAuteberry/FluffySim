using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.DsrNative.DeathOfTheHeavens;

public sealed class DsrDeathOfTheHeavensSettingsWindow
{
    private static readonly string[] SlotLabels =
        ["My role's spot (MT ST H1 H2 | D1 D2 D3 D4)", "1 (left end)", "2", "3", "4 (left centre)", "5 (right centre)", "6", "7", "8 (right end)"];

    public DsrDeathOfTheHeavensStateOverrides Overrides { get; } = new() { PlayerDoom = Plugin.Config?.DsrDeathDoom };

    public void Draw()
    {
        var doom = Overrides.PlayerDoom is { } forced ? (forced ? 1 : 2) : 0;
        string[] labels = ["Random", "Doom", "No Doom"];
        if (ImGui.Combo("Assignment", ref doom, labels, labels.Length))
        {
            Overrides.PlayerDoom = doom == 0 ? null : doom == 1;
            Plugin.Config.DsrDeathDoom = Overrides.PlayerDoom;
            Plugin.Config.Save();
        }
        if (SettingsGrid.ResetButton()) Overrides.PlayerCongaSlot = null;

        if (SettingsGrid.Begin("##dsrp5death"))
        {
            SettingsGrid.Row("Conga spot:");
            var idx = Overrides.PlayerCongaSlot is { } slot ? slot + 1 : 0;
            SettingsGrid.ItemWidth(260);
            if (ImGui.Combo("##dsrconga", ref idx, SlotLabels, SlotLabels.Length))
                Overrides.PlayerCongaSlot = idx == 0 ? null : idx - 1;
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip("Your place in the line facing the warrior; the bots shift to fill the rest.");
            SettingsGrid.End();
        }
    }
}
