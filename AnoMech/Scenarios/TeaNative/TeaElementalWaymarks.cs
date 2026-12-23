using System.Collections.Generic;
using AnoMech.Core.Game;

namespace AnoMech.Scenarios.TeaNative;

public static class TeaElementalWaymarks
{
    public static IReadOnlyList<Waymark> Layout =>
    [
        new(WaymarkSlot.A, new(0, 0, -12)),
        new(WaymarkSlot.B, new(14, 0, 0)),
        new(WaymarkSlot.C, new(0, 0, 16)),
        new(WaymarkSlot.D, new(-16, 0, 0)),
        new(WaymarkSlot.One, new(-7.8f, 0, 7.8f)),
        new(WaymarkSlot.Two, new(0, 0, 7.8f)),
        new(WaymarkSlot.Three, new(7.8f, 0, 7.8f)),
        new(WaymarkSlot.Four, new(7.8f, 0, 0)),
    ];
}
