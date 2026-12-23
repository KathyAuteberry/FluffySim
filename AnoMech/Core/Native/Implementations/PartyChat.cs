using System;
using System.Text;
using AnoMech.Core.Native.Interfaces;
using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Client.UI;

namespace AnoMech.Core.Native.Implementations;

// The only place the plugin talks in chat. Call it for the player's own click, never on its own.
internal static unsafe class PartyChat
{
    private const int MaxBytes = 500;
    private const long PauseMs = 1000;

    private static long lastSent = -PauseMs;

    // In a simulated zone the real server knows nothing of what is on screen.
    public static bool Available => !Natives.Zone.IsActive && !ZoneControl.HoldsSends;

    public static bool Send(string text)
    {
        if (!Available || Environment.TickCount64 - lastSent < PauseMs || Line(text) is not { } line) return false;
        lastSent = Environment.TickCount64;
        var utf8 = Utf8String.FromString(line);
        try { UIModule.Instance()->ProcessChatBoxEntry(utf8); }
        finally { utf8->Dtor(true); }
        return true;
    }

    // One "/p" line the game accepts whole, or null when nothing is left to say.
    internal static string? Line(string text)
    {
        var clean = new StringBuilder();
        // Angle brackets would be read as placeholders such as <t> or <se.1>.
        foreach (var c in text) clean.Append(char.IsControl(c) || c is '<' or '>' ? ' ' : c);
        var words = string.Join(' ', clean.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (words.Length == 0) return null;
        var line = "/p " + words;
        if (Encoding.UTF8.GetByteCount(line) <= MaxBytes) return line;
        while (Encoding.UTF8.GetByteCount(line) > MaxBytes - 3)
            line = line.LastIndexOf(' ') is > 3 and var cut ? line[..cut] : line[..^(char.IsLowSurrogate(line[^1]) ? 2 : 1)];
        return line + "…";
    }
}
