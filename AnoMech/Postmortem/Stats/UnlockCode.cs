using System;
using System.Security.Cryptography;
using System.Text;

namespace AnoMech.Postmortem.Stats;

// The raid record stays out of sight until its code has been typed. Only the hash belongs in this repository.
internal static class UnlockCode
{
    private const string Hash = "ae4a39500e2b2f6776b20609bf5c1d8a115e6ff20ed0b790bdc31f9ef1ace402";

    public static bool Matches(string typed) => Matches(typed, Hash);

    internal static bool Matches(string typed, string hash) => HashOf(typed).Equals(hash, StringComparison.OrdinalIgnoreCase);

    internal static string HashOf(string typed) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"FluffySim:{typed.Trim().ToLowerInvariant()}")));
}
