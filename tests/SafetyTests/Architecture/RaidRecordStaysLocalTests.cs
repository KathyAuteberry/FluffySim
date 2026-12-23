using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit;
using Assert = Xunit.Assert;

namespace AnoMech.SafetyTests.Architecture;

// The raid record tells its reader that nothing in it is ever uploaded or shared. A failure here means
// that promise may no longer be true: change the code, or the text in FluffinessNote.
public class RaidRecordStaysLocalTests
{
    private const string Record = "AnoMech.Postmortem.Stats";
    private const string File = "raid-record.json";

    private static readonly string[] Windows =
        ["RaidRecordWindow", "PartyFinderRecordWindow", "FluffinessCard", "FluffinessColors", "FluffinessNote", "PracticeTip"];

    private static readonly string[] Allowed =
    [
        // Opens and closes the record and its windows.
        "AnoMech.Windows.WipeReviewFeature::",
        // Notes down one pull for the record to take in; it can't see what is already there.
        "AnoMech.Postmortem.Live.PullFeed::Report",
    ];

    // Everything that can carry something off this computer or into a chat others read.
    private static readonly Regex WayOut = new(@"^System\.Net\.|^System\.Diagnostics\.Process::|^AnoMech\.(Multiplayer|Relay)\b|PartyChat|ProcessChatBox|ClipboardText|::OpenLink$");

    private static bool Ours(TypeDefinition type)
    {
        var top = PluginIL.TopLevel(type);
        return top.Namespace == Record || (top.Namespace == "AnoMech.Windows" && Windows.Contains(top.Name));
    }

    private static void ForEachBuild(Func<PluginIL, IEnumerable<string>> rule)
    {
        var failures = PluginIL.Builds.SelectMany(b => rule(b).Select(f => $"[{b}] {f}")).Distinct().ToList();
        Assert.True(failures.Count == 0, string.Join("\n", failures));
    }

    [Fact]
    public void NothingInTheRecordCanSendAnything() => ForEachBuild(il =>
        il.Calls().Where(c => Ours(c.Method.DeclaringType) && WayOut.IsMatch(PluginIL.Name(c.Callee)))
            .Select(c => $"{PluginIL.Owner(c.Method)} calls {PluginIL.Name(c.Callee)}."));

    [Fact]
    public void NothingElseReadsTheRecord() => ForEachBuild(il =>
        il.Calls().Where(c => !Ours(c.Method.DeclaringType) && c.Callee.DeclaringType.GetElementType().FullName.StartsWith(Record + "."))
            .Select(c => (Owner: PluginIL.Owner(c.Method), Callee: PluginIL.Name(c.Callee)))
            .Where(c => !Allowed.Any(c.Owner.StartsWith))
            .Select(c => $"{c.Owner} calls {c.Callee}. If it can't pass anything on, allow it here with the reason."));

    [Fact]
    public void OnlyTheRecordKnowsItsFile() => ForEachBuild(il =>
    {
        var owners = il.Methods.Where(m => m.Body.Instructions.Any(i => i.OpCode.Code == Code.Ldstr && ((string)i.Operand).Contains(File))).ToList();
        return owners.Count == 0 ? [$"nothing names {File} any more; if it was renamed, update this rule."]
            : owners.Where(m => !Ours(m.DeclaringType)).Select(m => $"{PluginIL.Owner(m)} names {File}.");
    });

    // The rules above would pass on anything if they stopped recognising a way out.
    [Fact]
    public void TheKnownWaysOutAreRecognised() => ForEachBuild(il =>
        new[] { "AnoMech.Windows.PostmortemWindow", "AnoMech.Multiplayer.RelayClient" }
            .Where(t => !il.Calls().Any(c => PluginIL.TypeName(PluginIL.TopLevel(c.Method.DeclaringType)) == t && WayOut.IsMatch(PluginIL.Name(c.Callee))))
            .Select(t => $"{t} no longer sends or copies anything by a name this rule knows."));
}
