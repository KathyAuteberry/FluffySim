using System.Globalization;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Tests;

// The game's own party signs the fake client holds now, replayed from the sign packets it received.
internal static class NativeSigns
{
    private const string Marking = "0x1F6";

    public static IReadOnlyDictionary<Sign, uint> Current() => Current(((FakeBattleCharas)Natives.BattleCharas).Timeline);

    public static IReadOnlyDictionary<Sign, uint> Current(SimTimeline timeline)
    {
        var signs = new Dictionary<Sign, uint>();
        foreach (var row in timeline.Rows)
        {
            if (row["kind"] != "ac_target" || row["id"] != Marking) continue;
            var first = row["p"].Split(',')[0];
            var sign = (Sign)(first.Length == 0 ? 0 : uint.Parse(first[2..], NumberStyles.HexNumber));
            if (row["target"].Length == 0) signs.Remove(sign);
            else signs[sign] = uint.Parse(row["target"], NumberStyles.HexNumber);
        }
        return signs;
    }

    public static IReadOnlyDictionary<Sign, SimCharacter> Bearers(SimWorld world)
    {
        var characters = world.Party.AllMembers().Cast<SimCharacter>().Concat(world.Children.OfType<SimEnemy>()).ToList();
        return Current()
            .Select(sign => (sign.Key, Bearer: characters.FirstOrDefault(c => c.GameObjectId.ObjectId == sign.Value)))
            .Where(sign => sign.Bearer != null)
            .ToDictionary(sign => sign.Key, sign => sign.Bearer!);
    }

    public static IReadOnlyDictionary<Sign, PartyRole> Roles(SimWorld world) => Bearers(world)
        .Where(sign => sign.Value is ISimPartyMember)
        .ToDictionary(sign => sign.Key, sign => ((ISimPartyMember)sign.Value).Role);
}
