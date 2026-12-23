using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AnoMech.Core;
using AnoMech.Scenarios;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;

namespace AnoMech.Postmortem.Live;

// Ties the log worker to the game: which duty the player is in, their settings, and the Echo lines
// after a wipe. Everything here runs on the framework thread.
internal sealed class PostmortemService : IDisposable
{
    private const int KeptPulls = 100;
    private const ushort LinkColor = 710;

    private readonly PostmortemWorker worker;
    private readonly List<PullReport> pulls = [];
    private DateTimeOffset lastStart = DateTimeOffset.MinValue;
    private bool disposed;

    public event Action<PullReport>? Wiped;
    public event Action<PullReport>? Ended;
    public event Action<PullReport>? LinkClicked;

    public PostmortemService()
    {
        var iinact = Path.Combine(Plugin.PluginInterface.ConfigFile.DirectoryName ?? "", "IINACT.json");
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        worker = new(configured => LogFolder.Find(configured, iinact, documents),
            report => _ = Plugin.Framework.RunOnFrameworkThread(() => Add(report)),
            message => DiagnosticLog.Warn($"[Postmortem] {message}"));
        Refresh(Plugin.ClientState.TerritoryType);
    }

    // Newest last.
    public IReadOnlyList<PullReport> Pulls => pulls;
    public LogStatus Status => worker.Status;
    public FileAnalysis? File => worker.File;
    public bool Enabled => Plugin.Config.PostmortemEnabled ?? Status.Folder != null;

    // Call when the zone or a setting changed.
    public void Refresh(uint territory)
    {
        var config = Plugin.Config;
        worker.Update(new(config.PostmortemEnabled, config.PostmortemLogFolder, Analyzer.Follows(territory), SelectedStrategies.Of(Plugin.Game.Catalog.Scenarios, config.ScenarioStrategies)));
    }

    public void Analyse(string path)
    {
        var me = Plugin.ObjectTable.LocalPlayer?.Name.TextValue;
        worker.Analyse(Resolve(path), SelectedStrategies.Of(Plugin.Game.Catalog.Scenarios, Plugin.Config.ScenarioStrategies), name => name == me);
    }

    public void CloseFile() => worker.CloseFile();

    public void Dispose()
    {
        disposed = true;
        Plugin.ChatGui.RemoveChatLinkHandler();
        worker.Dispose();
    }

    private void Add(PullReport report)
    {
        // Settings changed right after a wipe can make the worker read the same pull again.
        if (disposed || report.Start <= lastStart) return;
        lastStart = report.Start;
        pulls.Add(report);
        if (pulls.Count > KeptPulls)
        {
            Plugin.ChatGui.RemoveChatLinkHandler(LinkId(pulls[0]));
            pulls.RemoveAt(0);
        }
        if (Plugin.Config.PostmortemEcho) Echo(report);
        Ended?.Invoke(report);
        if (report.Wiped) Wiped?.Invoke(report);
    }

    private void Echo(PullReport report)
    {
        for (var i = 0; i < report.Chat.Count; i++)
        {
            var message = new SeStringBuilder().AddText($"[FluffySim] {report.Names.Plain(report.Chat[i], Plugin.Config.PostmortemHideNames)}");
            if (i == 0)
                message.AddText(" ").Add(Plugin.ChatGui.AddChatLinkHandler(LinkId(report), (_, _) => LinkClicked?.Invoke(report)))
                    .AddUiForeground("[Details]", LinkColor).Add(RawPayload.LinkTerminator);
            Plugin.ChatGui.Print(new XivChatEntry { Type = XivChatType.Echo, Message = message.Build() });
        }
    }

    // From the pull's own time, so a line left in chat by an earlier load of the plugin can't open another pull.
    private static uint LinkId(PullReport report) => (uint)report.Start.ToUnixTimeSeconds();

    private static string Resolve(string typed)
    {
        var path = typed.Trim().Trim('"');
        // Under Wine a Linux path is only reachable through its drive for the file system root.
        return path.StartsWith('/') && !System.IO.File.Exists(path) ? "Z:" + path : path;
    }
}
