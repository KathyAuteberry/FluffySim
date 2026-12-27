using System.Text.Json.Serialization;

namespace AnoMech.Multiplayer;

// What a client runs. Web: the web page, which has no DLL to checksum and goes by its release alone.
public sealed record PeerBuildInfo(string Version, string Checksum,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool Web = false)
{
    private const string Unknown = "unknown";

    public string ShortChecksum => Checksum.Length >= 6 ? Checksum[..6] : Checksum;

    // "4.2.0" and "4.2.0.0" are one release; null when there's no telling.
    [JsonIgnore]
    public System.Version? Release => System.Version.TryParse(Version, out var v)
        ? new System.Version(v.Major, v.Minor, System.Math.Max(v.Build, 0), System.Math.Max(v.Revision, 0)) : null;

    // Two plugins with an unknown checksum (local checksumming failed) may play.
    public bool PlaysWith(PeerBuildInfo other)
        => Web || other.Web ? Release is { } release && release == other.Release
            : Checksum == Unknown || other.Checksum == Unknown || Checksum == other.Checksum;

    public string Describe() => $"{Version} ({(Web ? "web page" : ShortChecksum)})";

    // Null when the two may play; else, to the one running this, what has to happen first.
    public string? WhyNotWith(PeerBuildInfo other, string name)
    {
        if (PlaysWith(other)) return null;
        if (Release is not { } mine || other.Release is not { } theirs || mine == theirs)
            return $"You and {name} have different builds of FluffySim. Everyone needs the same one.";
        if (mine < theirs)
            return Web ? $"Reload this page to get FluffySim {Shown(theirs)} and play with {name}."
                : $"Update FluffySim to {Shown(theirs)} to play with {name}.";
        return other.Web ? $"{name} has to reload the web page to get FluffySim {Shown(mine)} and play with you."
            : $"{name} has to update FluffySim to {Shown(mine)} to play with you.";
    }

    private static string Shown(System.Version release) => release.Revision > 0 ? release.ToString(4) : release.ToString(3);
}
