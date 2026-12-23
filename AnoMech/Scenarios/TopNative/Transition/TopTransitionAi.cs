using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.TopNative.Transition.TopTransitionScenario;

namespace AnoMech.Scenarios.TopNative.Transition;

public sealed class TopTransitionAi : IScenarioAi<TopTransitionState>, ILearnTexts
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";

    public static readonly PartyRole[] WestToEast =
    [
        PartyRole.RegenHealer, PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA,
        PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.ShieldHealer,
    ];

    private static readonly float[] PairBearings = [340f, 20f];
    private static readonly float[] SniperBearings = [270f, 215f, 145f, 90f];
    private const float Edge = 19f;
    private const float Inside = 16.3f;

    private TopTransitionState state = null!;
    private readonly Dictionary<PartyRole, float> home = [];

    public void Run(TopTransitionState stateParam, SimWorld world)
    {
        state = stateParam;
        AssignHomes();
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.5f, () => LineUpHorizontally(), jitter: 0.2f, deadline: DebuffsAt);
        ai.Move(DebuffsAt + 0.3f, () => TakeYourSpotAtTheEdge(), jitter: 0f, deadline: FirstRingHit(0, 0) - 0.3f);
        ai.Move(FirstRingHit(0, 2) - 1.5f, () => DuckInsideTheLastRing(), jitter: 0f, deadline: FirstRingHit(0, 2) - 0.2f);
        ai.Move(FirstRingHit(0, 2) + 0.25f, () => BackOutToTheEdge(), jitter: 0f, deadline: HelloWorldCast - 13.6f);
        ai.Move(HelloWorldCast - 13.5f, () => StandBesideTheSecondArms(), jitter: 0f, deadline: FirstRingHit(1, 1));
        ai.Move(FirstRingHit(1, 1) + 0.15f, () => DuckInsideTheFirstArms(), jitter: 0f, deadline: DebuffsAt + DebuffDuration - 0.1f, previewAt: HelloWorldCast - 13.4f);
    }

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["LineUpHorizontally"] = "Line up west to east: {where}",
        ["TakeYourSpotAtTheEdge"] = "Take your debuff spot at the edge: {where}",
        ["DuckInsideTheLastRing"] = "Duck inside before the last ring: {where}",
        ["BackOutToTheEdge"] = "Back out to the edge: {where}",
        ["StandBesideTheSecondArms"] = "Stand beside the second set of arms: {where}",
        ["DuckInsideTheFirstArms"] = "Duck inside beside the first arms: {where}",
    };

    public float ReachFor(string label) => label switch
    {
        "DuckInsideTheLastRing" => 1.25f,
        "BackOutToTheEdge" => 0.8f,
        "TakeYourSpotAtTheEdge" => 0.6f,
        "StandBesideTheSecondArms" or "DuckInsideTheFirstArms" => 0.5f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    private static float FirstRingHit(int repeater, int ring) => WaveRepeaterCasts[repeater] + RingOffsets[ring];

    private IAiMove TakeYourSpotAtTheEdge() => Each(r => Polar(home[r], Edge));
    private IAiMove DuckInsideTheLastRing() => Each(r => Polar(home[r], Inside));
    private IAiMove BackOutToTheEdge() => Each(r => Polar(home[r], Edge));
    private IAiMove StandBesideTheSecondArms() => Each(r => Polar(BesideSecondArms(home[r]), Edge));
    private IAiMove DuckInsideTheFirstArms() => Each(r => Polar(InsideFirstArms(home[r]), Inside));

    private void AssignHomes()
    {
        home.Clear();
        var highPowered = WestToEast.Where(r => state.Debuffs[r] == SniperDebuff.HighPowered).ToArray();
        var partners = WestToEast.Where(r => state.Debuffs[r] == SniperDebuff.None).ToArray();
        var snipers = WestToEast.Where(r => state.Debuffs[r] == SniperDebuff.Sniper).ToArray();
        for (var i = 0; i < 2; i++)
        {
            home[highPowered[i]] = PairBearings[i];
            home[partners[i]] = PairBearings[i];
        }
        for (var i = 0; i < 4; i++) home[snipers[i]] = SniperBearings[i];
    }

    private float BesideSecondArms(float bearing) => Beside(bearing, state.SecondArmsBearing, 22f);

    private float InsideFirstArms(float bearing) => Beside(bearing, state.FirstArmsBearing, 15f);

    private static float Beside(float bearing, Func<int, float> arms, float offset)
    {
        var nearest = Enumerable.Range(0, 3).Select(arms).OrderBy(a => MathF.Abs(Delta(a, bearing))).First();
        return nearest + MathF.Sign(Delta(nearest, bearing)) * offset;
    }

    private static float Delta(float from, float to) => ((to - from) % 360f + 540f) % 360f - 180f;

    private static IAiMove LineUpHorizontally()
        => Each(r => new Vector2(-10.5f + 3f * Array.IndexOf(WestToEast, r), 6f));

    private static IAiMove Each(Func<PartyRole, Vector2> spot)
    {
        var coords = new Vector2?[8];
        foreach (var role in WestToEast) coords[(int)role] = spot(role);
        return AiMove.Create(coords).NaturalOrder();
    }

    private static Vector2 Polar(float bearing, float radius)
    {
        var p = TopNativeConstants.Polar(bearing, radius);
        return new Vector2(p.X, p.Z);
    }
}
