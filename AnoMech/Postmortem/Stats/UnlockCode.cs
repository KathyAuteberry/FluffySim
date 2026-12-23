using System;
using System.Security.Cryptography;
using System.Text;

namespace AnoMech.Postmortem.Stats;

// The raid record stays out of sight until its code has been typed. Only the hash belongs in this repository.
internal static class UnlockCode
{
    private const string Hash = "6991640516fe94ba07d9656b1ae7f81e7058c918617e3b4bc8e38d55ce22302c";

    public static bool Matches(string typed) => Matches(typed, Hash);

    internal static bool Matches(string typed, string hash) => HashOf(typed).Equals(hash, StringComparison.OrdinalIgnoreCase);

    internal static string HashOf(string typed) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"FluffySim:{typed.Trim().ToLowerInvariant()}")));
}
