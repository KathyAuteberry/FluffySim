using System.Globalization;
using System.Text;

namespace AnoMech.Multiplayer;

// What a chat line may hold: plain, visible characters.
public static class ChatText
{
    // In UTF-16 units, as a string's Length counts them.
    public const int MaxLength = 200;

    // Cut to MaxLength; "" when nothing visible is left.
    public static string Clean(string? text) => Clean(text, MaxLength);

    public static bool IsTooLong(string? text) => Clean(text, MaxLength + 1).Length > MaxLength;

    // Private-use characters are the game's own icons, which could pass for a seat or a job. Format
    // characters hide text or turn its direction around. Neither the control characters that open
    // and close the game's payloads nor half a surrogate pair gets through.
    internal static string Clean(string? text, int max)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var clean = new StringBuilder();
        var space = false;
        foreach (var rune in text.EnumerateRunes())
        {
            if (Rune.IsWhiteSpace(rune))
            {
                space = clean.Length > 0;
                continue;
            }
            if (rune == Rune.ReplacementChar || Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format
                or UnicodeCategory.PrivateUse or UnicodeCategory.Surrogate or UnicodeCategory.OtherNotAssigned) continue;
            if (clean.Length + (space ? 1 : 0) + rune.Utf16SequenceLength > max) break;
            if (space) clean.Append(' ');
            space = false;
            clean.Append(rune.ToString());
        }
        return clean.ToString();
    }
}
