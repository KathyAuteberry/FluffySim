using System;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Native.Implementations;
using AnoMech.Core.Native.Interfaces;
using Dalamud.Game.Chat;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;

namespace AnoMech.Postmortem.Live;

// Watches for the player joining a party through Party Finder, and from then until they leave it reads
// their own party chat for a role. Nothing read here is stored, logged or passed on; only what it means is.
internal sealed class SetupDetector : IDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(0.25);

    private readonly ReviewSettings settings;
    private readonly Func<bool> enabled;
    private readonly Action<string> say;
    private PartyJoin join = new();
    private DateTimeOffset next;
    private bool listening, failed, heard;

    public SetupDetector(ReviewSettings settings, Func<bool> enabled, Action<string> say)
    {
        (this.settings, this.enabled, this.say) = (settings, enabled, say);
        Plugin.Framework.Update += OnUpdate;
    }

    public void Dispose()
    {
        Plugin.Framework.Update -= OnUpdate;
        Listen(false);
    }

    private void OnUpdate(IFramework framework)
    {
        var now = DateTimeOffset.Now;
        if (now < next || failed) return;
        next = now + Interval;
        try { Look(now); }
        catch (Exception e)
        {
            failed = true;
            Listen(false);
            // The type alone: a message could quote what was being read.
            DiagnosticLog.Warn($"[Postmortem] Watching Party Finder stopped: {e.GetType().Name}");
        }
    }

    private void Look(DateTimeOffset now)
    {
        // Between zones and in a simulated arena the party list doesn't show the real party.
        if (!Plugin.PlayerState.IsLoaded || Natives.Zone.IsActive || Plugin.Condition[ConditionFlag.BetweenAreas] || Plugin.Condition[ConditionFlag.BetweenAreas51]
            || Plugin.Condition[ConditionFlag.DutyRecorderPlayback]) return;
        if (!enabled())
        {
            // Also true for a moment after loading, before the log folder is found.
            if (join.Joined != null) Left();
            join = new();
            Listen(false);
            return;
        }
        var shown = PartyFinderParty.Listing() is { } l && Territory(l.Duty) is var territory && ReviewDuties.Of(territory) != null
            ? new Listing(l.Id, l.Leader, territory, l.Description) : null;
        switch (join.Observe(now, Plugin.PlayerState.ContentId, PartyFinderParty.Members(), shown))
        {
            case PartyChange.Joined:
                Listen(true);
                heard = false;
                Log($"Joined the party of the listing last on screen, duty {join.Joined!.Territory}. Reading own party chat for a role.");
                say(SetupChanges.Joined(settings, join.Joined));
                break;
            case PartyChange.Left:
                Listen(false);
                Log(join.InParty
                    ? $"A new party formed, {(join.Waiting ? "waiting for the listing's recruiter to appear in it" : "not matched: no listing for a supported duty was on screen in the last minute")}."
                    : "The party is over.");
                Left();
                break;
            case PartyChange.NotTheListings:
                Log("New party not matched: the recruiter of the listing last on screen is not in it.");
                break;
        }
    }

    private void Left()
    {
        if (SetupChanges.Left(settings) is { } line) say(line);
    }

    // Decisions only: never a name, a message or a description.
    private static void Log(string decision) => DiagnosticLog.Info($"[Postmortem] {decision}");

    private void Listen(bool on)
    {
        if (listening == on) return;
        listening = on;
        if (on) Plugin.ChatGui.ChatMessage += OnChat;
        else Plugin.ChatGui.ChatMessage -= OnChat;
    }

    private void OnChat(IHandleableChatMessage message)
    {
        if (message.LogKind is not (XivChatType.Party or XivChatType.CrossParty) || Natives.Zone.IsActive || !IsMine(message)) return;
        if (!heard) Log("Own party chat recognised.");
        heard = true;
        if (RoleCall.Read(message.Message.TextValue) is not { } role) return;
        Log($"Role read from own party chat: {RoleCall.Label(role)}.");
        say(SetupChanges.Called(settings, role, Plugin.ObjectTable.LocalPlayer?.ClassJob.RowId ?? 0));
    }

    // Other people's names carry a link with their world; the player's own is plain text.
    private static bool IsMine(IChatMessage message)
    {
        var me = Plugin.PlayerState;
        if (message.Sender.Payloads.OfType<PlayerPayload>().FirstOrDefault() is { } link)
            return link.PlayerName == me.CharacterName && link.World.RowId == me.HomeWorld.RowId;
        return message.SourceKind == XivChatRelationKind.LocalPlayer || RoleCall.IsOwnName(message.Sender.TextValue, me.CharacterName);
    }

    private static uint Territory(uint duty) => Plugin.DataManager.GetExcelSheet<ContentFinderCondition>()?.GetRowOrDefault(duty)?.TerritoryType.RowId ?? 0;
}
