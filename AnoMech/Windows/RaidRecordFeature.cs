using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Live;
using AnoMech.Postmortem.Stats;
using Dalamud.Game.Text;
using Dalamud.Interface.Windowing;

namespace AnoMech.Windows;

// Everything the raid record adds to the plugin. While locked none of it exists: no file is opened,
// no event is followed, no window is there, and its commands do what any unknown command does.
internal sealed class RaidRecordFeature : IDisposable
{
    private readonly PostmortemService review;
    private readonly WindowSystem windows;
    private RaidRecord? record;
    private List<Window> shown = [];

    public RaidRecordFeature(PostmortemService review, WindowSystem windows)
    {
        (this.review, this.windows) = (review, windows);
        if (Plugin.Config.RaidRecordUnlocked) Start();
    }

    // False means the command isn't one of ours, as far as anyone can tell.
    public bool Handles(string command) => Handles(command, UnlockCode.Matches);

    internal bool Handles(string command, Func<string, bool> unlocks)
    {
        var parts = command.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 2 && parts[0].Equals("unlock", StringComparison.OrdinalIgnoreCase) && unlocks(parts[1]))
        {
            Unlock();
            return true;
        }
        if (record == null || parts.Length == 0 || !parts[0].Equals("stats", StringComparison.OrdinalIgnoreCase)) return false;
        if (parts.Length == 2) record.Print(parts[1]);
        else shown[0].Toggle();
        return true;
    }

    public void Dispose() => Stop();

    private void Unlock()
    {
        if (record == null)
        {
            Plugin.Config.RaidRecordUnlocked = true;
            Plugin.Config.Save();
            Start();
        }
        Plugin.ChatGui.Print(new XivChatEntry { Type = XivChatType.Echo, Message = "[FluffySim] Raid record unlocked. \"/fluffysim stats\" opens it." });
        shown[0].IsOpen = true;
    }

    // Called while the window is being drawn, so the window goes a frame later.
    private void Lock()
    {
        Plugin.Config.RaidRecordUnlocked = false;
        Plugin.Config.Save();
        Plugin.Framework.RunOnTick(Stop, delayTicks: 1);
    }

    private void Start()
    {
        record = new(review);
        shown = [new RaidRecordWindow(record, Lock), new PartyFinderRecordWindow(record)];
        foreach (var window in shown) windows.AddWindow(window);
    }

    private void Stop()
    {
        // On unload the plugin has already emptied the window list.
        foreach (var window in shown.Where(w => windows.Windows.Contains(w))) windows.RemoveWindow(window);
        shown = [];
        record?.Dispose();
        record = null;
    }
}
