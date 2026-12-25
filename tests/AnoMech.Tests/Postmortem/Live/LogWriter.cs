using System.Globalization;
using System.IO.Compression;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Live;

namespace AnoMech.Tests.Postmortem.Live;

// Writes a log the way IINACT does: appended to while someone else reads it.
internal sealed class LogWriter : IDisposable
{
    public const uint Duty = 1363, Elsewhere = 132;

    private readonly DateTimeOffset start = new(2026, 1, 1, 21, 0, 0, TimeSpan.FromHours(9));
    private string file = "";

    public string Folder { get; } = Directory.CreateTempSubdirectory("fluffysim-postmortem-").FullName;

    public LogWriter() => NewFile("20260101");

    public void NewFile(string day) => Append(file = Path.Combine(Folder, $"Network_30307_{day}.log"), "");

    public void Raw(string text) => Append(file, text);

    public void Line(int type, double t, string rest) => Raw(Text(type, t, rest));

    public string Text(int type, double t, string rest) => string.Create(CultureInfo.InvariantCulture, $"{type:00}|{start.AddSeconds(t):O}|{rest}|checksum\n");

    public void Party(double t) => Line(11, t, $"8|{string.Join('|', Enumerable.Range(1, 8).Select(Id))}");

    public void Zone(double t, uint territory, bool withPlayers = true, string world = "")
    {
        Line(1, t, $"{territory:X}|Zone");
        Line(2, t, $"{Id(1)}|{Name(1)}");
        if (!withPlayers) return;
        for (var i = 1; i <= 9; i++) Line(3, t, $"{Id(i)}|{Name(i)}|13|64|0000|00|{world}|0|0|1|1|10000|10000|||100.00|100.00|0.00|0.00");
    }

    public void Open(double t) => Line(260, t, "1|1|0|1");

    public void Hit(double t, int player, int damage = 100, int hp = 90)
        => Line(21, t, $"40000001|Boss|C403|Strike|{Id(player)}|{Name(player)}|3|{damage << 16:X}|{string.Join('|', Enumerable.Repeat("0", 14))}|{hp}|100|10000|10000|||100|100|0|0|100|100|10000|10000|||100|100|0|0|00000001|0|1");

    public void Death(double t, int player, string killer = "Boss") => Line(25, t, $"{Id(player)}|{Name(player)}|{(killer == "" ? "E0000000" : "40000001")}|{killer}");

    public void Wipe(double t) => Line(33, t, "800375D2|40000005|00|00|00|00");

    public void CombatEnds(double t)
    {
        Line(260, t, "1|0|0|1");
        Line(260, t + 3, "0|0|1|0");
    }

    // Everyone acts, one player dies, the party wipes.
    public void Pull(double t, int victim)
    {
        Open(t);
        for (var i = 1; i <= 8; i++) Hit(t + i, i, damage: 1);
        Hit(t + 20, victim);
        Death(t + 21, victim);
        Wipe(t + 30);
        CombatEnds(t + 30.05);
    }

    // The same in a simulated arena: no server, so no director line.
    public void SimulatedPull(double t, int victim)
    {
        Open(t);
        for (var i = 1; i <= 8; i++) Hit(t + i, i, damage: 1);
        Hit(t + 20, victim);
        Death(t + 21, victim);
        CombatEnds(t + 30.05);
    }

    public static string Id(int player) => $"1000000{player}";
    public static string Name(int player) => $"Player {player}";

    public LogFollower Follower(List<string>? warnings = null)
        => new(Folder, new PullFeed(warn: m => warnings?.Add(m)), m => warnings?.Add(m));

    public static List<PullReport> ReadFixture(string name, PartySetup? setup = null)
    {
        var path = Path.GetTempFileName();
        try
        {
            using (var source = OpenFixture(name))
            using (var target = System.IO.File.Create(path)) source.CopyTo(target);
            return PullReader.ReadAll(path, t => t == Duty).Select(p => PullReport.From(Analyzer.Run(p, setup), 0)).ToList();
        }
        finally { System.IO.File.Delete(path); }
    }

    private static Stream OpenFixture(string name)
        => typeof(LogWriter).Assembly.GetManifestResourceStream($"Postmortem.Live.{name}")
            ?? (Stream)new GZipStream(System.IO.File.OpenRead(Path.Combine(TestContext.CurrentContext.TestDirectory, "Postmortem", "Fixtures", name + ".log.gz")), CompressionMode.Decompress);

    public void Dispose() => Directory.Delete(Folder, true);

    private static void Append(string path, string text)
    {
        using var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
        stream.Write(System.Text.Encoding.UTF8.GetBytes(text));
    }
}
