using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace AnoMech.Postmortem.Stats;

// Who somebody is, as the game client tells it. The content ID belongs to the character for good.
public sealed record Identity(ulong ContentId, string Name, string World);

// Only a hash: enough to recognise an older log, without keeping the name itself.
public sealed record FormerName(string Hash, DateTimeOffset Until);

public sealed class Person
{
    public int Id { get; init; }
    // Null while the character is known from logs alone, which carry no lasting ID. A log's entity IDs
    // change when a character travels, and are later handed to somebody else.
    public ulong? ContentId { get; set; }
    public string Name { get; set; } = "";
    public string World { get; set; } = "";
    // One of the player's own characters.
    public bool Me { get; set; }
    public List<FormerName> Former { get; init; } = [];

    // Empty once another character carries the last known name and this one hasn't been seen since.
    [JsonIgnore] public string FullName => Name == "" ? "(renamed character)" : $"{Name}@{World}";

    public bool Is(string name, string world) => Name != "" && Name.Equals(name, StringComparison.OrdinalIgnoreCase) && World.Equals(world, StringComparison.OrdinalIgnoreCase);
}

// Sharers counts everyone at fault, also those since forgotten, so a shared wipe stays a shared one.
public sealed record Blamed(IReadOnlyList<int> People, int Sharers)
{
    public Blamed Without(int person) => this with { People = People.Where(p => p != person).ToList() };
}

public sealed class SavedPull
{
    public DateTimeOffset Start { get; init; }
    public uint Territory { get; init; }
    public double Length { get; set; }
    public PullEnd End { get; set; }
    public string Mechanic { get; set; } = "";
    public bool Certain { get; set; }
    public string JudgedBy { get; set; } = "";
    public List<int> Party { get; init; } = [];
    // What everybody played, by person. Missing for pulls recorded before jobs were kept, until their log is read again.
    public Dictionary<int, uint> Jobs { get; init; } = [];
    public Blamed Verdict { get; set; } = new([], 0);
    // The player's own word on it. Reading the log again never touches it.
    public Blamed? Correction { get; set; }

    // Null for pulls recorded before details were kept.
    public PullDetail? Detail { get; set; }

    // What the live review knew that no log says. Null for a pull only ever read from a log.
    public PartySetup? Setup { get; set; }

    // The first pull of its instance, as far as a log has shown.
    public bool First { get; set; }

    [JsonIgnore] public bool OnePullClear => First && End == PullEnd.Clear;
    [JsonIgnore] public Blamed Fault => Correction ?? Verdict;
}

public enum Taken { Added, Updated, LeftOut, NotMine }

// Everything remembered about the people the player raided with. Not thread-safe; RecordStore guards it.
public sealed class RecordBook
{
    // 2 added the details of a pull, 3 its setup, 4 whether it was the first of its instance, 5 the jobs in it. An older FluffySim would drop them on saving, so it has to refuse the file.
    public const int CurrentVersion = 5;
    // Two programs logging the same pull disagree by well under this, and no two pulls start this close together.
    private static readonly TimeSpan SamePull = TimeSpan.FromSeconds(5);

    public int Version { get; set; } = CurrentVersion;
    public int NextId { get; set; } = 1;
    public List<Person> People { get; init; } = [];
    public List<SavedPull> Pulls { get; init; } = [];

    // `live` is who the client says is behind each entity ID right now, and empty for an old log.
    public Taken Take(PullFacts facts, string judgedBy, IReadOnlyDictionary<uint, Identity>? live = null)
    {
        if (facts.Party.FirstOrDefault(s => s.EntityId == facts.Recorder) is not { } mine) return Taken.NotMine;
        if (live == null && Resolve(mine, facts.Start, null, add: false) is not { Me: true }) return Taken.NotMine;

        var saved = Saved(facts.Start, facts.Territory);
        // A verdict reached knowing less than the live one must not replace it.
        if (live == null && saved?.Setup is { } played && facts.Setup != played) return Taken.LeftOut;
        if (!facts.Counts)
        {
            if (saved is { Correction: null }) Pulls.Remove(saved);
            return Taken.LeftOut;
        }
        var added = saved == null;
        var seats = new Dictionary<uint, int>();
        foreach (var seat in facts.Party)
        {
            // Somebody forgotten since must not come back because the same pull is read again.
            var person = Resolve(seat, facts.Start, live?.GetValueOrDefault(seat.EntityId), add: added);
            if (person == null || (saved != null && !saved.Party.Contains(person.Id))) continue;
            if (live != null && seat == mine) person.Me = true;
            seats[seat.EntityId] = person.Id;
        }
        if (saved == null) Pulls.Add(saved = new() { Start = facts.Start, Territory = facts.Territory, Party = seats.Values.Distinct().ToList() });
        foreach (var seat in facts.Party.Where(s => s.Job != 0 && seats.ContainsKey(s.EntityId))) saved.Jobs[seats[seat.EntityId]] = seat.Job;
        saved.Length = facts.Length;
        saved.End = facts.End;
        saved.Mechanic = facts.Mechanic;
        saved.Certain = facts.Certain;
        saved.JudgedBy = judgedBy;
        if (live != null) saved.Setup = facts.Setup;
        // Another log of the same pull may have begun too late to tell.
        saved.First |= facts.First;
        saved.Detail = facts.Detail?.WithoutNames(facts.Party, seat => seats.GetValueOrDefault(seat.EntityId)) ?? saved.Detail;
        saved.Verdict = new(facts.AtFault.Where(seats.ContainsKey).Select(id => seats[id]).Distinct().ToList(), facts.AtFault.Count);
        return added ? Taken.Added : Taken.Updated;
    }

    // For a pull that turned out never to have happened, so a correction on it goes too, and with it
    // whoever is on record for nothing else.
    public bool Remove(DateTimeOffset start, uint territory)
    {
        if (Saved(start, territory) is not { } pull) return false;
        Pulls.Remove(pull);
        People.RemoveAll(p => !p.Me && pull.Party.Contains(p.Id) && !Pulls.Any(other => other.Party.Contains(p.Id)));
        return true;
    }

    // Reading the log again has to judge a pull by what was known when it was played.
    public PartySetup SetupOf(DateTimeOffset start, uint territory) => Saved(start, territory)?.Setup ?? new();

    private SavedPull? Saved(DateTimeOffset start, uint territory)
        => Pulls.FirstOrDefault(p => p.Territory == territory && (p.Start - start).Duration() <= SamePull);

    public Person IAm(Identity me)
    {
        var person = Resolve(new(0, me.Name, me.World), DateTimeOffset.UtcNow, me, add: true)!;
        person.Me = true;
        return person;
    }

    public Person? Get(int id) => People.FirstOrDefault(p => p.Id == id);
    public Person? Get(ulong contentId) => contentId == 0 ? null : People.FirstOrDefault(p => p.ContentId == contentId);

    // "First Last" or "First Last@World", by the current name only.
    public IReadOnlyList<Person> Find(string typed)
    {
        var at = typed.LastIndexOf('@');
        var name = (at < 0 ? typed : typed[..at]).Trim();
        var world = at < 0 ? "" : typed[(at + 1)..].Trim();
        return People.Where(p => p.Name != "" && p.Name.Equals(name, StringComparison.OrdinalIgnoreCase) && (world == "" || p.World.Equals(world, StringComparison.OrdinalIgnoreCase))).ToList();
    }

    public void Correct(DateTimeOffset start, uint territory, IReadOnlyList<int>? people)
    {
        if (Pulls.FirstOrDefault(p => p.Start == start && p.Territory == territory) is not { } pull) return;
        pull.Correction = people == null ? null : new(people.Where(pull.Party.Contains).Distinct().ToList(), people.Distinct().Count());
    }

    public void Forget(int id)
    {
        if (Get(id) is not { Me: false } person) return;
        People.Remove(person);
        foreach (var pull in Pulls)
        {
            pull.Party.Remove(id);
            pull.Jobs.Remove(id);
            pull.Verdict = pull.Verdict.Without(id);
            pull.Correction = pull.Correction?.Without(id);
        }
        Pulls.RemoveAll(p => p.Party.All(x => Get(x) is not { Me: false }));
    }

    public void ForgetEveryone()
    {
        People.Clear();
        Pulls.Clear();
    }

    private Person? Resolve(Seat seat, DateTimeOffset when, Identity? live, bool add)
    {
        // Entity IDs are reused, so the client's word counts only while it means the same character.
        if (live is { ContentId: not 0 } && live.Name == seat.Name) return Known(live, when, add);
        if (seat.Name == "" || seat.World == "") return null;
        var hash = Hash(seat.Name, seat.World);
        return People.FirstOrDefault(p => p.Former.Any(f => f.Hash == hash && when < f.Until))
            ?? People.FirstOrDefault(p => p.Is(seat.Name, seat.World))
            ?? (add ? Add(seat.Name, seat.World, null) : null);
    }

    private Person? Known(Identity who, DateTimeOffset when, bool add)
    {
        var person = Get(who.ContentId);
        var holder = People.FirstOrDefault(p => p != person && p.Is(who.Name, who.World));
        // Someone else's last known name now belongs to this character, so theirs has changed.
        if (holder is { ContentId: not null })
        {
            Retire(holder, when);
            (holder.Name, holder.World, holder) = ("", "", null);
        }
        if (person == null)
        {
            if (holder != null) holder.ContentId = who.ContentId;
            return holder ?? (add ? Add(who.Name, who.World, who.ContentId) : null);
        }
        if (!person.Is(who.Name, who.World))
        {
            Retire(person, when);
            (person.Name, person.World) = (who.Name, who.World);
        }
        // Old logs had already brought this name in without an ID.
        if (holder != null) Merge(holder, person);
        return person;
    }

    private static void Retire(Person person, DateTimeOffset until)
    {
        if (person.Name != "") person.Former.Add(new(Hash(person.Name, person.World), until));
    }

    private void Merge(Person from, Person into)
    {
        List<int> Swap(IEnumerable<int> ids) => ids.Select(i => i == from.Id ? into.Id : i).Distinct().ToList();
        foreach (var pull in Pulls)
        {
            var party = Swap(pull.Party);
            pull.Party.Clear();
            pull.Party.AddRange(party);
            if (pull.Jobs.Remove(from.Id, out var job)) pull.Jobs.TryAdd(into.Id, job);
            pull.Verdict = pull.Verdict with { People = Swap(pull.Verdict.People) };
            pull.Correction = pull.Correction is { } c ? c with { People = Swap(c.People) } : null;
            pull.Detail = pull.Detail?.Merged(from.Id, into.Id);
        }
        into.Me |= from.Me;
        People.Remove(from);
    }

    private Person Add(string name, string world, ulong? contentId)
    {
        var person = new Person { Id = NextId++, Name = name, World = world, ContentId = contentId };
        People.Add(person);
        return person;
    }

    private static string Hash(string name, string world)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{name}@{world}".ToLowerInvariant())), 0, 12);
}
