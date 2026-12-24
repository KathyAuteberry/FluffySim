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

    // The game puts its own symbols, such as the party number, in front of a sender's name.
    public static bool IsOwnName(string sender, string me)
        => me.Length > 0 && string.Concat(sender.Where(c => char.GetUnicodeCategory(c) != UnicodeCategory.PrivateUse)).Trim() == me;

    // Katakana only, since Plain has turned hiragana into it.
    [GeneratedRegex(@"^(MT|ST|OT|H[12]|D[1-4])\s*(?:デス|デオ願イシマス|オ願イシマス|デイキマス|デ行キマス|イキマス|行キマス|ヤリマス|デ)?[\s、。!]*(?:ヨロシクオ願イシマス|ヨロシク)?[\s。.!~]*$", RegexOptions.CultureInvariant)]
    private static partial Regex Claim();
}
