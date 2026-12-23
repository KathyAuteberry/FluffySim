using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Stats;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace AnoMech.Windows;

internal sealed class RaidRecordWindow : Window
{
    private const int ShownPulls = 200;

    private sealed record Seated(int Id, string Name, bool Me, bool AtFault);
    private sealed record PullRow(DateTimeOffset Start, uint Territory, double Length, PullEnd End, string Mechanic, bool Certain, bool Corrected, string JudgedBy, List<Seated> Party);
    private sealed record View(List<PersonRow> People, PersonStats? Person, List<PullRow> Pulls, int AllPulls);

    private readonly RaidRecord record;
    private View view = new([], null, [], 0);
    private int seen = -1;
    private int? selected, viewed;
    private string search = "";

    public RaidRecordWindow(RaidRecord record) : base("Raid Record###FluffySimRaidRecord")
    {
        this.record = record;
        Size = new Vector2(620, 460);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(420, 240), MaximumSize = new Vector2(float.MaxValue, float.MaxValue) };
    }

    // With names hidden for a stream, initials keep the list usable for whoever knows the people.
    public static string Shown(string name, bool me)
        => me || !Plugin.Config.PostmortemHideNames ? name : string.Join(' ', name.Split('@')[0].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => $"{w[0]}."));

    public override void Draw()
    {
        Refresh();
        if (record.Store.Problem is { Length: > 0 } problem) Wrapped(MultiplayerUi.BadColor, problem);
        if (!ImGui.BeginTabBar("##record")) return;
        if (ImGui.BeginTabItem("People"))
        {
            if (selected != null) DrawPerson();
            else DrawPeople();
            ImGui.EndTabItem();
        }
        if (ImGui.BeginTabItem("Pulls"))
        {
            selected = null;
            DrawPulls(view.Pulls, null);
            ImGui.EndTabItem();
        }
        if (ImGui.BeginTabItem("Options"))
        {
            DrawOptions();
            ImGui.EndTabItem();
        }
        ImGui.EndTabBar();
    }

    private void Refresh()
    {
        var at = record.Store.Revision;
        if (at == seen && selected == viewed) return;
        var want = selected;
        if (record.Store.TryRead(b => Read(b, want), out var next)) (view, seen, viewed) = (next, at, want);
    }

    private static View Read(RecordBook book, int? selected)
    {
        var person = selected is { } id ? book.Get(id) : null;
        var names = book.People.ToDictionary(p => p.Id);
        var pulls = book.Pulls.Where(p => person == null || p.Party.Contains(person.Id)).OrderByDescending(p => p.Start).Take(ShownPulls)
            .Select(p => new PullRow(p.Start, p.Territory, p.Length, p.End, p.Mechanic, p.Certain, p.Correction != null, p.JudgedBy,
                p.Party.Where(names.ContainsKey).Select(x => new Seated(x, names[x].FullName, names[x].Me, p.Fault.People.Contains(x))).ToList())).ToList();
        return new(PersonRow.All(book), person == null ? null : PersonStats.Of(book, person), pulls, book.Pulls.Count);
    }

    private void DrawPeople()
    {
        ImGui.SetNextItemWidth(-1);
        ImGui.InputTextWithHint("##search", "Search by name or world", ref search, 64);
        if (view.People.Count == 0)
        {
            ImGui.TextWrapped("Nobody is on record yet. Everyone in your next real pull of a duty the wipe review supports is added. Older logs can be read in Options.");
            return;
        }
        if (!ImGui.BeginTable("##people", 5, ImGuiTableFlags.RowBg | ImGuiTableFlags.ScrollY | ImGuiTableFlags.BordersInnerV)) return;
        ImGui.TableSetupScrollFreeze(0, 1);
        ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthStretch);
        foreach (var column in new[] { "Pulls", "Decided", "Share", "Last" }) ImGui.TableSetupColumn(column, ImGuiTableColumnFlags.WidthFixed);
        ImGui.TableHeadersRow();
        foreach (var row in view.People)
        {
            if (search != "" && !row.Name.Contains(search, StringComparison.OrdinalIgnoreCase)) continue;
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            if (ImGui.Selectable($"{Shown(row.Name, row.Me)}{(row.Me ? " (you)" : "")}##{row.Id}", false, ImGuiSelectableFlags.SpanAllColumns)) selected = row.Id;
            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"{row.Pulls}");
            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"{row.Decided}");
            ImGui.TableNextColumn();
            if (row.Pulls >= PersonStats.EnoughPulls) ImGui.TextUnformatted(RecordText.Percent((double)row.Decided / row.Pulls));
            else ImGui.TextDisabled("few pulls");
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(RecordText.Day(row.Last));
        }
        ImGui.EndTable();
    }

    private void DrawPerson()
    {
        if (ImGui.Button("Back"))
        {
            selected = null;
            return;
        }
        if (viewed != selected) return;
        if (view.Person is not { } person)
        {
            selected = null;
            return;
        }
        if (!person.Me)
        {
            ImGui.SameLine();
            if (ImGui.Button("Forget this person...")) ImGui.OpenPopup("##forget");
            if (ImGui.BeginPopup("##forget"))
            {
                ImGui.TextUnformatted("Removes them from every pull on record, along with your corrections about them. This cannot be undone.");
                if (ImGui.Button("Forget them"))
                {
                    var id = person.Id;
                    record.Store.Change(b => { b.Forget(id); });
                    selected = null;
                    ImGui.CloseCurrentPopup();
                }
                ImGui.EndPopup();
            }
        }
        var first = true;
        foreach (var line in RecordText.Lines(person, RaidRecord.Duty))
        {
            ImGui.TextWrapped(first ? line.Replace(person.Name, Shown(person.Name, person.Me), StringComparison.Ordinal) : line);
            first = false;
        }
        ImGui.Separator();
        DrawPulls(view.Pulls, person.Id);
    }

    private void DrawPulls(List<PullRow> pulls, int? person)
    {
        if (viewed != selected) return;
        if (pulls.Count == 0)
        {
            ImGui.TextDisabled("No pulls on record.");
            return;
        }
        if (pulls.Count == ShownPulls) ImGui.TextDisabled($"The newest {ShownPulls} pulls.");
        if (!ImGui.BeginTable("##pulls", 4, ImGuiTableFlags.RowBg | ImGuiTableFlags.ScrollY | ImGuiTableFlags.BordersInnerV)) return;
        ImGui.TableSetupScrollFreeze(0, 1);
        ImGui.TableSetupColumn("Pull", ImGuiTableColumnFlags.WidthFixed);
        ImGui.TableSetupColumn("What ended it", ImGuiTableColumnFlags.WidthStretch);
        ImGui.TableSetupColumn("Decided by", ImGuiTableColumnFlags.WidthStretch);
        ImGui.TableSetupColumn("##change", ImGuiTableColumnFlags.WidthFixed);
        ImGui.TableHeadersRow();
        foreach (var pull in pulls)
        {
            ImGui.PushID($"{pull.Start.UtcTicks}/{pull.Territory}");
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"{pull.Start.LocalDateTime:yyyy-MM-dd HH:mm}  {ReportText.Clock(pull.Length)}");
            if (ImGui.IsItemHovered()) ImGui.SetTooltip($"{RaidRecord.Duty(pull.Territory)}\nJudged by FluffySim {pull.JudgedBy}");
            ImGui.TableNextColumn();
            ImGui.TextWrapped(pull.End == PullEnd.Clear ? "Cleared" : pull.Mechanic == "" ? "Not certain" : pull.Mechanic);
            ImGui.TableNextColumn();
            var fault = pull.Party.Where(p => p.AtFault).Select(p => Shown(p.Name, p.Me)).ToList();
            if (pull.End == PullEnd.Wipe) ImGui.TextWrapped($"{(fault.Count == 0 ? "Nobody" : string.Join(", ", fault))}{(pull.Corrected ? " (set by you)" : fault.Count > 0 && !pull.Certain ? " (likely)" : "")}");
            ImGui.TableNextColumn();
            if (pull.End == PullEnd.Wipe) DrawCorrection(pull, person);
            ImGui.PopID();
        }
        ImGui.EndTable();
    }

    private void DrawCorrection(PullRow pull, int? person)
    {
        if (person is { } id && pull.Party.Any(p => p.Id == id && p.AtFault))
        {
            if (ImGui.SmallButton("Not their fault")) Correct(pull, pull.Party.Where(p => p.AtFault && p.Id != id).Select(p => p.Id));
            ImGui.SameLine();
        }
        if (ImGui.SmallButton("Change...")) ImGui.OpenPopup("##correct");
        if (!ImGui.BeginPopup("##correct")) return;
        ImGui.TextDisabled("Who decided this wipe?");
        foreach (var seat in pull.Party)
        {
            var at = seat.AtFault;
            if (ImGui.Checkbox($"{Shown(seat.Name, seat.Me)}##{seat.Id}", ref at))
                Correct(pull, pull.Party.Where(p => p.Id == seat.Id ? at : p.AtFault).Select(p => p.Id));
        }
        ImGui.BeginDisabled(!pull.Corrected);
        if (ImGui.Button("Back to FluffySim's verdict")) Correct(pull, null);
        ImGui.EndDisabled();
        ImGui.EndPopup();
    }

    private void Correct(PullRow pull, IEnumerable<int>? people)
    {
        var fault = people?.ToList();
        record.Store.Change(b => { b.Correct(pull.Start, pull.Territory, fault); });
    }

    private void DrawOptions()
    {
        var config = Plugin.Config;
        var enabled = config.RaidRecordEnabled;
        if (ImGui.Checkbox("Remember who was in my pulls", ref enabled))
        {
            config.RaidRecordEnabled = enabled;
            config.Save();
        }
        ImGui.TextWrapped("Kept in one file on this computer and never sent anywhere. It covers real pulls the wipe review reads, not simulated ones. The review can be wrong: change a verdict in the list of pulls, and your word stays.");
        var finder = config.RaidRecordInPartyFinder;
        if (ImGui.Checkbox("Show it beside an open Party Finder listing", ref finder))
        {
            config.RaidRecordInPartyFinder = finder;
            config.Save();
        }

        ImGui.Separator();
        DrawImport();
        ImGui.Separator();
        ImGui.TextUnformatted($"{RecordText.Count(view.AllPulls, "pull")} and {view.People.Count(p => !p.Me)} other people on record.");
        if (ImGui.Button("Forget everyone...")) ImGui.OpenPopup("##everyone");
        if (!ImGui.BeginPopup("##everyone")) return;
        ImGui.TextUnformatted("Deletes the whole record and all your corrections. This cannot be undone.");
        ImGui.TextUnformatted("Reading older logs afterwards would bring the people in them back.");
        if (ImGui.Button("Forget everyone"))
        {
            record.ForgetEveryone();
            ImGui.CloseCurrentPopup();
        }
        ImGui.EndPopup();
    }

    private void DrawImport()
    {
        var import = record.Import;
        if (import.Running)
        {
            if (ImGui.Button("Stop")) import.Cancel();
            ImGui.SameLine();
            ImGui.ProgressBar(import.Progress?.Done ?? 0, new Vector2(-1, 0), import.Progress?.File ?? "");
        }
        else
        {
            ImGui.BeginDisabled(!record.CanReadOlderLogs);
            if (ImGui.Button("Read older logs")) record.ReadOlderLogs();
            ImGui.EndDisabled();
        }
        ImGui.TextWrapped("Goes through the wipe review's log folder. Pulls already on record are not counted twice, but get the newest verdict. Large folders take several minutes.");
        if (import.Progress is not { Finished: true } done) return;
        if (done.Error != null) Wrapped(MultiplayerUi.WarnColor, done.Error);
        ImGui.TextUnformatted($"{RecordText.Count(done.Added, "new pull")}, {done.Updated} judged again.");
        if (done.Others.Count == 0) return;
        ImGui.TextWrapped("Left out, because these characters recorded them. If one is yours, say so and read the logs again:");
        foreach (var (character, pulls) in done.Others)
        {
            if (ImGui.SmallButton($"That's me##{character}")) record.ThatIsMe(character);
            ImGui.SameLine();
            ImGui.TextUnformatted($"{Shown(character, false)}: {RecordText.Count(pulls, "pull")}");
        }
    }

    private static void Wrapped(Vector4 color, string text)
    {
        ImGui.PushStyleColor(ImGuiCol.Text, color);
        ImGui.TextWrapped(text);
        ImGui.PopStyleColor();
    }
}
