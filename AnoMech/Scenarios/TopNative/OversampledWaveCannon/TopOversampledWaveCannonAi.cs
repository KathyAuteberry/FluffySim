using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.TopNative.OversampledWaveCannon.TopOversampledWaveCannonScenario;

namespace AnoMech.Scenarios.TopNative.OversampledWaveCannon;

public sealed class TopOversampledWaveCannonAi : IScenarioAi<TopOversampledWaveCannonState>, ILearnTexts
{
    public string Name => "Elemental – Astoh";
    public string Group => "Elemental";

    public static readonly PartyRole[] NorthToSouth =
    [
        PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MainTank, PartyRole.OffTank,
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
    ];

    private static readonly Vector2[] OthersWhenOmegaCleavesWest = [new(1.6f, -19f), new(-4f, 0f), new(-15.5f, 0f), new(2f, 10.5f), new(1.3f, 19f)];
    private static readonly Vector2[] MonitorsWhenOmegaCleavesWest = [new(9.4f, -11.5f), new(14f, -3.4f), new(13.5f, 6.8f)];
    private static readonly Vector2[] FireWhenOmegaCleavesWest = [new(0.9f, 0.1f), new(0.2f, -0.98f), new(0f, 1f)];

    private TopOversampledWaveCannonState state = null!;

    public void Run(TopOversampledWaveCannonState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);
        DescribeTheSpotFor(world.Party.PlayerRole);
        ai.Move(0.5f, () => LineUpNorthToSouth(), jitter: 0f, deadline: MonitorsAt - 0.1f);
        ai.Move(MonitorsAt + 0.6f, () => TakeYourAstohSpot(), jitter: 0f, deadline: WaveCannonCast + 5.4f);
        foreach (var at in new[] { WaveCannonCast + 5.5f, WaveCannonCast + 8.5f })
            world.Events.Add(at, () => FaceMonitorsAtTheirTargets(world));
    }

    private readonly Dictionary<string, string> learnTexts = new()
    {
        ["LineUpNorthToSouth"] = "Line up north to south: {where}",
    };

    public IReadOnlyDictionary<string, string> LearnTexts => learnTexts;

    private void DescribeTheSpotFor(PartyRole player)
    {
        var monitors = NorthToSouth.Where(state.Monitors.Contains).ToArray();
        var index = Array.IndexOf(monitors, player);
        if (index < 0)
        {
            learnTexts["TakeYourAstohSpot"] = "Take your spot to catch one monitor shot: {where}";
            return;
        }
        var fire = Mirrored(FireWhenOmegaCleavesWest[index]);
        var right = state.MonitorRight[player] ? fire : -fire;
        var facing = GuidanceText.Direction(new Vector3(right.Y, 0f, -right.X) * 10f);
        learnTexts["TakeYourAstohSpot"] = $"Monitor: take your spot {{where}} and face {facing}";
    }

    private float Mirror => state.OmegaCleavesEast ? -1f : 1f;

    private static IAiMove LineUpNorthToSouth()
    {
        var coords = new Vector2?[8];
        for (var i = 0; i < NorthToSouth.Length; i++) coords[(int)NorthToSouth[i]] = new Vector2(0f, -17.5f + 5f * i);
        return AiMove.Create(coords).NaturalOrder();
    }

    private IAiMove TakeYourAstohSpot()
    {
        var coords = new Vector2?[8];
        var others = NorthToSouth.Where(r => !state.Monitors.Contains(r)).ToArray();
        var monitors = NorthToSouth.Where(state.Monitors.Contains).ToArray();
        for (var i = 0; i < others.Length; i++) coords[(int)others[i]] = Mirrored(OthersWhenOmegaCleavesWest[i]);
        for (var i = 0; i < monitors.Length; i++) coords[(int)monitors[i]] = Mirrored(MonitorsWhenOmegaCleavesWest[i]);
        return AiMove.Create(coords).NaturalOrder();
    }

    private Vector2 Mirrored(Vector2 v) => v with { X = v.X * Mirror };

    private void FaceMonitorsAtTheirTargets(SimWorld world)
    {
        var monitors = NorthToSouth.Where(state.Monitors.Contains).ToArray();
        for (var i = 0; i < monitors.Length; i++)
        {
            if (world.Party.Get(monitors[i]) is not { } member || !world.Party.IsBotDriven(member)) continue;
            var fire = Mirrored(FireWhenOmegaCleavesWest[i]);
            var right = state.MonitorRight[monitors[i]] ? fire : -fire;
            member.TurnTo(MathF.Atan2(right.Y, -right.X));
        }
    }
}
