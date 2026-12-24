using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Stats;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace AnoMech.Windows;

// Sits beside a Party Finder listing the player opened and says whom of its members they have raided with.
internal sealed class PartyFinderRecordWindow : Window
{
    private const string Listing = "LookingForGroupDetail";

    private readonly RaidRecord record;
    private List<ulong> members = [];
    private List<PersonStats> known = [];
    private int seen = -1;
    private uint duty;
    private float width;

    public PartyFinderRecordWindow(RaidRecord record) : base("Raid Record###FluffySimPartyFinderRecord",
        ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoCollapse)
    {
        this.record = record;
        IsOpen = true;
        ShowCloseButton = false;
        RespectCloseHotkey = false;
        DisableWindowSounds = true;
        PositionCondition = ImGuiCond.Always;
    }

    public override bool DrawConditions()
    {
        if (!Plugin.Config.RaidRecordInPartyFinder || Natives.Zone.IsActive) return false;
        var addon = Plugin.GameGui.GetAddonByName(Listing);
        if (addon.IsNull || !addon.IsReady || !addon.IsVisible) return false;
        // Nobody has a record in a duty the wipe review doesn't read.
        if (OpenedListing.Territory() is not { } listed || !Analyzer.Follows(listed)) return false;
        duty = listed;
        var now = OpenedListing.Members();
        if (now.Count == 0) return false;
        if (record.Store.Revision != seen || !now.SequenceEqual(members))
        {
            var at = record.Store.Revision;
            if (record.Store.TryRead(b => PersonStats.Of(b, now), out var found))
                (members, known, seen) = (now, found, at);
            // Never show one party's numbers beside another.
            else if (!now.SequenceEqual(members)) return false;
        }
        var screen = ImGui.GetMainViewport();
        var right = addon.X + addon.ScaledWidth;
        Position = screen.Pos + new Vector2(right + width > screen.Size.X ? Math.Max(0, addon.X - width) : right, addon.Y);
        return true;
    }

    public override void Draw()
    {
        width = ImGui.GetWindowWidth();
        if (known.Count == 0) ImGui.TextDisabled("Nobody here has been in a pull with you while recording was on.");
        else if (ImGui.BeginTable("##known", 5, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.BordersInnerV))
        {
            foreach (var column in new[] { "Player", "Fluffiness here", "Overall", "Pulls", "Blamed for" }) ImGui.TableSetupColumn(column);
            ImGui.TableHeadersRow();
            foreach (var s in known) DrawRow(s);
            ImGui.EndTable();
        }
        if (known.Count > 0 && members.Count > known.Count) ImGui.TextDisabled($"{members.Count - known.Count} more: yourself, new to you, or known from older logs only.");
    }

    private void DrawRow(PersonStats s)
    {
        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        var name = RaidRecordWindow.Shown(s.Name, s.Me);
        ImGui.TextUnformatted(name);
        if (ImGui.IsItemHovered())
        {
            ImGui.BeginTooltip();
            foreach (var line in RecordText.Lines(s, RaidRecord.Duty).Skip(1)) ImGui.TextUnformatted(line);
            ImGui.EndTooltip();
        }
        ImGui.TableNextColumn();
        FluffinessCard.Cell(name, s.Duties.FirstOrDefault(d => d.Territory == duty)?.Rating ?? default, s.Rating, s.ByDuty);
        ImGui.TableNextColumn();
        FluffinessCard.Cell(name, s.Rating, s.Rating, s.ByDuty);
        ImGui.TableNextColumn();
        ImGui.TextUnformatted($"{s.Total.Pulls}");
        ImGui.TableNextColumn();
        ImGui.TextUnformatted($"{s.Total.BlamedFor}");
    }
}
