using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Scenarios;

public sealed record ScenarioSidebarSection(string Title, IReadOnlyList<IZone> Zones)
{
    private const uint AlexanderTerritory = 887;

    internal static IReadOnlyList<ScenarioSidebarSection> Build(IReadOnlyList<IZone> zones)
    {
        var ordered = zones.OrderByDescending(ReleasePatch).ToArray();
        return
        [
            new("FluffySim Native", ordered.Where(IsNative).ToArray()),
            new("Upstream", ordered.Where(zone => !IsNative(zone)).ToArray()),
        ];
    }

    private static bool IsNative(IZone zone)
        => zone is Fru.FruZone or Dsr.DsrZone or Dmu.DmuZone or TopNative.TopNativeZone || zone.TerritoryId == AlexanderTerritory;

    private static int ReleasePatch(IZone zone) => zone switch
    {
        Umad.UmadZone or Dmu.DmuZone => 751,
        Fru.FruZone or Fru.Upstream.FruZone => 711,
        Top.TopZone or TopNative.TopNativeZone => 631,
        Dsr.DsrZone => 611,
        { TerritoryId: AlexanderTerritory } => 511,
        Uwu.UwuZone or Uwu.UwuNativeZone => 431,
        Ucob.UcobZone => 411,
        _ => 0,
    };
}
