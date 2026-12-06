using System.Collections.Generic;

namespace AnoMech.Scenarios.FruNative.CrystallizeTime;

// User-forced rolls for FruCrystallizeTimeState; null leaves a field randomized.
public sealed class FruCrystallizeTimeStateOverrides
{
    // The player gets one of these.
    public IReadOnlyList<CrystallizeDebuff>? PlayerDebuffs { get; set; }

    public bool RequireTankMitigation { get; set; }

    public bool? SlowNorthwest { get; set; }
    public CrystallizeCorner? Corner { get; set; }
}
