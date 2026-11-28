using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Scenarios;

public sealed record ScenarioSidebarDuty(string Title, IReadOnlyList<IZone> Zones);

public sealed record ScenarioSidebarSection(string Title, IReadOnlyList<ScenarioSidebarDuty> Duties)
{
    private const uint AlexanderTerritory = 887;

    internal static IReadOnlyList<ScenarioSidebarSection> Build(IReadOnlyList<IZone> zones)
    {
        var ordered = zones.OrderByDescending(ReleasePatch).ToArray();
        return
        [
            new("FluffySim Native", DutiesOf(ordered.Where(zone => zone.IsFluffySimNative))),
            new("Upstream", DutiesOf(ordered.Where(zone => !zone.IsFluffySimNative))),
        ];
    }

    private static IReadOnlyList<ScenarioSidebarDuty> DutiesOf(IEnumerable<IZone> zones) =>
        zones.GroupBy(zone => zone.DisplayName)
            .Select(duty => new ScenarioSidebarDuty(duty.Key, duty.ToArray()))
            .ToArray();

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
