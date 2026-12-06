using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Top.TopConstants;

namespace AnoMech.Scenarios.TopNative.Delta;

public static class TopDeltaLearnSheet
{
    public const float TethersAt = 10.1f;
    public const float RealTethersAt = 28.1f;
    public const float MonitorsAt = 30.5f;
    public const float MonitorsFire = 40.5f;
    public const float RemoteTethersEnd = 47.5f;
    public const float HelloWorldAt = 54.1f;
    public const float LocalTethersEnd = 65.1f;

    private static readonly string[] Columns = ["Mechanic", "Your debuff", "Means"];

    public static LearnSheet Build(TopDeltaState state, PartyRole role)
    {
        var index = state.TetherOrder.ToList().IndexOf(role);
        var rows = new List<LearnSheetRow>
        {
            index < 4
                ? new(TethersAt, RemoteTethersEnd, StatusId.HWRemoteTether, ["Tether", "Remote (blue)", "Break it by moving far from your partner"])
                : new(TethersAt, LocalTethersEnd, StatusId.HWLocalTether, ["Tether", "Local (green)", "Break it by walking close to your partner"]),
        };
        if (index == state.NearWorldTetherIndex)
            rows.Add(new(TethersAt, HelloWorldAt, StatusId.HelloNearWorld, ["Hello World", "Hello, Near World", "Jumps on to the players nearest you"]));
        if (index == state.FarWorldTetherIndex)
            rows.Add(new(TethersAt, HelloWorldAt, StatusId.HelloDistantWorld, ["Hello World", "Hello, Distant World", "Jumps on to the players farthest from you"]));
        if (role == state.PlayerMonitorRole)
        {
            var right = state.PlayerMonitorSide == Side.Right;
            rows.Add(new(MonitorsAt, MonitorsFire, state.PlayerMonitorSide.MonitorDebuffId,
                ["Oversampled Wave Cannon", right ? "Monitor (right)" : "Monitor (left)", $"Fires out of your {(right ? "right" : "left")} side"]));
        }
        return new LearnSheet(Columns, rows.OrderBy(r => r.ResolvesAt).ToList());
    }
}
