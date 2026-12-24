using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Live;
using AnoMech.Postmortem.Stats;
using Dalamud.Game.Text;
using Dalamud.Interface.Windowing;

namespace AnoMech.Windows;

// The one gate in front of the wipe review and the raid record. While locked none of it exists: no log
// or record is opened, no event or chat is followed, no window or setting is there, and its commands
// do what any unknown command does.
internal sealed class WipeReviewFeature : IDisposable
{
    private readonly WindowSystem windows;
    private readonly Action openSettings;
    private PostmortemWindow? reviewWindow;
    private RaidRecordWindow? recordWindow;
    private RaidRecord? record;
    private List<Window> shown = [];

    public WipeReviewFeature(WindowSystem windows, Action openSettings)
    {
        (this.windows, this.openSettings) = (windows, openSettings);
        if (Plugin.Config.WipeReviewUnlocked) Start();
    }

    // Null while locked.
    public PostmortemService? Service { get; private set; }

    public void OpenReview() => reviewWindow?.IsOpen = true;

    // False means the command isn't one of ours, as far as anyone can tell.
    public bool Handles(string command) => Handles(command, UnlockCode.Matches);

    internal bool Handles(string command, Func<string, bool> unlocks)
    {
        var parts = command.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) return false;
        bool Is(string name) => parts[0].Equals(name, StringComparison.OrdinalIgnoreCase);
        var rest = parts.Length == 2 ? parts[1] : null;
        if (rest != null && Is("unlock") && unlocks(rest))
        {
            Unlock();
            return true;
        }
        if (Service == null) return false;
        if (Is("wipe"))
        {
            if (rest != null) reviewWindow!.OpenFile(rest);
            else reviewWindow!.Toggle();
            return true;
        }
        if (!Is("stats")) return false;
        if (rest != null) record!.Print(rest);
        else recordWindow!.Toggle();
        return true;
    }

    public void Dispose() => Stop();

    private void Unlock()
    {
        Plugin.Config.WipeReviewUnlocked = true;
        Plugin.Config.Save();
        if (Service == null) Start();
        Plugin.ChatGui.Print(new XivChatEntry { Type = XivChatType.Echo, Message = "[FluffySim] Wipe review and raid record unlocked. \"/fluffysim wipe\" and \"/fluffysim stats\" open them; the options are in the settings." });
        recordWindow!.IsOpen = true;
    }

    // Called while the window is being drawn, so everything goes a frame later.
    internal void Lock()
    {
        Plugin.Config.WipeReviewUnlocked = false;
        Plugin.Config.Save();
        Plugin.Framework.RunOnTick(() =>
        {
            if (!Plugin.Config.WipeReviewUnlocked) Stop();
        }, delayTicks: 1);
    }

    private void Start()
    {
        Service = new();
        Service.SettingsClicked += openSettings;
        record = new(Service);
        shown = [reviewWindow = new(Service, openSettings), recordWindow = new(record, Lock), new PartyFinderRecordWindow(record)];
        foreach (var window in shown) windows.AddWindow(window);
    }

    private void Stop()
    {
        // On unload the plugin has already emptied the window list.
        foreach (var window in shown.Where(w => windows.Windows.Contains(w))) windows.RemoveWindow(window);
        shown = [];
        reviewWindow?.Dispose();
        record?.Dispose();
        Service?.Dispose();
        (reviewWindow, recordWindow, record, Service) = (null, null, null, null);
    }
}
