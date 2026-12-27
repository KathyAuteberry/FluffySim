using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.FruNative;

internal static class FruBattleTalk
{
    private const uint NoActor = 0xE0000000;

    public static void Say(SimWorld world, uint line, uint speakerName, SimEnemy? speaker = null)
        => world.Map.DirectorUpdate(0x80000027U, line, 0x2U, speakerName, speaker?.EntityId ?? NoActor);
}
