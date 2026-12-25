using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Postmortem;

// Times (T) are seconds from combat start. Positions are relative to the arena centre, in the same
// local XZ the scenarios use: +X east, +Y south. Headings are radians, 0 = south, π = north.

public sealed record Cast(double T, uint Source, string SourceName, uint Action, string Name, uint Target, float Duration, Vector2? At, float Heading);

// One target of one resolved action. Hits that share Seq came from the same resolve.
// T is when the client heard of the action; its damage and statuses land up to about a second later.
public sealed record Hit(double T, uint Seq, uint Source, string SourceName, uint Action, string Name, uint Target,
    int TargetIndex, int TargetCount, HitKind Kind, int Damage, int HpBefore, int MaxHp, Vector2? TargetAt, Vector2? SourceAt, float SourceHeading);

public enum HitKind { None, Damage, Blocked, Parried, Miss, Invulnerable, Heal }

// Lost is null while the status is still on at the end of the pull.
public sealed record StatusSpan(uint Status, string Name, uint Target, uint Source, string SourceName, double Gained, float Duration, int Stacks)
{
    public double? Lost { get; internal set; }
    public bool ActiveAt(double t) => t >= Gained && (Lost is not { } lost || t < lost);
}

public sealed record Tether(double T, uint Source, string SourceName, uint Target, uint Id);
// A party sign (Attack 1, Bind 1, …) put on or taken off a player. Id counts as the game's Sign enum does, from 0.
public sealed record PartySign(double T, uint Id, uint Target, bool On);
public sealed record DotTick(double T, uint Target, uint Source, string SourceName, int Damage, int HpBefore, int MaxHp);
public sealed record HeadMarker(double T, uint Target, uint Id);
public sealed record MapEffect(double T, uint Location, uint Flags);
public sealed record Death(double T, uint Victim, uint Killer, string KillerName);
public sealed record Npc(uint Id, string Name, uint BaseId, uint NameId, double FirstSeen, uint Owner = 0);

// A placed object such as an arrow, tower or puddle. States are its animation states with the time each
// began; an id can be reused once the first object is gone.
public sealed record EventObject(double T, uint Id, uint BaseId, Vector2 At, float Heading)
{
    public double? Removed { get; internal set; }
    public List<(double T, uint State)> States { get; } = [];
}

// Age is how far T is from the nearest logged position; past about a second the spot is a guess.
public readonly record struct Sample(Vector2 At, float Heading, double Age);

public sealed class Member
{
    public required uint Id { get; init; }
    public required string Name { get; init; }
    // The home world; empty when the log didn't say.
    public string World { get; init; } = "";
    public uint Job { get; internal set; }
    // Null until a seat resolver can tell; the two tanks and the two melees need the fight to show who is who.
    public PartyRole? Role { get; set; }

    public bool IsTank => Job is 1 or 3 or 19 or 21 or 32 or 37;
    public bool IsHealer => Job is 6 or 24 or 28 or 33 or 40;
    public bool IsSupport => IsTank || IsHealer;
    public bool IsMelee => Job is 2 or 4 or 20 or 22 or 29 or 30 or 34 or 39 or 41;
    public bool IsPhysRanged => Job is 5 or 23 or 31 or 38;
    public bool IsCaster => Job is 7 or 25 or 26 or 27 or 35 or 42;
}

public enum Outcome { Wipe, Clear, Left }

public sealed class Pull
{
    public required int Index { get; init; }
    public required uint Territory { get; init; }
    public required DateTimeOffset Start { get; init; }
    // The duty as the log names it, and when the player went in; every visit is an instance of its own.
    public string Duty { get; init; } = "";
    public DateTimeOffset Entered { get; init; }
    // The server ran this duty. A simulated arena and a played-back recording log the same zone, but
    // none of the messages an instance sends.
    public bool InInstance { get; internal set; }
    // Known to be the first of its instance. False also when the log doesn't show the instance starting.
    public bool First { get; init; }
    public double Length { get; internal set; }
    public Outcome Outcome { get; internal set; } = Outcome.Left;
    public double? WipeAt { get; internal set; }

    public List<Member> Party { get; } = [];
    public Dictionary<uint, Npc> Npcs { get; } = [];
    public List<Cast> Casts { get; } = [];
    public List<Hit> Hits { get; } = [];
    public List<StatusSpan> Statuses { get; } = [];
    public List<Tether> Tethers { get; } = [];
    public List<HeadMarker> Markers { get; } = [];
    // Signs already up when the pull began carry a T below zero.
    public List<PartySign> Signs { get; } = [];
    public List<MapEffect> MapEffects { get; } = [];
    public List<Death> Deaths { get; } = [];
    public List<EventObject> Objects { get; } = [];
    public List<DotTick> Ticks { get; } = [];
    // Seq is set when the sample is the game applying that action, and 0 otherwise.
    public Dictionary<uint, List<(double T, int Hp, int MaxHp, uint Seq)>> Health { get; } = [];
    // Shields as the game shows them, in percent of max HP.
    public Dictionary<uint, List<(double T, int Percent, int MaxHp)>> Shields { get; } = [];
    // Seconds the countdown still had to run when combat began; null without one.
    public double? CountdownLeft { get; internal set; }
    // Who attacked first during that countdown.
    public uint? Puller { get; internal set; }
    internal Dictionary<uint, List<(double T, Vector2 At, float Heading)>> Tracks { get; } = [];

    // Judges this pull as if a party had recovered the moment everybody was up.
    internal bool RecoversAtOnce { get; set; }

    public Member? Get(uint id) => Party.FirstOrDefault(m => m.Id == id);
    public Member? Get(PartyRole role) => Party.FirstOrDefault(m => m.Role == role);
    public string NameOf(uint id) => Get(id)?.Name ?? (Npcs.TryGetValue(id, out var npc) ? npc.Name : id.ToString("X8"));
    // Pets and player-owned effects are logged as enemies are, apart from their owner.
    public bool IsEnemy(uint id) => id is not (0 or 0xE0000000) && !IsPlayer(id) && !(Npcs.TryGetValue(id, out var npc) && IsPlayer(npc.Owner));
    public static bool IsPlayer(uint id) => id >> 28 == 1;

    public IEnumerable<Hit> HitsOf(uint action, double from = double.MinValue, double to = double.MaxValue)
        => Hits.Where(h => h.Action == action && h.T >= from && h.T <= to);

    // One group per resolve, so a group's count is how many targets that single AoE hit.
    public IEnumerable<IGrouping<(uint Seq, uint Source), Hit>> Resolves(uint action, double from = double.MinValue, double to = double.MaxValue)
        => HitsOf(action, from, to).GroupBy(h => (h.Seq, h.Source));

    public IEnumerable<StatusSpan> StatusesOf(uint member, uint status) => Statuses.Where(s => s.Target == member && s.Status == status);
    public bool Has(uint member, uint status, double t) => StatusesOf(member, status).Any(s => s.ActiveAt(t));

    // A sign sits on one player at a time, and a player wears one sign at a time.
    public uint? SignHolder(uint sign, double t)
    {
        if (Signs.LastOrDefault(s => s.Id == sign && s.T <= t) is not { On: true } last) return null;
        return Signs.Any(s => s.On && s.Target == last.Target && s.Id != sign && s.T > last.T && s.T <= t) ? null : last.Target;
    }

    // Dead from the death line until the raised player next acts or is hit; no log line says "raised".
    public bool IsDead(uint member, double t)
    {
        if (Deaths.LastOrDefault(d => d.Victim == member && d.T <= t) is not { } death) return false;
        return !(FirstSignOfLife(death) <= t);
    }

    // When a player accepted their raise, or the first sign of life where the log misses that.
    public double? RaisedAt(Death death)
        => Statuses.Where(s => s.Target == death.Victim && s.Status is Weakness or BrinkOfDeath or Transcendent && s.Gained > death.T).Select(s => (double?)s.Gained)
            .Append(FirstSignOfLife(death)).Min();

    private const uint Weakness = 43, BrinkOfDeath = 44, Transcendent = 418;

    private double? FirstSignOfLife(Death death)
        => Hits.FirstOrDefault(h => h.T > death.T + 1.5 && (h.Source == death.Victim || (h.Target == death.Victim && h.HpBefore > 0)))?.T;

    public Sample? At(uint actor, double t)
    {
        if (!Tracks.TryGetValue(actor, out var track) || track.Count == 0) return null;
        var hi = LowerBound(track, t);
        if (hi == 0) return new(track[0].At, track[0].Heading, track[0].T - t);
        if (hi == track.Count) return new(track[^1].At, track[^1].Heading, t - track[^1].T);
        var (a, b) = (track[hi - 1], track[hi]);
        var gap = b.T - a.T;
        var nearest = t - a.T <= b.T - t ? a : b;
        // Beyond a few yalms per sample it was a teleport or knockback, and the points between were never stood on.
        var walked = Vector2.Distance(a.At, b.At) <= Math.Max(1.5, gap * 9);
        var at = gap > 0 && walked ? Vector2.Lerp(a.At, b.At, (float)((t - a.T) / gap)) : nearest.At;
        return new(at, nearest.Heading, Math.Min(t - a.T, b.T - t));
    }

    public IReadOnlyList<(double T, Vector2 At, float Heading)> TrackOf(uint actor, double from, double to)
        => Tracks.TryGetValue(actor, out var track) ? track.Where(p => p.T >= from && p.T <= to).ToList() : [];

    private static int LowerBound(List<(double T, Vector2 At, float Heading)> track, double t)
    {
        int lo = 0, hi = track.Count;
        while (lo < hi)
        {
            var mid = (lo + hi) / 2;
            if (track[mid].T < t) lo = mid + 1; else hi = mid;
        }
        return lo;
    }
}
