using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem.Log;

namespace AnoMech.Postmortem;

// Splits a log into pulls and fills each one in. Feed returns a pull once it has ended.
public sealed class PullReader(Func<uint, bool> follows)
{
    private static readonly Vector2 ArenaCentre = new(100f, 100f);
    private const uint DirectorClear = 0x40000003, DirectorWipe = 0x40000005;
    // Whoever still stood at the wipe is logged dead up to a second after it.
    private const double LastDeathsAfterWipe = 1.25;

    private readonly Dictionary<uint, (string Name, uint Job, string World)> players = [];
    private readonly Dictionary<uint, Npc> npcs = [];
    private readonly HashSet<uint> partyIds = [];
    private uint territory;
    private int count;
    private bool inCombat, awaitCombatEnd;
    private Pull? pull;

    public Pull? Current => pull;

    public static IEnumerable<Pull> ReadAll(string path, Func<uint, bool> follows)
    {
        var reader = new PullReader(follows);
        foreach (var line in new LogTail(path).Read())
            if (reader.Feed(line) is { } done) yield return done;
        if (reader.Finish() is { } last) yield return last;
    }

    public Pull? Finish() => Close(null);

    public Pull? Feed(in LogLine l)
    {
        // Combat ends about three seconds after the wipe, too long to keep the players waiting for.
        var ended = pull?.WipeAt is { } wipe && T(l) > wipe + LastDeathsAfterWipe ? Close(l.Time) : null;
        if (ended != null) awaitCombatEnd = inCombat;
        switch (l.Type)
        {
            case 1:
                var closed = ended ?? Close(l.Time);
                inCombat = awaitCombatEnd = false;
                territory = l.Hex(2);
                npcs.Clear();
                return closed;
            case 3:
                Combatant(l.Hex(2), l[3], l.Hex(4), l[8], l.Int(10), l.Int(9), l.Hex(6), l.Time);
                break;
            case 11:
                partyIds.Clear();
                for (var i = 0; i < l.Int(2); i++) partyIds.Add(l.Hex(3 + i));
                break;
            // 260|time|in ACT combat|in game combat|... The game's own flag drops at the wipe, about three
            // seconds before ACT's, and the last deaths are logged in between. ACT's flag alone also drops
            // when nobody can be hit for a while, as in a phase transition.
            case 260 when follows(territory):
                inCombat = l.Int(3) == 1;
                awaitCombatEnd &= inCombat;
                // What is left of a wiped pull must not open another.
                if (inCombat && pull == null) { if (!awaitCombatEnd) Open(l.Time); }
                else if (l.Int(2) == 0 && !inCombat) return ended ?? Close(l.Time);
                break;
            case 33 when pull != null:
                if (l.Hex(3) == DirectorClear) pull.Outcome = Outcome.Clear;
                if (l.Hex(3) == DirectorWipe) { pull.Outcome = Outcome.Wipe; pull.WipeAt = T(l); }
                break;
        }
        if (pull != null) Collect(l);
        return ended;
    }

    private void Combatant(uint id, string name, uint job, string world, int baseId, int nameId, uint owner, DateTimeOffset time)
    {
        if (Pull.IsPlayer(id)) players[id] = (name, job, world);
        else npcs[id] = new(id, name, (uint)baseId, (uint)nameId, pull == null ? 0 : (time - pull.Start).TotalSeconds, owner);
        if (pull != null && npcs.TryGetValue(id, out var npc)) pull.Npcs[id] = npc;
    }

    private void Open(DateTimeOffset time)
    {
        pull = new() { Index = ++count, Territory = territory, Start = time };
        foreach (var (id, npc) in npcs) pull.Npcs[id] = npc;
    }

    private Pull? Close(DateTimeOffset? time)
    {
        if (pull is not { } done) return null;
        pull = null;
        if (time is { } end) done.Length = (end - done.Start).TotalSeconds;
        foreach (var track in done.Tracks.Values) track.Sort((a, b) => a.T.CompareTo(b.T));
        return done;
    }

    private double T(in LogLine l) => (l.Time - pull!.Start).TotalSeconds;

    private void Collect(in LogLine l)
    {
        var t = T(l);
        pull!.Length = t;
        switch (l.Type)
        {
            case 20:
                pull.Casts.Add(new(t, l.Hex(2), l[3], l.Hex(4), l[5], l.Hex(6), l.Float(8) ?? 0, Local(l, 9), l.Float(12) ?? 0));
                Track(l.Hex(2), t, l, 9, 12);
                break;
            case 21 or 22:
                Ability(l, t);
                break;
            case 24:
                if (l[4] == "DoT" && Pull.IsPlayer(l.Hex(2))) pull.Ticks.Add(new(t, l.Hex(2), l.Hex(17), l[18], (int)l.Hex(6), l.Int(7), l.Int(8)));
                Health(l.Hex(2), t, l, 7);
                Track(l.Hex(2), t, l, 13, 16);
                break;
            case 25:
                pull.Deaths.Add(new(t, l.Hex(2), l.Hex(4), l[5]));
                break;
            case 26:
                EndStatus(l.Hex(7), l.Hex(2), l.Hex(5), t);
                pull.Statuses.Add(new(l.Hex(2), l[3], l.Hex(7), l.Hex(5), l[6], t, l.Float(4) ?? 0, (int)l.Hex(9)));
                break;
            case 27:
                pull.Markers.Add(new(t, l.Hex(2), l.Hex(6)));
                break;
            case 30:
                EndStatus(l.Hex(7), l.Hex(2), l.Hex(5), t);
                break;
            case 35:
                pull.Tethers.Add(new(t, l.Hex(2), l[3], l.Hex(4), l.Hex(8)));
                break;
            case 37:
                Health(l.Hex(2), t, l, 5, l.Hex(4));
                Track(l.Hex(2), t, l, 11, 14);
                break;
            case 38:
                Health(l.Hex(2), t, l, 5);
                Track(l.Hex(2), t, l, 11, 14);
                break;
            case 39:
                Health(l.Hex(2), t, l, 4);
                Track(l.Hex(2), t, l, 10, 13);
                break;
            case 257:
                pull.MapEffects.Add(new(t, l.Hex(4), l.Hex(3)));
                break;
            case 261:
                CombatantChange(l, t);
                break;
            case 270 or 271:
                Track(l.Hex(2), t, l, 6, 3);
                break;
        }
    }

    private void EndStatus(uint member, uint status, uint source, double t)
    {
        foreach (var span in pull!.Statuses)
            if (span.Lost == null && span.Target == member && span.Status == status && span.Source == source) span.Lost = t;
    }

    private void Ability(in LogLine l, double t)
    {
        uint source = l.Hex(2), target = l.Hex(6);
        Join(source);
        Join(target);
        var (kind, damage) = Effect(l);
        pull!.Hits.Add(new(t, l.Hex(44), source, l[3], l.Hex(4), l[5], target, l.Int(45), l.Int(46), kind, damage,
            l.Int(24), l.Int(25), Local(l, 30), Local(l, 40), l.Float(43) ?? 0));
        Health(target, t, l, 24);
        Track(target, t, l, 30, 33);
        Track(source, t, l, 40, 43);
    }

    // The party list line (11) only appears when the party changes, which may be before the log's start.
    private void Join(uint id)
    {
        if (!Pull.IsPlayer(id) || pull!.Party.Count >= 8 || pull.Get(id) != null || !players.TryGetValue(id, out var player)) return;
        if (partyIds.Count > 0 && !partyIds.Contains(id)) return;
        pull.Party.Add(new() { Id = id, Name = player.Name, World = player.World, Job = player.Job });
    }

    private static (HitKind, int) Effect(in LogLine l)
    {
        for (var i = 8; i < 24; i += 2)
        {
            var flags = l.Hex(i);
            var kind = (flags & 0xFF) switch
            {
                1 => HitKind.Miss, 3 => HitKind.Damage, 4 => HitKind.Heal, 5 => HitKind.Blocked, 6 => HitKind.Parried, 7 => HitKind.Invulnerable, _ => HitKind.None,
            };
            if (kind != HitKind.None) return (kind, Amount(l.Hex(i + 1)));
        }
        return (HitKind.None, 0);
    }

    // The value is the high word; past 65535 the low word's flag bit says its low byte extends it.
    private static int Amount(uint raw) => (raw & 0x4000) != 0 ? (int)((raw >> 16) | ((raw & 0xFF) << 16)) : (int)(raw >> 16);

    private void CombatantChange(in LogLine l, double t)
    {
        var id = l.Hex(3);
        float? x = null, y = null, heading = null;
        string? name = null;
        uint? baseId = null, job = null, owner = null;
        for (var i = 4; i + 1 < l.Count; i += 2)
            switch (l[i])
            {
                case "PosX": x = l.Float(i + 1); break;
                case "PosY": y = l.Float(i + 1); break;
                case "Heading": heading = l.Float(i + 1); break;
                case "Name": name = l[i + 1]; break;
                case "BNpcID": baseId = l.Hex(i + 1); break;
                case "Job": job = l.Hex(i + 1); break;
                case "OwnerID": owner = l.Hex(i + 1); break;
            }
        if (name != null && Pull.IsPlayer(id) && job is { } j) players[id] = (name, j, players.TryGetValue(id, out var known) && known.Name == name ? known.World : "");
        if (name != null && !Pull.IsPlayer(id)) pull!.Npcs.TryAdd(id, new(id, name, baseId ?? 0, 0, t, owner ?? 0));
        if (x == null && y == null && heading == null) return;
        // A change line lists only what changed.
        var last = pull!.Tracks.TryGetValue(id, out var track) && track.Count > 0 ? track[^1] : default;
        if (track is not { Count: > 0 } && (x == null || y == null)) return;
        AddPoint(id, t, new(x is { } px ? px - ArenaCentre.X : last.At.X, y is { } py ? py - ArenaCentre.Y : last.At.Y), heading ?? last.Heading);
    }

    private void Health(uint id, double t, in LogLine l, int at, uint seq = 0)
    {
        if (!Pull.IsPlayer(id) || l.Int(at + 1) <= 0) return;
        if (!pull!.Health.TryGetValue(id, out var track)) pull.Health[id] = track = [];
        track.Add((t, l.Int(at), l.Int(at + 1), seq));
    }

    private static Vector2? Local(in LogLine l, int i) => l.Float(i) is { } x && l.Float(i + 1) is { } y ? new Vector2(x, y) - ArenaCentre : null;

    private void Track(uint id, double t, in LogLine l, int at, int heading)
    {
        if (Local(l, at) is { } p) AddPoint(id, t, p, l.Float(heading) ?? 0);
    }

    private void AddPoint(uint id, double t, Vector2 at, float heading)
    {
        if (!pull!.Tracks.TryGetValue(id, out var track)) pull.Tracks[id] = track = [];
        track.Add((t, at, heading));
    }
}
