using System.Collections.Generic;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.DsrNative.Sanctity2;

// Whether the player carries a meteor and whether the knockback is theirs to take.
public static class DsrSanctity2LearnSheet
{
    private static readonly string[] Columns = ["Mechanic", "Yours", "Means"];

    public static LearnSheet Build(DsrSanctity2State state, PartyRole role)
    {
        var rows = new List<LearnSheetRow>();
        if (state.IsMeteor(role))
            rows.Add(new(0.2f, DsrSanctity2Timing.Meteor(6), 0, ["Meteors", "Targeted", "Lead the seven comets round the rim, one every 1.4s"]));
        rows.Add(state.TakesKnockback(role)
            ? new(8f, DsrSanctity2Timing.Knockback, 0, ["Knockback", "Yours to take", "Hold your spot and ride it into your second tower"])
            : new(8f, DsrSanctity2Timing.Knockback, 0, ["Knockback", "Not yours", "Arm's Length or Surecast before it lands"]));
        return new LearnSheet(Columns, rows);
    }
}
