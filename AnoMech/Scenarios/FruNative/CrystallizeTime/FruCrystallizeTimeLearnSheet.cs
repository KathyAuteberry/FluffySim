using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Fru.FruConstants;
using static AnoMech.Scenarios.FruNative.CrystallizeTime.FruCrystallizeTimeState;

namespace AnoMech.Scenarios.FruNative.CrystallizeTime;

public static class FruCrystallizeTimeLearnSheet
{
    public const float SpellsAt = 25.9f;
    public const float DarkWaterAt = 23.9f;
    public const float UnholyDarknessAt = 28.8f;
    public const float SpiritTakerAt = 48.5f;
    public const float RewindAt = 52.8f;

    private static readonly string[] Columns = ["Mechanic", "Your debuff", "Means"];

    public static LearnSheet Build(FruCrystallizeTimeState state, PartyRole role)
    {
        var debuff = state.Debuff(role);
        var (status, name, at, means) = debuff switch
        {
            CrystallizeDebuff.RedAero => (StatusId.DarkAeroWaiting, "Dark Aero III", SpellsAt, "Knocks back everyone near you"),
            CrystallizeDebuff.BlueEruption => (StatusId.DarkEruptionWaiting, "Dark Eruption", SpellsAt, "A circle on you: keep it off the others"),
            CrystallizeDebuff.BlueWater => (StatusId.DarkWaterWaiting, "Dark Water III", DarkWaterAt, "A stack on you: share it"),
            CrystallizeDebuff.BlueDarkness => (StatusId.UnholyDarknessWaiting, "Unholy Darkness", UnholyDarknessAt, "A stack on you: share it"),
            _ => (StatusId.DarkBlizzardWaiting, "Dark Blizzard III", SpellsAt, "A donut on you, safe right next to you"),
        };
        var cleanse = IsRed(debuff)
            ? new LearnSheetRow(DebuffsAt, debuff == CrystallizeDebuff.RedIce ? RedIceCleanseBy : CleanseBy, StatusId.Wyrmclaw,
                ["Cleanse", "Wyrmclaw", "Touch a dragon head before it runs out"])
            : new LearnSheetRow(DebuffsAt, CleanseBy, StatusId.Wyrmfang,
                ["Cleanse", "Wyrmfang", "Step in a dragon's puddle before it runs out"]);
        var rows = new List<LearnSheetRow>
        {
            new(DebuffsAt, at, status, ["Crystallize Time", name, means]),
            cleanse,
            new(DebuffsAt, ReturnSavedAt, StatusId.CrystallizeReturnWaiting, ["Return", "Return", "Saves where you stand; the rewind puts you back there"]),
            new(ReturnSavedAt, SpiritTakerAt, 0, ["Spirit Taker", "None", "Spread: it jumps on one player and hits around them"]),
        };
        return new LearnSheet(Columns, rows.OrderBy(r => r.ResolvesAt).ToList());
    }
}
