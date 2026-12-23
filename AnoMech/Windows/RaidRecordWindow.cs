using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Postmortem;
using AnoMech.Postmortem.Live;
using AnoMech.Postmortem.Stats;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace AnoMech.Windows;

internal sealed class RaidRecordWindow : Window
{
    private const int ShownPulls = 200;
    private static readonly (PullKind Kind, string Everyone, string Person)[] Kinds =
    [
        (PullKind.All, "All pulls", "All pulls"), (PullKind.Blamed, "Blamed on somebody", "Blamed on them"), (PullKind.Wipes, "Wipes", "Wipes"),
        (PullKind.Clears, "Clears", "Clears"), (PullKind.Corrected, "Set by you", "Set by you"),
    ];

    private sealed record Seated(int Id, string Name, bool Me, bool AtFault, uint Job)
    {
        public string Shown => RaidRecordWindow.Shown(Name, Me) + Tag(Me, Job);
    }

    private sealed record PullRow(DateTimeOffset Start, uint Territory, double Length, PullEnd End, string Mechanic, bool Certain, bool Corrected, string JudgedBy, List<Seated> Party)
    {
        public bool Is((DateTimeOffset Start, uint Territory)? key) => key == (Start, Territory);
    }

    // What the view was read for. Duty filters every list; the rest only the pulls.
    private sealed record Question(int Revision, PullFilter Filter, (DateTimeOffset Start, uint Territory)? Pull, bool HideNames, string? DmuStrategy, string? FruStrategy)
    {
        public string? Strategy(uint duty) => duty == ReviewDuties.DancingMad ? DmuStrategy : duty == ReviewDuties.FuturesRewritten ? FruStrategy : null;
    }

    private sealed record View(List<PersonRow> People, PersonStats? Person, List<PullRow> Pulls, int Matching, int AllPulls, int AllPeople, List<uint> Duties, List<string> Mechanics, PullDetail? Detail, Practice? Practice);

    private readonly RaidRecord record;
    private readonly Action hide;
    private View view = new([], null, [], 0, 0, 0, [], [], null, null);
    private Question? answered;
    private PullFilter filter = new();
    private (DateTimeOffset Start, uint Territory)? open;
    private ((DateTimeOffset, uint) Pull, bool There)? log;
    private string search = "";

    // The ID is the key the size is saved under: a new one gives everybody a changed default size.
    public RaidRecordWindow(RaidRecord record, Action hide) : base("Raid Record###FluffySimRaidRecordWide")
    {
        this.record = record;
        this.hide = hide;
        Size = new Vector2(1000, 760);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(480, 280), MaximumSize = new Vector2(float.MaxValue, float.MaxValue) };
    }

    // With names hidden for a stream, initials keep the list usable for whoever knows the people.
    public static string Shown(string name, bool me)
        => me || !Plugin.Config.PostmortemHideNames ? name : string.Join(' ', name.Split('@')[0].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => $"{w[0]}."));

    internal static string Tag(bool me, uint job) => me ? " (you)" : PlayerNames.JobIfKnown(job) is { Length: > 0 } known ? $" ({known})" : "";

    public override void Draw()
    {
        Refresh();
        if (record.Store.Problem is { Length: > 0 } problem) Wrapped(MultiplayerUi.BadColor, problem);
        if (!ImGui.BeginTabBar("##record")) return;
        if (ImGui.BeginTabItem("People"))
        {
            if (filter.Person != null) DrawPerson();
            else DrawPeople();
            ImGui.EndTabItem();
        }
        if (ImGui.BeginTabItem("Pulls"))
        {
            if (filter.Person != null) Show(null);
            DrawPulls();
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
        var now = new Question(record.Store.Revision, filter, open, Plugin.Config.PostmortemHideNames,
            record.Settings.Saved(ReviewDuties.DancingMad), record.Settings.Saved(ReviewDuties.FuturesRewritten));
        if (now != answered && record.Store.TryRead(b => Read(b, now), out var next)) (view, answered) = (next, now);
    }

    private static View Read(RecordBook book, Question asked)
    {
        var filter = asked.Filter;
        var person = filter.Person is { } id ? book.Get(id) : null;
        var names = book.People.ToDictionary(p => p.Id);
        var theirs = book.Pulls.Where(new PullFilter(filter.Person).Matches).ToList();
        var matching = theirs.Where(filter.Matches).OrderByDescending(p => p.Start).ToList();
        var rows = matching.Take(ShownPulls).Select(p => new PullRow(p.Start, p.Territory, p.Length, p.End, p.Mechanic, p.Certain, p.Correction != null, p.JudgedBy,
            p.Party.Where(names.ContainsKey).Select(x => new Seated(x, names[x].FullName, names[x].Me, p.Fault.People.Contains(x), p.Jobs.GetValueOrDefault(x))).ToList())).ToList();
        var opened = book.Pulls.FirstOrDefault(p => asked.Pull == (p.Start, p.Territory));
        var detail = opened?.Detail?.WithNames(x => names.TryGetValue(x, out var who) ? Shown(who.Name == "" ? who.FullName : who.Name, who.Me) : "someone",
            x => names.TryGetValue(x, out var who) ? Tag(who.Me, opened.Jobs.GetValueOrDefault(x)) : "");
        return new(PersonRow.All(book, filter.Duty), person == null ? null : PersonStats.Of(book, person), rows, matching.Count, book.Pulls.Count, book.People.Count(p => !p.Me),
            theirs.Select(p => p.Territory).Distinct().Order().ToList(),
            theirs.Where(p => p.End == PullEnd.Wipe && p.Mechanic != "" && (filter.Duty == null || p.Territory == filter.Duty)).GroupBy(p => p.Mechanic).OrderByDescending(g => g.Count()).Select(g => g.Key).ToList(),
            detail, Practice.For(book, asked.Strategy, PracticeTip.Practisable));
    }

    private void Show(int? person)
    {
        filter = new(person, filter.Duty);
        open = null;
    }

    private void DrawDutyFilter(float width)
    {
        ImGui.SetNextItemWidth(width);
        if (!ImGui.BeginCombo("##duty", filter.Duty is { } picked ? RaidRecord.Duty(picked) : "All duties")) return;
        if (ImGui.Selectable("All duties", filter.Duty == null)) filter = filter with { Duty = null, Mechanic = null };
        foreach (var duty in view.Duties)
            if (ImGui.Selectable($"{RaidRecord.Duty(duty)}##{duty}", filter.Duty == duty)) filter = filter with { Duty = duty, Mechanic = null };
        ImGui.EndCombo();
    }

    private void DrawFilters()
    {
        var width = (ImGui.GetContentRegionAvail().X - 2 * ImGui.GetStyle().ItemSpacing.X) / 3;
        DrawDutyFilter(width);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(width);
        string Name((PullKind, string Everyone, string Person) k) => filter.Person == null ? k.Everyone : k.Person;
        if (ImGui.BeginCombo("##kind", Name(Kinds.First(k => k.Kind == filter.Kind))))
        {
            foreach (var kind in Kinds)
                if (ImGui.Selectable(Name(kind), filter.Kind == kind.Kind)) filter = filter with { Kind = kind.Kind };
            ImGui.EndCombo();
        }
        ImGui.SameLine();
        ImGui.SetNextItemWidth(width);
        if (!ImGui.BeginCombo("##mechanic", filter.Mechanic ?? "Any mechanic")) return;
        if (ImGui.Selectable("Any mechanic", filter.Mechanic == null)) filter = filter with { Mechanic = null };
        foreach (var mechanic in view.Mechanics)
            if (ImGui.Selectable(mechanic, filter.Mechanic == mechanic)) filter = filter with { Mechanic = mechanic };
        ImGui.EndCombo();
    }

    private void DrawPeople()
    {
        FluffinessNote.Draw();
        if (view.Practice is { Pulls: > 0 } practice) PracticeTip.Draw(practice, record.Settings.Role);
        DrawDutyFilter(ImGui.GetContentRegionAvail().X * 0.4f);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(-1);
        ImGui.InputTextWithHint("##search", "Search by name or world", ref search, 64);
        if (view.AllPulls == 0)
        {
            ImGui.TextWrapped("Nobody is on record yet. Everyone in your next real pull of a duty the wipe review supports is added. Older logs can be read in Options.");
            return;
        }
        if (!ImGui.BeginTable("##people", 5, ImGuiTableFlags.RowBg | ImGuiTableFlags.ScrollY | ImGuiTableFlags.BordersInnerV)) return;
        ImGui.TableSetupScrollFreeze(0, 1);
        ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthStretch);
        foreach (var column in new[] { "Pulls", "Fluffiness", "Blamed for", "Last" }) ImGui.TableSetupColumn(column, ImGuiTableColumnFlags.WidthFixed);
        ImGui.TableHeadersRow();
        foreach (var row in view.People)
        {
            if (search != "" && !row.Name.Contains(search, StringComparison.OrdinalIgnoreCase)) continue;
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            if (ImGui.Selectable($"{Shown(row.Name, row.Me)}{(row.Me ? " (you)" : "")}##{row.Id}", false, ImGuiSelectableFlags.SpanAllColumns)) Show(row.Id);
            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"{row.Pulls}");
            ImGui.TableNextColumn();
            FluffinessCard.Cell(Shown(row.Name, row.Me), row.Rating, row.Overall, row.ByDuty);
            ImGui.TableNextColumn();
            ImGui.TextUnformatted($"{row.BlamedFor}");
            ImGui.TableNextColumn();
            ImGui.TextUnformatted(RecordText.Day(row.Last));
        }
        ImGui.EndTable();
    }

    private void DrawPerson()
    {
        if (ImGui.Button("Back"))
        {
            Show(null);
            return;
        }
        if (answered?.Filter.Person != filter.Person) return;
        if (view.Person is not { } person)
        {
            Show(null);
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
                    Show(null);
                    ImGui.CloseCurrentPopup();
                }
                ImGui.EndPopup();
            }
        }
        var first = true;
        foreach (var line in RecordText.Lines(person, RaidRecord.Duty))
        {
            var text = first ? line.Replace(person.Name, Shown(person.Name, person.Me), StringComparison.Ordinal) : line;
            if (line == RecordText.Fluffiness(person.Rating) && FluffinessColors.Of(person.Rating) is { } color) Wrapped(color, text);
            else ImGui.TextWrapped(text);
            first = false;
        }
        ImGui.TextDisabled(RecordText.Behind(person));
        ImGui.Separator();
        DrawPulls();
    }

    private void DrawPulls()
    {
        DrawFilters();
        if (answered?.Filter.Person != filter.Person) return;
        if (view.Pulls.Count == 0)
        {
            ImGui.TextDisabled("No pulls match.");
            return;
        }
        ImGui.TextDisabled($"{RecordText.Count(view.Matching, "pull")}{(view.Matching > ShownPulls ? $", the newest {ShownPulls} shown" : "")}. Click one for its details.");
        var picked = view.Pulls.FirstOrDefault(p => p.Is(open));
        var height = picked == null ? 0 : ImGui.GetContentRegionAvail().Y * 0.5f;
        if (ImGui.BeginTable("##pulls", 5, ImGuiTableFlags.RowBg | ImGuiTableFlags.ScrollY | ImGuiTableFlags.BordersInnerV, new Vector2(0, height)))
        {
            ImGui.TableSetupScrollFreeze(0, 1);
            ImGui.TableSetupColumn("Pull", ImGuiTableColumnFlags.WidthFixed);
            foreach (var column in new[] { "Duty", "What ended it", "Blamed on" }) ImGui.TableSetupColumn(column, ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn("##change", ImGuiTableColumnFlags.WidthFixed);
            ImGui.TableHeadersRow();
            foreach (var pull in view.Pulls) DrawRow(pull);
            ImGui.EndTable();
        }
        if (picked == null) return;
        if (ImGui.BeginChild("##detail", Vector2.Zero, true)) DrawDetail(picked);
        ImGui.EndChild();
    }

    private void DrawRow(PullRow pull)
    {
        ImGui.PushID($"{pull.Start.UtcTicks}/{pull.Territory}");
        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        if (ImGui.Selectable($"{pull.Start.LocalDateTime:yyyy-MM-dd HH:mm}  {ReportText.Clock(pull.Length)}", pull.Is(open), ImGuiSelectableFlags.SpanAllColumns | ImGuiSelectableFlags.AllowItemOverlap))
            open = pull.Is(open) ? null : (pull.Start, pull.Territory);
        ImGui.TableNextColumn();
        ImGui.TextWrapped(RaidRecord.Duty(pull.Territory));
        ImGui.TableNextColumn();
        ImGui.TextWrapped(Ending(pull));
        ImGui.TableNextColumn();
        if (pull.End == PullEnd.Wipe) ImGui.TextWrapped(BlamedOn(pull));
        ImGui.TableNextColumn();
        if (pull.End == PullEnd.Wipe) DrawCorrection(pull, filter.Person);
        ImGui.PopID();
    }

    private static string Ending(PullRow pull) => pull.End == PullEnd.Clear ? "Cleared" : pull.Mechanic == "" ? "Not certain" : pull.Mechanic;

    private static string BlamedOn(PullRow pull)
    {
        var fault = pull.Party.Where(p => p.AtFault).Select(p => p.Shown).ToList();
        return $"{(fault.Count == 0 ? "Nobody" : string.Join(", ", fault))}{(pull.Corrected ? " (set by you)" : fault.Count > 0 && !pull.Certain ? " (likely)" : "")}";
    }

    private void DrawDetail(PullRow pull)
    {
        if (answered?.Pull != open) return;
        ImGui.TextDisabled($"{RaidRecord.Duty(pull.Territory)} · {pull.Start.LocalDateTime:yyyy-MM-dd HH:mm} · {ReportText.Clock(pull.Length)}{(view.Detail is { Phase: not "" } known ? $" · {known.Phase}" : "")}");
        if (view.Detail is not { } detail)
        {
            var key = (pull.Start, pull.Territory);
            if (log?.Pull != key) log = (key, record.HasLogOf(pull.Start));
            ImGui.TextWrapped(log.Value.There
                ? "This pull was recorded before details were kept. Its log is still in the folder: Options, Read older logs adds them."
                : "This pull was recorded before details were kept, and its log is no longer in the wipe review's log folder, so they can't be added.");
            return;
        }
        if (detail.When != "") ImGui.TextDisabled(detail.When);
        ImGui.TextWrapped(detail.Headline);
        if (pull.Corrected) Wrapped(MultiplayerUi.WarnColor, $"You set who is to blame: {BlamedOn(pull)}. The text is FluffySim's own review.");
        Paragraph("What should have happened", detail.Expected);
        Steps("How it ended", detail.Chain);
        Paragraph("May have started earlier (not certain)", detail.Earlier);
        Steps("Who died to what", detail.Deaths);
        Steps("Also went wrong", detail.Others);
        Steps("What the log shows", detail.Evidence);
        ImGui.Spacing();
        ImGui.TextDisabled($"In the party: {string.Join(", ", pull.Party.Select(p => p.Shown))}. Judged by FluffySim {pull.JudgedBy}.");
    }

    private static void Paragraph(string title, string text)
    {
        if (text == "") return;
        ImGui.Spacing();
        ImGui.TextDisabled(title);
        ImGui.TextWrapped(text);
    }

    private static void Steps(string title, IReadOnlyList<ReportStep> steps)
    {
        if (steps.Count == 0) return;
        ImGui.Spacing();
        ImGui.TextDisabled(title);
        foreach (var step in steps) ImGui.TextWrapped($"{ReportText.Clock(step.T)}  {step.Text}");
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
        ImGui.TextDisabled("Who is to blame for this wipe?");
        foreach (var seat in pull.Party)
        {
            var at = seat.AtFault;
            if (ImGui.Checkbox($"{seat.Shown}##{seat.Id}", ref at))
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
        if (ImGui.Checkbox("Show it beside an open Party Finder listing for a duty the wipe review reads", ref finder))
        {
            config.RaidRecordInPartyFinder = finder;
            config.Save();
        }

        ImGui.TextWrapped($"Fluffiness says how reliably somebody gets through mechanics. It compares how often somebody was blamed with how often an average person on your record would have been. {Rating.Average} is average, and every 200 points mean about half or twice the blame. It covers only what the wipe review can judge; wipes nobody is blamed for cost nobody anything. A clear earns the most, and a one-pull clear a little extra. A question mark means fewer than {Rating.SettledPulls} pulls, and differences under 100 points say little. Hover over a number in the list of people to see it duty by duty.");
        foreach (var (from, color) in FluffinessColors.Scale)
        {
            if (from > 0) ImGui.SameLine();
            ImGui.TextColored(color, from == 0 ? $"under {FluffinessColors.Scale[1].From}" : $"{from}+");
        }

        ImGui.Separator();
        DrawImport();
        ImGui.Separator();
        if (ImGui.Button("Hide this and the wipe review")) hide();
        ImGui.SameLine();
        ImGui.TextWrapped("Nothing is read, recorded or said in chat while they are hidden. What is on record stays on this computer, and the code brings everything back.");
        ImGui.Separator();
        ImGui.TextUnformatted($"{RecordText.Count(view.AllPulls, "pull")} and {view.AllPeople} other people on record.");
        if (ImGui.Button("Forget everyone...")) ImGui.OpenPopup("##everyone");
        if (!ImGui.BeginPopup("##everyone")) return;
        ImGui.TextUnformatted("Deletes the whole record and all your corrections. This cannot be undone.");
        ImGui.TextUnformatted("Copies of the record that were set aside because they could not be read are deleted too.");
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
        ImGui.TextWrapped("Goes through the wipe review's log folder. Pulls already on record are not counted twice, but get the newest verdict and its details. Large folders take several minutes.");
        if (import.Progress is not { Finished: true } done) return;
        if (done.Error != null) Wrapped(MultiplayerUi.WarnColor, done.Error);
        ImGui.TextUnformatted($"{RecordText.Count(done.Added, "new pull")}, {done.Updated} judged again{(done.Removed > 0 ? $", {RecordText.Count(done.Removed, "simulated pull")} removed" : "")}.");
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
