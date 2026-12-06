using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Scenarios.Uwu;

// FluffySim Native additions to the upstream type, kept here so the upstream file stays as upstream ships it.
public partial class UwuUtils
{
    // Adds Aetherially Charged stacks; returns true on the fourth, which wakes the boss (Awaken).
    public bool Charge(SimEnemy? enemy, int stacks = 1)
    {
        if (enemy == null || enemy.HasStatus(StatusId.Woken)) return false;
        var charged = (enemy.FindStatus(StatusId.AetheriallyCharged)?.Stacks ?? 0) + stacks;
        enemy.RemoveStatus(StatusId.AetheriallyCharged);
        if (charged >= 4) return true;
        enemy.AddStatus(StatusId.AetheriallyCharged, stacks: charged, overrideStacks: true);
        return false;
    }
}
