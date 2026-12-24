using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Scenarios.DmuNative.Forsaken;

public sealed class DmuForsakenSettingsWindow
{
    private static readonly (string Label, PartyRole Role)[] SupportRoles =
    [
        ("MT", PartyRole.MainTank), ("ST", PartyRole.OffTank),
        ("H1", PartyRole.RegenHealer), ("H2", PartyRole.ShieldHealer),
    ];

    private static readonly (string Label, PartyRole Role)[] DpsRoles =
    [
        ("D1", PartyRole.MeleeDpsA), ("D2", PartyRole.MeleeDpsB),
        ("D3", PartyRole.PhysRangedDps), ("D4", PartyRole.CasterDps),
    ];

    public DmuForsakenStateOverrides Overrides { get; } = new();

    public void Draw()
    {
        if (SettingsGrid.ResetButton()) ResetAll();
        if (SettingsGrid.Begin("##dmuforsaken"))
        {
            // The two Stack rows name a seat, but the fight picks one player out of a group --
            // there is no per-seat choice to make, the way a number or a tether is.
            SettingsGrid.FightOnlyNote();
#if DEBUG
            DrawFirstEndAttack();
            DrawNewNorth();
#endif
            DrawSupportLockon();
            DrawSupportStack();
            DrawDpsStack();
            SettingsGrid.End();
        }
    }

#if DEBUG
    private void DrawFirstEndAttack()
    {
        var v = Overrides.EndAttacks[0];
        SettingsGrid.Row("First End:");
        if (ImGui.RadioButton("Auto##firstend",   v == null))                 Overrides.EndAttacks[0] = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("Future##firstend", v == EndAttack.FuturesEnd)) Overrides.EndAttacks[0] = EndAttack.FuturesEnd;
        ImGui.SameLine();
        if (ImGui.RadioButton("Past##firstend",   v == EndAttack.PastsEnd))   Overrides.EndAttacks[0] = EndAttack.PastsEnd;
    }

    private void DrawNewNorth()
    {
        var v = Overrides.NewNorth;
        SettingsGrid.Row("New North:");
        if (ImGui.RadioButton("Auto##newnorth", v == null)) Overrides.NewNorth = null;
        foreach (var d in Direction.All)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{d.Name()}##newnorth", v == d)) Overrides.NewNorth = d;
        }
    }
#endif

    private void DrawSupportLockon()
    {
        var v = Overrides.SupportLockon;
        SettingsGrid.Row("Supports:");
        if (ImGui.RadioButton("Auto##supportlockon",    v == null))                   Overrides.SupportLockon = null;
        ImGui.SameLine();
        if (ImGui.RadioButton("Chariot##supportlockon", v == LockonId.ForsakenChariot)) Overrides.SupportLockon = LockonId.ForsakenChariot;
        ImGui.SameLine();
        if (ImGui.RadioButton("Cone##supportlockon",    v == LockonId.ForsakenCone))    Overrides.SupportLockon = LockonId.ForsakenCone;
    }

    private void DrawSupportStack()
    {
        var v = Overrides.SupportStackRole;
        SettingsGrid.Row("Support Stack:");
        if (ImGui.RadioButton("Auto##supportstack", v == null)) Overrides.SupportStackRole = null;
        foreach (var (label, role) in SupportRoles)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{label}##supportstack", v == role)) Overrides.SupportStackRole = role;
        }
    }

    private void DrawDpsStack()
    {
        var v = Overrides.DpsStackRole;
        SettingsGrid.Row("Dps Stack:");
        if (ImGui.RadioButton("Auto##dpsstack", v == null)) Overrides.DpsStackRole = null;
        foreach (var (label, role) in DpsRoles)
        {
            ImGui.SameLine();
            if (ImGui.RadioButton($"{label}##dpsstack", v == role)) Overrides.DpsStackRole = role;
        }
    }

    private void ResetAll()
    {
#if DEBUG
        Overrides.EndAttacks[0] = null;
        Overrides.NewNorth = null;
#endif
        Overrides.SupportLockon = null;
        Overrides.SupportStackRole = null;
        Overrides.DpsStackRole = null;
    }
}
