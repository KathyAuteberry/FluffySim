namespace AnoMech.Multiplayer;

// The server multiplayer uses unless the player picks their own in Settings. Dialed as wss://
// outright: it serves TLS, so the unencrypted fallback a bare address gets could only downgrade it.
public static class DefaultRelay
{
    public const string Name = "FluffySim Default Server";
    public const string Address = "mp.fluffysim.net";
    public const string Url = "wss://" + Address;
    public const string Location = "Japan";
}
