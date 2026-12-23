using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AnoMech.Postmortem.Norms;

// How often each count was seen when the party went on unharmed, and when somebody died soon after.
[JsonConverter(typeof(TallyConverter))]
public sealed class Tally
{
    public SortedDictionary<int, (int Clean, int Bad)> Counts { get; } = [];
    public int Clean => Counts.Values.Sum(c => c.Clean);
    public int Usual => Counts.Count == 0 ? 0 : Counts.MaxBy(c => c.Value.Clean).Key;

    public void Add(int value, bool clean)
    {
        var (c, b) = Counts.GetValueOrDefault(value);
        Counts[value] = clean ? (c + 1, b) : (c, b + 1);
    }

    // True when the count is one that clean passages practically never show, although they nearly always agree.
    public bool IsOdd(int value)
    {
        var total = Clean;
        if (total < Learned.FewestSamples || value == Usual || Counts[Usual].Clean < total * Learned.Agreement) return false;
        var above = value > Usual;
        var milder = Counts.Where(c => above ? c.Key > Usual && c.Key <= value : c.Key < Usual && c.Key >= value).Select(c => c.Value).ToList();
        int passed = milder.Sum(c => c.Clean), failed = milder.Sum(c => c.Bad);
        // Now and then a party gets away with a mistake; that doesn't make it normal while most don't.
        return passed <= total * Learned.Tolerated || (passed <= total * Learned.ToleratedIfDeadly && failed > passed * 2);
    }
}

public static class Learned
{
    public const int FewestSamples = 12;
    public const double Agreement = 0.95, Tolerated = 0.01, ToleratedIfDeadly = 0.03;
}

// Share of max HP the action takes, as percentages: the usual and the high end of clean passages.
public sealed record ActionNorm
{
    [JsonPropertyName("n")] public int Clean { get; init; }
    [JsonPropertyName("b")] public int Bad { get; init; }
    [JsonPropertyName("t")] public int[]? TankShare { get; init; }
    [JsonPropertyName("o")] public int[]? OtherShare { get; init; }
}

public sealed record MomentNorm
{
    [JsonPropertyName("r")] public Tally? Resolves { get; init; }
    [JsonPropertyName("m")] public Tally? MostPerResolve { get; init; }
    [JsonPropertyName("p")] public Tally? Players { get; init; }
    [JsonPropertyName("d")] public Tally? NonTanks { get; init; }
}

// Aggregates over many pulls of one duty. An anchor is a boss cast that comes at the same place in
// every pull, "phase/action/occurrence"; everything else is counted from the anchor before it.
public sealed record NormSet
{
    public required uint Territory { get; init; }
    public required int Pulls { get; init; }
    // How many pulls went on unharmed until the next anchor.
    public required SortedDictionary<string, int> Anchors { get; init; }
    public required SortedDictionary<string, ActionNorm> Actions { get; init; }
    public required SortedDictionary<string, MomentNorm> Moments { get; init; }

    private static readonly Dictionary<uint, NormSet?> Loaded = [];

    public static bool Covers(uint territory) => typeof(NormSet).Assembly.GetManifestResourceInfo(Resource(territory)) != null;

    public static NormSet? For(uint territory)
    {
        lock (Loaded)
        {
            if (Loaded.TryGetValue(territory, out var known)) return known;
            using var stream = typeof(NormSet).Assembly.GetManifestResourceStream(Resource(territory));
            return Loaded[territory] = stream == null ? null : JsonSerializer.Deserialize<NormSet>(stream);
        }
    }

    // One entry per line keeps rebuilt norms reviewable.
    public static string Format(NormSet norms)
    {
        var text = JsonSerializer.Serialize(norms, new JsonSerializerOptions { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull });
        return text.Replace("},\"", "},\n\"", StringComparison.Ordinal).Replace(":{\"", ":{\n\"", StringComparison.Ordinal) + "\n";
    }

    public static NormSet Parse(string json) => JsonSerializer.Deserialize<NormSet>(json)!;

    public static string AnchorKey(int phase, uint action, int occurrence) => $"{phase}/{action:X}/{occurrence}";
    public static string AnchorOf(string momentKey) => string.Join('/', momentKey.Split('/').Take(3));
    public static string ActionKey(int phase, uint id, bool status) => $"{phase}/{(status ? "s" : "")}{id:X}";
    public static string MomentKey(string anchor, uint id, bool status, int index) => $"{anchor}/{(status ? "s" : "")}{id:X}/{index}";

    // The moment key of every volley: its anchor, and how many of the same came since that anchor.
    public static IEnumerable<(Volley Volley, string Key)> Align(PullDigest digest, ICollection<string> anchors)
    {
        var marks = AnchorsOf(digest).Where(a => anchors.Contains(a.Key)).ToList();
        var seen = new Dictionary<(string, uint, bool), int>();
        foreach (var volley in digest.Volleys)
        {
            // An action landing as the next cast starts still belongs to the previous one.
            var anchor = marks.LastOrDefault(m => m.T < volley.T - 0.3 && m.Phase == volley.Phase).Key ?? AnchorKey(volley.Phase, 0, 0);
            var slot = (anchor, volley.Id, volley.IsStatus);
            var index = seen[slot] = seen.GetValueOrDefault(slot) + 1;
            yield return (volley, MomentKey(anchor, volley.Id, volley.IsStatus, index));
        }
    }

    internal static IEnumerable<(double T, int Phase, string Key)> AnchorsOf(PullDigest digest)
    {
        var count = new Dictionary<(int, uint), int>();
        foreach (var cast in digest.Casts)
        {
            var n = count[(cast.Phase, cast.Action)] = count.GetValueOrDefault((cast.Phase, cast.Action)) + 1;
            yield return (cast.T, cast.Phase, AnchorKey(cast.Phase, cast.Action, n));
        }
    }

    private static string Resource(uint territory) => $"AnoMech.Postmortem.Norms.{territory}.json";
}

// "1:57,2:0/3" is 57 clean ones, and three twos that ended badly.
public sealed class TallyConverter : JsonConverter<Tally>
{
    public override Tally Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        var tally = new Tally();
        foreach (var part in reader.GetString()!.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var numbers = part.Split(':', '/').Select(int.Parse).ToArray();
            tally.Counts[numbers[0]] = (numbers[1], numbers.Length > 2 ? numbers[2] : 0);
        }
        return tally;
    }

    public override void Write(Utf8JsonWriter writer, Tally value, JsonSerializerOptions options)
        => writer.WriteStringValue(string.Join(',', value.Counts.Select(c => c.Value.Bad == 0 ? $"{c.Key}:{c.Value.Clean}" : $"{c.Key}:{c.Value.Clean}/{c.Value.Bad}")));
}
