namespace AnoMech.Multiplayer;

// Any player's name in a session, ours or off the wire. A web player picks theirs freely, so it may
// hold no more than a chat line may: a name stands beside those.
public static class PlayerName
{
    // In UTF-16 units: the game's 20 letters for both names, and the space between them.
    public const int MaxLength = 21;

    public static string Clean(string? name) => ChatText.Clean(name, MaxLength) is { Length: > 0 } clean ? clean : "Player";
}
