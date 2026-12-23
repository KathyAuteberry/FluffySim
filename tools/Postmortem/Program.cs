using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Log;
using AnoMech.Postmortem.Norms;
using System.Text.Json;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args.Length < 2)
{
    Console.Error.WriteLine("""
        postmortem report  LOG [--pull N] [--zone ID]       what ended each pull
        postmortem chat    LOG [--pull N] [--roles] [--deaths] [--tally]   the Echo lines a player would get
        postmortem events  LOG --pull N [--from S --to S] [--npc] [--all]   readable timeline with positions
        postmortem norms   LOG... -o FILE --zone ID         learn what clean passages of a duty look like
        postmortem measure LOG... --norms FILE --zone ID [--list]   how often those norms object, and when
        postmortem fixture LOG --pull N --from S --to S OUT  the same window as a sanitised log for a test

        --strategy Mana|Elemental says what the party plays by; without it the pull itself has to show it.
        --trine new|old says which version of the Dancing Mad Trine they play.
        --last-picked Mana|Elemental is used when neither --strategy nor the pull tells; no name then rests on it as certain.
        """);
    return 1;
}

string? Option(string name) => Array.IndexOf(args, name) is >= 0 and var i && i + 1 < args.Length ? args[i + 1] : null;
var log = args[1];
var only = Option("--pull") is { } p ? int.Parse(p) : (int?)null;
var zone = Option("--zone") is { } z ? uint.Parse(z) : (uint?)null;
var from = double.Parse(Option("--from") ?? "0");
var to = double.Parse(Option("--to") ?? "1e9");
var setup = new PartySetup(Option("--strategy"), Trine: Option("--trine") is { } trine ? Enum.Parse<TrineVersion>(trine, true) : null, LastPicked: Option("--last-picked"));
bool Follows(uint territory) => zone is { } id ? territory == id : territory == 1363 || Analyzer.Follows(territory);
var logs = args.Skip(1).TakeWhile(a => !a.StartsWith('-')).ToList();
var pulls = PullReader.ReadAll(log, Follows).Where(x => x.InInstance).Where(x => only == null || x.Index == only);

switch (args[0])
{
    case "report":
        foreach (var pull in pulls)
        {
            foreach (var line in ReportText.Lines(Analyzer.Run(pull, setup, failed: (check, e) => Console.Error.WriteLine($"{check.GetType().Name}: {e}")))) Console.WriteLine(line);
            Console.WriteLine($"  strategy: {Analyzer.Context(pull, setup) switch { { Strategy: null } => "?", { StrategyIsGuess: true } c => $"{c.Strategy} (a guess)", var c => c.Strategy }}");
            Console.WriteLine("  seats: " + string.Join(", ", pull.Party.Select(m => $"{m.Name}={m.Role?.ToString() ?? "?"}")));
            Console.WriteLine();
        }
        return 0;
    case "chat":
        var reports = new List<AnoMech.Postmortem.Live.PullReport>();
        foreach (var pull in pulls)
        {
            var report = AnoMech.Postmortem.Live.PullReport.From(Analyzer.Run(pull, setup), 0);
            Console.WriteLine(report.Title);
            foreach (var line in report.Chat) Console.WriteLine($"  {report.Names.Plain(line, args.Contains("--roles"))}");
            if (args.Contains("--deaths"))
                foreach (var death in report.Deaths) Console.WriteLine($"    {ReportText.Clock(death.T)} {report.Names.Plain(death.Text, args.Contains("--roles"))}");
            reports.Add(report);
        }
        if (args.Contains("--tally"))
            foreach (var by in Enum.GetValues<AnoMech.Postmortem.Live.Grouping>())
            {
                Console.WriteLine($"-- {by}");
                foreach (var (name, ended) in AnoMech.Postmortem.Live.PullReport.Tally(reports, by)) Console.WriteLine($"{ended.Count}x {ended[^1].Names.Plain(name, args.Contains("--roles"))}: {string.Join(" ", ended.Select(r => r.Number))}");
            }
        return 0;
    case "events":
        foreach (var pull in pulls) Events(pull);
        return 0;
    case "norms":
        return Learn(Option("-o")!, zone!.Value);
    case "measure":
        return Measure(NormSet.Parse(File.ReadAllText(Option("--norms")!)), args.Contains("--list"));
    case "fixture":
        return Fixture(pulls.Single(), args[^1]);
    default:
        Console.Error.WriteLine($"unknown command {args[0]}");
        return 1;
}

void Events(Pull pull)
{
    Analyzer.Run(pull, setup);
    var npcToo = args.Contains("--npc");
    var all = args.Contains("--all");
    string Where(uint id, double t) => pull.At(id, t) is { } s ? $"({s.At.X:F1},{s.At.Y:F1}{(s.Age > 1 ? $" ±{s.Age:F1}s" : "")})" : "(?)";
    string Who(uint id, double t) => id is 0 or 0xE0000000 ? "-" : $"{pull.NameOf(id)}{Where(id, t)}";
    var rows = new List<(double T, string Text)>();
    rows.AddRange(pull.Casts.Where(c => !Pull.IsPlayer(c.Source)).Select(c => (c.T, $"cast   {c.Action:X4} {c.Name} by {c.SourceName}{Where(c.Source, c.T)} {c.Duration:F1}s")));
    rows.AddRange(pull.Hits.Where(h => all || !Pull.IsPlayer(h.Source)).GroupBy(h => (h.Seq, h.Source, h.Action)).Select(g =>
        (g.First().T, $"hit    {g.Key.Action:X4} {g.First().Name} by {g.First().SourceName}{Where(g.Key.Source, g.First().T)} -> {g.Count()}: " + string.Join(", ", g.Select(h => $"{Who(h.Target, h.T)}{(h.Damage > 0 ? $" {h.Damage}/{h.HpBefore}" : "")}{(h.Kind is HitKind.Invulnerable or HitKind.Miss ? $" {h.Kind}" : "")}")))));
    rows.AddRange(pull.Statuses.Where(s => all || !Pull.IsPlayer(s.Source)).Where(s => npcToo || Pull.IsPlayer(s.Target)).Select(s => (s.Gained, $"status {s.Status:X4} {s.Name} x{s.Stacks} {s.Duration:F1}s on {Who(s.Target, s.Gained)} lost {(s.Lost is { } l ? l.ToString("F2") : "-")}")));
    rows.AddRange(pull.Tethers.Select(x => (x.T, $"tether {x.Id:X4} {x.SourceName} {x.Source:X8}{Where(x.Source, x.T)} -> {Who(x.Target, x.T)}")));
    rows.AddRange(pull.Markers.Select(x => (x.T, $"marker {x.Id:X4} on {Who(x.Target, x.T)}")));
    rows.AddRange(pull.Signs.Select(x => (x.T, $"sign   {x.Id} {(x.On ? "on" : "off")} {Who(x.Target, x.T)}")));
    rows.AddRange(pull.MapEffects.Select(x => (x.T, $"map    {x.Location:X2} {x.Flags:X8}")));
    rows.AddRange(pull.Deaths.Select(x => (x.T, $"DEATH  {Who(x.Victim, x.T)} by {x.KillerName}")));
    foreach (var (t, text) in rows.Where(r => r.T >= from && r.T <= to).OrderBy(r => r.T)) Console.WriteLine($"{t,8:F2} {text}");
}

int Learn(string output, uint territory)
{
    var builder = new NormBuilder(territory);
    foreach (var pull in logs.SelectMany(l => PullReader.ReadAll(l, t => t == territory))) builder.Add(pull);
    var norms = builder.Build();
    File.WriteAllText(output, NormSet.Format(norms), new UTF8Encoding(false));
    Console.WriteLine($"{norms.Pulls} pulls, {norms.Anchors.Count} anchors, {norms.Actions.Count} actions, {norms.Moments.Count} moments -> {output}");
    return 0;
}

// An objection is wrong when the party then went on unharmed. For a wiped pull what counts is
// whether the first objection came before the first death of the wipe.
int Measure(NormSet norms, bool list)
{
    int count = 0, moments = 0, clean = 0, cleanOdd = 0, wiped = 0, before = 0, early = 0;
    foreach (var pull in logs.SelectMany(l => PullReader.ReadAll(l, t => t == norms.Territory)).Where(p => p.Outcome != Outcome.Left && p.Party.Count == 8 && p.Length >= 15))
    {
        count++;
        var digest = PullDigest.Of(pull);
        var odd = NormCheck.Deviations(digest, norms, Analyzer.Context(pull, setup).Strategy).ToList();
        foreach (var v in digest.Volleys.Where(v => v.AllUp))
        {
            moments++;
            if (NormBuilder.IsClean(digest, v)) clean++;
        }
        cleanOdd += odd.Count(d => NormBuilder.IsClean(digest, d.Volley));
        var collapse = Judge.Collapse(pull);
        if (pull.Outcome == Outcome.Wipe && collapse != null)
        {
            wiped++;
            if (odd.Any(d => d.Volley.T <= collapse.T && d.Volley.T > collapse.T - 30)) before++;
            if (Judge.Decide(pull, NormCheck.Check(pull, odd).ToList()) is { } verdict && (verdict.Cause ?? verdict.Suspect) is { } f && f.T <= collapse.T) early++;
        }
        if (!list) continue;
        Console.WriteLine($"-- pull {pull.Index} {ReportText.Clock(pull.Length)} {pull.Outcome} collapse {(collapse == null ? "-" : collapse.T.ToString("F1"))}");
        foreach (var d in odd) Console.WriteLine($"   {d.Volley.T,7:F1} {(NormBuilder.IsClean(digest, d.Volley) ? "clean" : "     ")} {d.Text}   [{d.Key}]");
    }
    Console.WriteLine($"{count} pulls; {cleanOdd} objections in {clean} clean moments ({moments} in all); {before} of {wiped} wipes had one in the 30 s before the first death, {early} are explained by a finding");
    return 0;
}

// Keeps every line type the reader uses, renames the players and drops everything else that identifies them.
int Fixture(Pull pull, string output)
{
    var alias = pull.Party.Select((m, i) => (m, i)).ToDictionary(x => x.m.Id, x => (Id: $"1000000{x.i + 1}", Name: $"Player {x.i + 1}"));
    var names = pull.Party.ToDictionary(m => m.Name, m => alias[m.Id].Name);
    var keep = new HashSet<string> { "20", "21", "22", "24", "25", "26", "27", "29", "30", "33", "35", "37", "38", "39", "257", "260", "261", "270", "271", "272" };
    var clean = new List<string>();
    var start = pull.Start;
    clean.Add($"01|{start:O}|{pull.Territory:X}|Fixture|");
    foreach (var m in pull.Party) clean.Add($"03|{start:O}|{alias[m.Id].Id}|{alias[m.Id].Name}|{m.Job:X}|64|0000|00||0|0|1|1|10000|10000|||100.00|100.00|0.00|0.00|");
    clean.Add($"260|{start:O}|1|1|0|1|");
    foreach (var raw in File.ReadLines(log))
    {
        var bar = raw.IndexOf('|');
        if (bar < 0 || !(keep.Contains(raw[..bar]) || raw[..bar] == "01") || !LogLine.TryParse(raw, out var line)) continue;
        var t = (line.Time - start).TotalSeconds;
        // Outside the duty the log names strangers and places.
        if (line.Type == 1 && t > 0) break;
        if (line.Type == 1 || t < from || t > to || (line.Type == 260 && t < 1)) continue;
        // The last field is a checksum of the original line.
        var fields = raw.Split('|')[..^1];
        // Damage and HP in an ability line can look just like a player's ID.
        var ids = line.Type is 21 or 22 ? [fields[2], fields[6]] : fields;
        if (ids.Any(f => f.Length == 8 && f.StartsWith("10") && f.All(Uri.IsHexDigit) && !alias.ContainsKey(Convert.ToUInt32(f, 16)))) continue;
        clean.Add(string.Join('|', fields.Select(f => f.Length == 8 && f.All(Uri.IsHexDigit) && alias.TryGetValue(Convert.ToUInt32(f, 16), out var a) ? a.Id : names.GetValueOrDefault(f, f))) + "|");
    }
    File.WriteAllLines(output, clean, new UTF8Encoding(false));
    if (File.ReadLines(output).Any(l => names.Keys.Any(l.Contains))) { File.Delete(output); Console.Error.WriteLine("a player name survived sanitising; nothing written"); return 1; }
    Console.WriteLine($"{clean.Count} lines -> {output}");
    return 0;
}
