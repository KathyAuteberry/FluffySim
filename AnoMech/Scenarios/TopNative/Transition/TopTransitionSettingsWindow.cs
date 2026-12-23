using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.TopNative.Transition;

public sealed class TopTransitionSettingsWindow
{
    public TopTransitionStateOverrides Overrides { get; } = new();
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        if (SettingsGrid.ResetButton())
        {
            Overrides.FirstArmsNorth = null;
            if (!PerRole.SeatsActive) Overrides.Debuff.Mine = null;
        }
        if (SettingsGrid.Begin("##toptransition"))
        {
            if (!PerRole.SeatsActive) DrawDebuff();
            TopNativeSettings.BoolRow("First arms:", "##arms", Overrides.FirstArmsNorth, v => Overrides.FirstArmsNorth = v, "N/120/240", "60/S/300");
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.ResetButton()) Overrides.Debuff.Clear();
        if (SettingsGrid.Begin("##toptransitionplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##toptransitionseat", editingSeat);
            DrawDebuff();
            SettingsGrid.ForcedRecapRow("Debuffs set:", Overrides.Debuff);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawDebuff()
        => SettingsGrid.PlayerChoiceRow("debuff:", "##trdebuff", Overrides.Debuff, editingSeat,
            [(SniperDebuff.Sniper, "Sniper"), (SniperDebuff.HighPowered, "High-powered"), (SniperDebuff.None, "None")]);
}
