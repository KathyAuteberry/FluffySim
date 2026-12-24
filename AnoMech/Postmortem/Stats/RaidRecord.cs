using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AnoMech.Core;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Postmortem.Live;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.DutyState;
using Dalamud.Game.Text;
using Lumina.Excel.Sheets;

namespace AnoMech.Postmortem.Stats;

// Ties the record to the game: takes each finished pull and adds who the client says was in it.
// Everything here runs on the framework thread, and nothing leaves this computer.
internal sealed class RaidRecord : IDisposable
{
    private static readonly string Version = typeof(RaidRecord).Assembly.GetName().Version?.ToString() ?? "";

    private readonly PostmortemService review;
    // Kept through the duty: somebody may leave before the last pull has been read from the log.
    private readonly Dictionary<uint, Identity> roster = [];
    private uint territory;

    public RaidRecord(PostmortemService review)
    {
        this.review = review;
        Store = new(Path.Combine(Plugin.PluginInterface.ConfigDirectory.FullName, "raid-record.json"), Warn);
        Import = new(Store, Version, Warn);
        review.Ended += OnEnded;
        Plugin.DutyState.DutyStarted += OnDuty;
        Plugin.DutyState.DutyWiped += OnDuty;
        Plugin.DutyState.DutyCompleted += OnDuty;
    }

    public RecordStore Store { get; }
    public LogImport Import { get; }

    public void Dispose()
    {
        review.Ended -= OnEnded;
        Plugin.DutyState.DutyStarted -= OnDuty;
        Plugin.DutyState.DutyWiped -= OnDuty;
        Plugin.DutyState.DutyCompleted -= OnDuty;
        Import.Dispose();
        Store.Dispose();
    }

    public void ReadOlderLogs()
    {
        if (review.Status.Folder is not { } folder || Me() is not { } me) return;
        Store.Change(b => { b.IAm(me); });
        Import.Start(folder, SelectedStrategies.Of(Plugin.Game.Catalog.Scenarios, Plugin.Config.ScenarioStrategies));
    }

    public bool CanReadOlderLogs => review.Status.Folder != null && Me() != null && !Import.Running;

    // Whether reading older logs could still bring back a pull's details. A log is named after the day it was begun.
    public bool HasLogOf(DateTimeOffset start)
    {
        if (review.Status.Folder is not { } folder) return false;
        try { return LogFolder.Logs(folder).Any(p => Path.GetFileNameWithoutExtension(p) is var n && new[] { 0, -1 }.Any(d => n.EndsWith(start.LocalDateTime.AddDays(d).ToString("_yyyyMMdd", CultureInfo.InvariantCulture), StringComparison.Ordinal))); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    // Waits for a running import to stop, or the pull it is on would come right back.
    public void ForgetEveryone()
    {
        Import.Cancel();
        Import.Completion.ContinueWith(_ => Store.Change(b => b.ForgetEveryone()), TaskScheduler.Default);
    }

    // "Name@World" as the import listed it.
    public void ThatIsMe(string character)
    {
        var at = character.LastIndexOf('@');
        if (at > 0) Store.Change(b => { b.IAm(new(0, character[..at], character[(at + 1)..])); });
    }

    public void Print(string typed)
    {
        Store.Ask(b => Answer(b, typed)).ContinueWith(answer => Plugin.Framework.RunOnFrameworkThread(() =>
        {
            foreach (var line in answer.Result) Plugin.ChatGui.Print(new XivChatEntry { Type = XivChatType.Echo, Message = $"[FluffySim] {line}" });
        }), TaskContinuationOptions.OnlyOnRanToCompletion);
    }

    public static string Duty(uint territory)
        => Plugin.DataManager.GetExcelSheet<TerritoryType>()?.GetRowOrDefault(territory)?.ContentFinderCondition.ValueNullable?.Name.ExtractText() is { Length: > 0 } name
            ? char.ToUpperInvariant(name[0]) + name[1..] : $"Duty {territory}";

    internal static List<string> Answer(RecordBook book, string typed) => Answer(book, typed, Duty);

    internal static List<string> Answer(RecordBook book, string typed, Func<uint, string> duty)
    {
        var found = book.Find(typed);
        if (found.Count == 0) return [$"No record of {typed.Trim()}. Only people you were in a pull with are kept, under their current name."];
        if (found.Count > 1) return [$"More than one on record: {string.Join(", ", found.Select(p => p.FullName).Order(StringComparer.Ordinal))}."];
        return RecordText.Lines(PersonStats.Of(book, found[0]), duty).ToList();
    }

    private void OnEnded(PullReport report)
    {
        // A simulated arena and a played-back recording show the duty without the people being there.
        if (!Plugin.Config.RaidRecordEnabled || Natives.Zone.IsActive || Plugin.Condition[ConditionFlag.DutyRecorderPlayback] || PullFacts.Of(report) is not { } facts) return;
        See();
        var live = new Dictionary<uint, Identity>(roster);
        Store.Change(b => { b.Take(facts, Version, live); });
    }

    private void OnDuty(IDutyStateEventArgs args)
    {
        if (args.TerritoryType.RowId != territory)
        {
            roster.Clear();
            territory = args.TerritoryType.RowId;
        }
        if (Plugin.Config.RaidRecordEnabled) See();
    }

    private void See()
    {
        foreach (var member in Plugin.PartyList)
            if (member.ContentId != 0 && member.EntityId is not (0 or 0xE0000000) && member.World.ValueNullable is { } world)
                roster[member.EntityId] = new(member.ContentId, member.Name.TextValue, world.Name.ExtractText());
        if (Me() is { } me) roster[Plugin.PlayerState.EntityId] = me;
    }

    private static Identity? Me()
        => Plugin.PlayerState.IsLoaded && Plugin.PlayerState.HomeWorld.ValueNullable is { } world
            ? new(Plugin.PlayerState.ContentId, Plugin.PlayerState.CharacterName, world.Name.ExtractText()) : null;

    private static void Warn(string message) => DiagnosticLog.Warn($"[RaidRecord] {message}");
}
