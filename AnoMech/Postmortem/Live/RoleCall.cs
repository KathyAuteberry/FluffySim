using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using AnoMech.Core.Game.Party;

namespace AnoMech.Postmortem.Live;

// Reads a chat message that does nothing but claim a role. Anything else in it, a second role or a
// question mark included, could mean something different, so it counts as no claim.
public static partial class RoleCall
{
    public static readonly IReadOnlyList<string> Labels = ["MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4"];

    public static string Label(PartyRole role) => Labels[(int)role];

    public static PartyRole? Read(string message)
    {
        if (Claim().Match(StrategyTerms.Plain(message).Trim()) is not { Success: true } claim) return null;
        var name = claim.Groups[1].Value;
        for (var i = 0; i < Labels.Count; i++)
            if (Labels[i] == (name == "OT" ? "ST" : name)) return (PartyRole)i;
        return null;
    }

    public static bool Fits(PartyRole role, uint job) => SeatResolver.Fits(new() { Id = 0, Name = "", Job = job }, role);

    // For a sender without a link, which only the player's own messages have. The game puts symbols such as the
    // party number around the name, and other plugins add text of their own, such as the job.
    public static bool IsOwnName(string sender, string me)
    {
        if (me.Length == 0) return false;
        var text = string.Concat(sender.Select(c => char.GetUnicodeCategory(c) == UnicodeCategory.PrivateUse ? ' ' : c));
        for (var at = text.IndexOf(me, StringComparison.Ordinal); at >= 0; at = text.IndexOf(me, at + 1, StringComparison.Ordinal))
            if ((at == 0 || !InName(text[at - 1])) && (at + me.Length == text.Length || !InName(text[at + me.Length]))) return true;
        return false;
    }

    private static bool InName(char c) => char.IsLetter(c) || c is '\'' or '-';

    // Katakana only, since Plain has turned hiragana into it.
    [GeneratedRegex(@"^(MT|ST|OT|H[12]|D[1-4])\s*(?:デス|デオ願イシマス|オ願イシマス|デイキマス|デ行キマス|イキマス|行キマス|ヤリマス|デ)?[\s、。!]*(?:ヨロシクオ願イシマス|ヨロシク)?[\s。.!~]*$", RegexOptions.CultureInvariant)]
    private static partial Regex Claim();
}
