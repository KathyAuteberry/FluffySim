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
    private const uint DirectorStart = 0x40000001, DirectorClear = 0x40000003, DirectorWipe = 0x40000005;
    // Whoever still stood at the wipe is logged dead up to a second after it.
    private const double LastDeathsAfterWipe = 1.25;
    private const int EventObjectType = 7;

    private readonly Dictionary<uint, (string Name, uint Job, string World)> players = [];
    private readonly Dictionary<uint, Npc> npcs = [];
    private readonly HashSet<uint> partyIds = [];
    private readonly Dictionary<uint, uint> signs = [];
    private uint territory;
    private string duty = "";
    private DateTimeOffset entered;
    private bool inInstance;
    // The instance was seen starting, and nothing has been tried in it yet.
    private bool untouched;
    private int count;
    private bool inCombat, awaitCombatEnd;
    private Pull? pull;
    private DateTimeOffset? countdownEnd;
    private uint? puller;
    private readonly Dictionary<(uint Target, uint Status, uint Source), (DateTimeOffset Since, string Name, string SourceName, float Duration, int Stacks)> prepared = [];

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
        if (l.Type == 33)
        {
            inInstance = true;
            // A party can also wipe without ever being in combat.
            if (l.Hex(3) is DirectorStart or DirectorWipe) untouched = l.Hex(3) == DirectorStart && pull == null;
        }
        var ended = pull?.WipeAt is { } wipe && T(l) > wipe + LastDeathsAfterWipe ? Close(l.Time) : null;
        if (ended != null) awaitCombatEnd = inCombat;
        switch (l.Type)
        {
            case 1:
                var closed = ended ?? Close(l.Time);
                inCombat = awaitCombatEnd = false;
                (territory, duty, entered, inInstance, untouched) = (l.Hex(2), l[3], l.Time, false, false);
                npcs.Clear();
                return closed;
            case 3:
                Combatant(l.Hex(2), l[3], l.Hex(4), l[8], l.Int(10), l.Int(9), l.Hex(6), l.Time);
                break;
            case 11:
                partyIds.Clear();
                for (var i = 0; i < l.Int(2); i++) partyIds.Add(l.Hex(3 + i));
                break;
            case 29:
                if (l[2] == "Delete") signs.Remove((uint)l.Int(3));
                else signs[(uint)l.Int(3)] = l.Hex(6);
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
            case 268 when pull == null && l.Hex(5) == 0:
                countdownEnd = l.Time.AddSeconds(l.Int(4));
                puller = null;
                break;
            // Mitigation goes up before the fight begins.
            case 26 when pull == null && Pull.IsPlayer(l.Hex(7)) && Mitigation.Protects(l.Hex(2)):
                prepared[(l.Hex(7), l.Hex(2), l.Hex(5))] = (l.Time, l[3], l[6], l.Float(4) ?? 0, (int)l.Hex(9));
                break;
            case 30 when pull == null:
                prepared.Remove((l.Hex(7), l.Hex(2), l.Hex(5)));
                break;
            case 269:
                countdownEnd = null;
                break;
            case 21 or 22 when pull == null && countdownEnd != null && Pull.IsPlayer(l.Hex(2)) && l.Hex(6) >> 28 == 4:
                puller ??= l.Hex(2);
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
        pull = new() { Index = ++count, Territory = territory, Start = time, Duty = duty, Entered = entered, First = untouched };
        untouched = false;
        if (countdownEnd is { } end && end > time) (pull.CountdownLeft, pull.Puller) = ((end - time).TotalSeconds, puller);
        countdownEnd = null;
        foreach (var ((target, status, source), s) in prepared)
            if (s.Duration > 0 && s.Since.AddSeconds(s.Duration + 1) > time) pull.Statuses.Add(new(status, s.Name, target, source, s.SourceName, (s.Since - time).TotalSeconds, s.Duration, s.Stacks));
        prepared.Clear();
        foreach (var (id, npc) in npcs) pull.Npcs[id] = npc;
        foreach (var (sign, target) in signs) pull.Signs.Add(new(-1, sign, target, true));
    }

    private Pull? Close(DateTimeOffset? time)
    {
        if (pull is not { } done) return null;
        pull = null;
        done.InInstance = inInstance;
        // Simulated pulls take no number, so the real ones keep counting from 1.
        if (!inInstance) count--;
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
            case 29:
                pull.Signs.Add(new(t, (uint)l.Int(3), l.Hex(6), l[2] != "Delete"));
                break;
            case 30:
                EndStatus(l.Hex(7), l.Hex(2), l.Hex(5), t);
                break;
            case 35:
                pull.Tethers.Add(new(t, l.Hex(2), l[3], l.Hex(4), l.Hex(8)));
                break;
            case 37:
                Health(l.Hex(2), t, l, 5, l.Hex(4));
                Shield(l.Hex(2), t, l);
                Track(l.Hex(2), t, l, 11, 14);
                break;
            case 38:
                Health(l.Hex(2), t, l, 5);
                Shield(l.Hex(2), t, l);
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
            // A spawn packet can carry the tether the actor appears with; line 35 then never comes.
            case 272 when l.Hex(4) != 0 && Pull.IsPlayer(l.Hex(3)):
                pull.Tethers.Add(new(t, l.Hex(2), pull.NameOf(l.Hex(2)), l.Hex(3), l.Hex(4)));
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
        if (l[2] == "Remove")
        {
            if (Placed(id) is { } gone) gone.Removed = t;
            return;
        }
        float? x = null, y = null, heading = null;
        string? name = null;
        uint? baseId = null, job = null, state = null, owner = null;
        var type = 0;
        for (var i = 4; i + 1 < l.Count; i += 2)
            switch (l[i])
            {
                case "PosX": x = l.Float(i + 1); break;
                case "PosY": y = l.Float(i + 1); break;
                case "Heading": heading = l.Float(i + 1); break;
                case "Name": name = l[i + 1]; break;
                case "BNpcID": baseId = l.Hex(i + 1); break;
                case "Job": job = l.Hex(i + 1); break;
                case "ModelStatus": state = (uint)l.Int(i + 1); break;
                case "Type": type = l.Int(i + 1); break;
                case "OwnerID": owner = l.Hex(i + 1); break;
            }
        if (l[2] == "Add" && type == EventObjectType && baseId is { } placed && x is { } ox && y is { } oy)
            pull!.Objects.Add(new(t, id, placed, new Vector2(ox, oy) - ArenaCentre, heading ?? 0));
        else if (state is { } s && Placed(id) is { } changed) changed.States.Add((t, s));
        if (name != null && Pull.IsPlayer(id) && job is { } j) players[id] = (name, j, players.TryGetValue(id, out var known) && known.Name == name ? known.World : "");
        if (name != null && !Pull.IsPlayer(id)) pull!.Npcs.TryAdd(id, new(id, name, baseId ?? 0, 0, t, owner ?? 0));
        if (x == null && y == null && heading == null) return;
        // A change line lists only what changed.
        var last = pull!.Tracks.TryGetValue(id, out var track) && track.Count > 0 ? track[^1] : default;
        if (track is not { Count: > 0 } && (x == null || y == null)) return;
        AddPoint(id, t, new(x is { } px ? px - ArenaCentre.X : last.At.X, y is { } py ? py - ArenaCentre.Y : last.At.Y), heading ?? last.Heading);
    }

    private EventObject? Placed(uint id) => pull!.Objects.LastOrDefault(o => o.Id == id && o.Removed == null);

    private void Health(uint id, double t, in LogLine l, int at, uint seq = 0)
    {
        if (!Pull.IsPlayer(id) || l.Int(at + 1) <= 0) return;
        if (!pull!.Health.TryGetValue(id, out var track)) pull.Health[id] = track = [];
        track.Add((t, l.Int(at), l.Int(at + 1), seq));
    }

    private void Shield(uint id, double t, in LogLine l)
    {
        if (!Pull.IsPlayer(id) || l.Int(6) <= 0 || l[9] == "") return;
        if (!pull!.Shields.TryGetValue(id, out var track)) pull.Shields[id] = track = [];
        track.Add((t, l.Int(9), l.Int(6)));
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
