using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Postmortem.Live;

// The strategy and role the review goes by. Changed on the framework thread; At may be asked from
// any thread and answers with what held when that pull began, so a change never touches earlier pulls.
public sealed class ReviewSettings
{
    private sealed record Entry(DateTimeOffset From, ImmutableDictionary<uint, string> Chosen, ImmutableDictionary<uint, string> Picked, TrineVersion? Trine, PartyRole? Role);

    private const int Kept = 500;

    private readonly Configuration config;
    private readonly Func<uint, string?> lastPicked;
    private readonly Action save;
    private readonly Func<DateTimeOffset> now;
    private volatile ImmutableList<Entry> history = [];

    public ReviewSettings(Configuration config, Func<uint, string?> lastPicked, Action save, Func<DateTimeOffset>? now = null)
    {
        (this.config, this.lastPicked, this.save, this.now) = (config, lastPicked, save, now ?? (() => DateTimeOffset.Now));
        Refresh();
    }

    // Called out in the current party's chat. It ends with that party, unlike the role picked by hand.
    public PartyRole? PartyRole { get; private set; }
    public PartyRole? Role => PartyRole ?? (config.PostmortemRole is { } role && Enum.IsDefined(role) ? role : null);

    public string? Saved(uint territory)
        => config.PostmortemStrategies.TryGetValue(territory, out var group) && ReviewDuties.Strategy(territory, group) != null ? group : null;

    // Only a hint: what the player practised says little about the party they are in now.
    public string? LastPicked(uint territory) => ReviewDuties.Strategy(territory, lastPicked(territory))?.Group;

    // Belongs to Yan's strategy and means nothing beside another one.
    public TrineVersion? Trine => Saved(ReviewDuties.DancingMad) is null or "Mana" ? config.PostmortemTrine : null;

    public void PickTrine(TrineVersion? version) => SetTrine(version, false);

    // Null when the party's description doesn't say, or the party is over. That undoes an earlier
    // detection, never the player's own choice.
    public void DetectTrine(TrineVersion? version)
    {
        if (version == null ? config.PostmortemTrineDetected : config.PostmortemTrine != version) SetTrine(version, version != null);
    }

    private void SetTrine(TrineVersion? version, bool detected)
    {
        (config.PostmortemTrine, config.PostmortemTrineDetected) = (version, detected);
        save();
        Refresh();
    }

    // Null leaves it to the pull. False when nothing changed.
    public bool SetStrategy(uint territory, string? group)
    {
        if (Saved(territory) == group || group != null && ReviewDuties.Strategy(territory, group) == null) return false;
        if (group == null) config.PostmortemStrategies.Remove(territory);
        else config.PostmortemStrategies[territory] = group;
        save();
        Refresh();
        return true;
    }

    public void PickRole(PartyRole? role)
    {
        PartyRole = null;
        config.PostmortemRole = role;
        save();
        Refresh();
    }

    // False when the review went by that role already.
    public bool CallRole(PartyRole role)
    {
        var before = Role;
        PartyRole = role;
        Refresh();
        return Role != before;
    }

    // True when the review goes by a different role from now on.
    public bool EndParty()
    {
        var before = Role;
        PartyRole = null;
        Refresh();
        return Role != before;
    }

    // Also needed after a strategy was picked in the simulator.
    public void Refresh()
    {
        var (chosen, picked) = (Each(Saved), Each(LastPicked));
        if (history.Count > 0 && history[^1] is var last && last.Role == Role && last.Trine == Trine && Same(last.Chosen, chosen) && Same(last.Picked, picked)) return;
        var next = history.Add(new(now(), chosen, picked, Trine, Role));
        history = next.Count > Kept ? next.RemoveAt(0) : next;
    }

    private static ImmutableDictionary<uint, string> Each(Func<uint, string?> group)
        => ReviewDuties.All.Select(d => (d.Territory, Group: group(d.Territory))).Where(s => s.Group != null).ToImmutableDictionary(s => s.Territory, s => s.Group!);

    private static bool Same(ImmutableDictionary<uint, string> a, ImmutableDictionary<uint, string> b) => a.Count == b.Count && !a.Except(b).Any();

    // A pull from before this session gets today's strategy, the best guess there is, and no role.
    public PartySetup At(uint territory, DateTimeOffset start)
    {
        var known = history;
        var entry = known.FindLast(e => e.From <= start);
        var played = entry ?? known[^1];
        return new(played.Chosen.GetValueOrDefault(territory), entry?.Role, territory == ReviewDuties.DancingMad ? played.Trine : null, played.Picked.GetValueOrDefault(territory));
    }
}
