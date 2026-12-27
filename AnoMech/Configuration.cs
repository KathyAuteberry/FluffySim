using Dalamud.Configuration;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using AnoMech.Multiplayer;
using AnoMech.Network;
using Newtonsoft.Json;

namespace AnoMech;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 0;

    
    public bool OpenSimMenuOnInn { get; set; } = true;
    public bool OpenSimMenuOnSupportedInstanceSolo { get; set; } = false;
    public bool EnableEventLogging { get; set; } = false;
    public bool SuppressBgm { get; set; }
    public bool LearnPauseOnNewDebuffs { get; set; } = true;
    public bool LearnSlowMotion { get; set; } = false;
    public bool EnableMechanicResultMarks { get; set; } = false;
    public Core.Game.Ai.BotDifficulty BotDifficulty { get; set; }
    public bool ShowSimulatedParty { get; set; } = true;
    public bool PracticeGodMode { get; set; }
    private int simulatedPingRttMs;
    public int SimulatedPingRttMs
    {
        get => simulatedPingRttMs;
        set => simulatedPingRttMs = Math.Clamp(value, 0, 300);
    }
    public bool AutoCollapseWhileRunning { get; set; } = false;
    public Dictionary<string, string> ScenarioStrategies { get; set; } = new();
    public bool AutoDisableAutoRestart { get; set; } = true;

    // The wipe review and raid record (Windows/WipeReviewFeature.cs). The file says nothing about them
    // unless something was changed from its default.
    // The saved name is older than the review being locked too; changing it would lock people out.
    [JsonProperty("RaidRecordUnlocked", DefaultValueHandling = DefaultValueHandling.Ignore)] public bool WipeReviewUnlocked { get; set; }
    // Null until the player decides: then it is on if a log folder exists.
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public bool? PostmortemEnabled { get; set; }
    // Empty finds IINACT's folder by itself.
    [DefaultValue(""), JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public string PostmortemLogFolder { get; set; } = "";
    [DefaultValue(true), JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public bool PostmortemEcho { get; set; } = true;
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public bool PostmortemAutoOpen { get; set; }
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public bool PostmortemHideNames { get; set; }
    // The IScenarioAi.Group the party plays, by territory; one left out is told from the pull.
    public Dictionary<uint, string> PostmortemStrategies { get; set; } = new();
    public bool ShouldSerializePostmortemStrategies() => PostmortemStrategies.Count > 0;
    // Null when it isn't known which one the party plays.
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public Postmortem.TrineVersion? PostmortemTrine { get; set; }
    // Read from a party's description rather than chosen by hand, so it ends with that party.
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public bool PostmortemTrineDetected { get; set; }
    // Null lets the log tell the role.
    [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public Core.Game.Party.PartyRole? PostmortemRole { get; set; }
    // The local record of who was in which pull, and showing it beside an opened Party Finder listing.
    [DefaultValue(true), JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public bool RaidRecordEnabled { get; set; } = true;
    [DefaultValue(true), JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public bool RaidRecordInPartyFinder { get; set; } = true;

    public string LastSelectedScenario { get; set; } = "";

    // The player's own multiplayer server (see AnoMech.Relay.Host/README.md), used instead of
    // DefaultRelay while UseCustomRelay is on. Kept while the default is picked, so switching
    // back doesn't mean typing it again.
    public string RelayServerUrl { get; set; } = "";
    public bool UseCustomRelay { get; set; }
    public bool OpenChatInSession { get; set; } = true;

    public string ActiveRelayUrl() => UseCustomRelay ? RelayServerUrl.Trim() : DefaultRelay.Url;

    // The servers the active one is grouped with (RelayGroups), as its /info last listed them, so
    // the others stay reachable while it's down. RelayGroupOrigin: the server that listed them.
    public string RelayGroupJson { get; set; } = "";
    public string RelayGroupOrigin { get; set; } = "";

    // Where to host when the active server is in a group, by address; empty for the closest.
    public string HostRelayUrl { get; set; } = "";

    // Optional shared secret some relays require to connect. Bound to the relay it was entered
    // for (RelayTokenOrigin) and only ever sent there, so pointing the plugin at another relay
    // can't hand it over; never logged.
    public string RelayAccessToken { get; set; } = "";
    public string RelayTokenOrigin { get; set; } = "";

    public int EmbeddedRelayPort { get; set; } = 7890;

    public string TokenForRelay(string url)
    {
        // A password saved before it was tied to a relay belongs to the one saved alongside it.
        if (RelayTokenOrigin.Length == 0 && RelayAccessToken.Length != 0) RelayTokenOrigin = OriginOf(RelayServerUrl);
        var origin = OriginOf(url);
        return origin.Length != 0 && origin == RelayTokenOrigin ? RelayAccessToken : "";
    }

    public static string OriginOf(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return "";
        try { return RelayWire.Origin(url); }
        catch (Exception) { return ""; }
    }

    // Stable per-install multiplayer identity. Each relay gets a credential derived from it
    // (RelayWire.RelayCredential); the relay turns that into the public id it stamps on
    // everything we send, so nobody else can act as us. Reused across Host/Join so a peer who
    // drops and rejoins the same session is the same player and keeps their role.
    public string PeerSecret { get; set; } = "";

    public string EnsurePeerSecret()
    {
        if (RelayWire.IsValidSecret(PeerSecret)) return PeerSecret;
        PeerSecret = RelayWire.NewSecret();
        Save();
        return PeerSecret;
    }
    // Resolve the player's own actions client-side, since the sim firewall blocks
    // the server responses that normally grant them. JobActions.AlwaysResolved (Sprint,
    // knockback immunity) are always resolved; this gates everything else.
    public bool EnableUserActions { get; set; } = true;

    // Seconds before a player cast finishes during which it can no longer be
    // interrupted by move/jump/cancel — the slidecast window the server's
    // ActionEffect ack opens (measured ~0.5s from replay data). Gated by
    // EnableUserActions.
    public float CastInterruptThreshold { get; set; } = 0.5f;

    // Survivable hits kill a human player whose mitigation is below the hit's threshold; off, they always survive. Gated by EnableUserActions.
    public bool EnableTankMitigation { get; set; } = true;

    // Firewall opcode config — updated automatically by OpcodeUpdater on game version change.
    public uint[] ZoneDownOpcodes { get; set; } = [];
    public string ZoneFirewallGameVersion { get; set; } = "";

    // Safe mode (incoming packet firewall):
    //   true  — only ZoneDownOpcodes pass; cuts you off from server traffic
    //           (no party join/leave updates, no ready checks, no duty pops).
    //   false — all incoming packets pass to the engine. You'll see popups
    //           and party updates, but it's easier to break the sim zone.
    // The send-side firewall stays on either way: nothing the client does in
    // the sim zone leaks back to the server.
    public bool SafeMode { get; set; } = true;

    // The below exists just to make saving less cumbersome
    public int DsrWrathAssignment { get; set; }
    public bool? DsrDeathDoom { get; set; }

    public void Save()
    {
        Plugin.PluginInterface.SavePluginConfig(this);
    }
}
