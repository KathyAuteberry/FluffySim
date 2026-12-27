using AnoMech.Core.SimObjects;

namespace AnoMech.Core.UserActions;

internal static class PracticeDefensiveActions
{
    public const uint Rampart = 7531;
    public const uint Reprisal = 7535;
    // Each tank's short, single-hit mitigation: Holy Sheltron, Bloodwhetting, The Blackest Night, Heart of Corundum.
    public static uint ShortTankMitigation(uint job) => job switch { 19 => 25746, 21 => 25751, 32 => 7393, 37 => 25758, _ => 0 };
    public static float ShortTankMitigationRecast(uint job) => job switch { 19 => 5f, 21 => 25f, 32 => 15f, 37 => 25f, _ => 0f };
    // Each tank's 40% cooldown: Guardian, Damnation, Shadowed Vigil, Great Nebula.
    public static uint BigTankMitigation(uint job) => job switch { 19 => 36920, 21 => 36923, 32 => 36927, 37 => 36935, _ => 0 };
    public static uint TankAction(uint job) => job switch { 19 => 30, 21 => 43, 32 => 3638, 37 => 16152, _ => 0 };
    public static bool IsSupported(uint action) => Status(action) != 0;
    private static int Status(uint action) => action switch { 30 => 82, 43 => 409, 3638 => 810, 16152 => 1836, 7548 => 1209, 7559 => 160, _ => 0 };
    public static bool Apply(SimCharacter? player, uint action)
    {
        if (player is null) return false;
        var status = Status(action);
        if (status == 0) return false;
        player.AddStatus((ushort)status, action is 7548 or 7559 ? 6f : 10f);
        return true;
    }
}
