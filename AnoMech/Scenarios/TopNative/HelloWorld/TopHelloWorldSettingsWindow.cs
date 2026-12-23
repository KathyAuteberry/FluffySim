using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.TopNative.HelloWorld;

public sealed class TopHelloWorldSettingsWindow
{
    public TopHelloWorldStateOverrides Overrides { get; } = new();
    private PartyRole editingSeat = PartyRole.MainTank;

    public void Draw()
    {
        if (SettingsGrid.ResetButton())
        {
            Overrides.OverflowWithBlue = null;
            if (!PerRole.SeatsActive) Overrides.FirstRole.Mine = null;
        }
        if (SettingsGrid.Begin("##tophelloworld"))
        {
            if (!PerRole.SeatsActive) DrawFirstRole();
            TopNativeSettings.BoolRow("Defamations:", "##hwcolor", Overrides.OverflowWithBlue, v => Overrides.OverflowWithBlue = v, "Blue", "Red");
            SettingsGrid.End();
        }
    }

    public void DrawPerPlayer()
    {
        if (SettingsGrid.ResetButton()) Overrides.FirstRole.Clear();
        if (SettingsGrid.Begin("##tophelloworldplayers"))
        {
            editingSeat = SettingsGrid.SeatRow("##tophelloworldseat", editingSeat);
            DrawFirstRole();
            SettingsGrid.ForcedRecapRow("Roles set:", Overrides.FirstRole);
            SettingsGrid.End();
        }
        SettingsGrid.ConflictRows(Overrides.Validate());
    }

    private void DrawFirstRole()
        => SettingsGrid.PlayerChoiceRow("first loop:", "##hwrole", Overrides.FirstRole, editingSeat,
            [(HelloRole.Overflow, "Overflow"), (HelloRole.Synchronization, "Synchronization"), (HelloRole.Local, "Local"), (HelloRole.Remote, "Remote")]);
}
