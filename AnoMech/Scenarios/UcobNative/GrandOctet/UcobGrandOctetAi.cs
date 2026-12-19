using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.SimObjects;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UcobNative.GrandOctet.UcobGrandOctetScenario;

namespace AnoMech.Scenarios.UcobNative.GrandOctet;

public sealed class UcobGrandOctetAi(bool tankLimitBreak) : UcobTrioAi<UcobGrandOctetState>, ILearnTexts
{
    private const float RunSpeed = 5.9f;
    private const float SprintSpeed = 7.6f;
    private const float StepSeconds = 0.25f;
    private const float RunInAt = MegaflareDiveAt + 0.15f;
    private const float LeaveNaelsLineAt = LunarDiveAt + 0.2f;
    private static readonly Vector2 TwintaniaLeft = new(-9f, -17f);
    private static readonly Vector2 TwintaniaRight = new(9f, -17f);
    private static readonly Vector2 TwintaniaSpot = new(0f, -RimRadius);
    private static readonly Vector2 StackOnTwintaniasRight = new(3f, -4f);
    private static readonly Vector2 AwayFromTheTowers = new(0f, 4f);
    private static readonly float[] Radii = [6f, 8f, 10f, 13f, 16f, 18.5f, 21f];
    private static readonly PartyRole[] TowerPriority = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, RegenHealer, ShieldHealer, OffTank, MainTank];

    public override string Name => tankLimitBreak ? "Elemental – Tuufless (tank LB3)" : "Elemental – Tuufless (no LB3)";

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["TankLimitBreakWhenTheTowersAppear"] = "Towers: tank LB3 ({action}) now, so it covers the Megaflare stack",
    };

    private sealed record Plan(float StartsAt, float DegreesPerSecond, float StopAfter, float StartRadius, float Radius)
    {
        public float TurnSeconds => MathF.Max(0.5f, MathF.Abs(Radius - StartRadius) / 3f);
    }

    private Plan plan = null!;

    protected override void Play()
    {
        plan = ChooseTheRunningPace();
        StartOppositeBahamut();
        RunTogetherAheadOfTheDragons();
        GatherInTheMiddle();
        if (tankLimitBreak)
        {
            Ai.Order(TowersAt + 0.3f, TowersAt + 3f, TankLimitBreakWhenTheTowersAppear);
            World.Events.Add(TowersAt + 1f, BotTankLimitBreak);
            TwintaniaBaitOnTheLeftFourTakeTowers();
        }
        else
        {
            TwintaniaBaitOnTheLeftMarkersStackOnTheRight();
        }
        LeaveTheTwisters();
    }

    private Vector2 North(Vector2 spot) => UcobNativeSpawn.RotateFromNorth(spot, State.TwintaniaBearing);

    private float StartBearing
        => State.BahamutBearing + 180f + ((State.BahamutBearing + 180) % 360 == State.NaelBearing ? 45f * State.DiveDirection : 0f);

    private Vector2 GroupAt(Plan p, float time)
    {
        var turned = MathF.Min(MathF.Max(0f, time - p.StartsAt) * p.DegreesPerSecond, p.StopAfter);
        var circle = p.StartRadius + (p.Radius - p.StartRadius) * Math.Clamp((time - LeaveNaelsLineAt) / p.TurnSeconds, 0f, 1f);
        var radius = MathF.Max(0f, circle - MathF.Max(0f, time - RunInAt) * SprintSpeed);
        return UcobNativeSpawn.Polar2(StartBearing + State.DiveDirection * turned, radius);
    }

    private Plan ChooseTheRunningPace()
    {
        List<Plan> plans = [];
        for (var start = FirstIconAt + 0.3f; start < FirstIconAt + 5.3f; start += 0.25f)
            for (var pace = 8f; pace <= 30f; pace += 1f)
                foreach (var stop in new[] { 160f, 225f, 360f })
                    foreach (var startRadius in Radii)
                        foreach (var radius in Radii)
                            if (Speed(new Plan(start, pace, stop, startRadius, radius)) <= RunSpeed) plans.Add(new Plan(start, pace, stop, startRadius, radius));
        return plans.MaxBy(Margin)!;
    }

    private static float Speed(Plan p)
    {
        var along = float.DegreesToRadians(p.DegreesPerSecond) * MathF.Max(p.StartRadius, p.Radius);
        var inward = MathF.Abs(p.Radius - p.StartRadius) / p.TurnSeconds;
        return MathF.Sqrt(along * along + inward * inward);
    }

    private float Margin(Plan p)
    {
        var margin = Clears(p, State.NaelBearing, LunarDiveAt, 4f);
        for (var i = 0; i < State.Dragons.Count; i++) margin = MathF.Min(margin, Clears(p, State.Dragons[i].Bearing, DragonDivesAt[i], 10f));
        return MathF.Min(margin, Clears(p, State.BahamutBearing, MegaflareDiveAt, 6f));
    }

    private float Clears(Plan p, int bearing, float aimedAt, float halfWidth)
    {
        var from = UcobNativeSpawn.Polar2(bearing, RimRadius);
        var along = Vector2.Normalize(GroupAt(p, aimedAt) - from);
        var hitsAt = aimedAt + DiveSeconds;
        var margin = float.MaxValue;
        foreach (var at in new[] { hitsAt - 0.3f, hitsAt, hitsAt + 0.1f })
        {
            var off = GroupAt(p, at) - from;
            margin = MathF.Min(margin, MathF.Abs(off.X * along.Y - off.Y * along.X) - halfWidth);
        }
        return margin;
    }

    private void StartOppositeBahamut()
    {
        Place(0f, r => r == MainTank ? new(0f, -5f) : new(0f, 5f), jitter: 1.5f);
        Place(UcobTrio.BossesAppearAt + 1.2f, _ => GroupAt(plan, 0f), jitter: 0.2f);
    }

    private void RunTogetherAheadOfTheDragons()
    {
        for (var at = MathF.Min(plan.StartsAt, LeaveNaelsLineAt); at < RunInAt - StepSeconds; at += StepSeconds)
        {
            var next = at + StepSeconds;
            if (GroupAt(plan, next) != GroupAt(plan, at)) Place(at, _ => GroupAt(plan, next), jitter: 0f);
        }
    }

    private void GatherInTheMiddle() => Place(RunInAt, _ => Vector2.Zero, jitter: 0.5f, sprint: true);

    private PartyRole LimitBreakTank => State.TwintaniaBait == MainTank ? OffTank : MainTank;

    private void TankLimitBreakWhenTheTowersAppear()
    {
        if (World.Party.PlayerRole == LimitBreakTank) BotActions.ExpectLimitBreak(World, LimitBreakTank, 3);
    }

    private void BotTankLimitBreak()
    {
        if (World.Party.Get(LimitBreakTank) is { } tank && World.Party.IsBotDriven(tank)) World.Party.UseLimitBreak(LimitBreakTank);
    }

    private bool BaitsTwintania(PartyRole role) => role == State.TwintaniaBait;

    private Vector2[] TowersNearestTwintaniaFirst => State.Towers.Select(b => UcobNativeSpawn.Polar2(b - State.TwintaniaBearing, TowerRadius))
        .OrderBy(t => MathF.Round(Vector2.Distance(t, TwintaniaSpot), 1)).ThenBy(t => Vector2.Distance(t, TwintaniaLeft)).ToArray();

    private Vector2? TowerOf(PartyRole role)
    {
        var towers = TowersNearestTwintaniaFirst;
        if (tankLimitBreak)
        {
            var takers = TowerPriority.Where(r => !BaitsTwintania(r)).Take(towers.Length).ToList();
            return takers.Contains(role) ? towers[takers.IndexOf(role)] : null;
        }
        if (State.Stack.Contains(role)) return null;
        var unmarked = PerRole.All.Where(r => !State.Stack.Contains(r)).OrderBy(r => BaitsTwintania(r) ? 0 : 1).ThenBy(r => Array.IndexOf(TowerPriority, r)).ToList();
        return towers[unmarked.IndexOf(role)];
    }

    private void TwintaniaBaitOnTheLeftFourTakeTowers()
    {
        Place(TowersAt + 0.3f, r => North(BaitsTwintania(r) ? TwintaniaLeft : TowerOf(r) ?? AwayFromTheTowers), jitter: 0.3f);
        PlaceOne(TwistingDiveAt + 0.2f, State.TwintaniaBait, () => North(TwintaniaRight), sprint: true);
    }

    private void TwintaniaBaitOnTheLeftMarkersStackOnTheRight()
    {
        Place(TowersAt + 0.3f, r => BaitsTwintania(r) ? North(TwintaniaLeft) : null, jitter: 0f);
        Place(StackIconsAt + 0.4f, r => BaitsTwintania(r) ? null : North(TowerOf(r) ?? StackOnTwintaniasRight), jitter: 0.3f, sprint: true);
        PlaceOne(TwistingDiveAt + 0.2f, State.TwintaniaBait, () => North(TowerOf(State.TwintaniaBait) ?? StackOnTwintaniasRight), sprint: true);
    }

    private void LeaveTheTwisters()
        => Place(TwistingDiveAt + DiveSeconds + UcobTrio.TwisterAfterDive + UcobHazards.TwisterSnapshotAfterHit + 0.06f,
            r => World.Party.Get(r) is { } member && member.IsAlive() ? StepAwayFromTheTwisters(r, new Vector2(member.Position.X, member.Position.Z)) : null);

    private static Vector2 StepAwayFromTheTwisters(PartyRole role, Vector2 at)
    {
        var away = at.Length() > 8f ? Vector2.Normalize(at) : UcobNativeSpawn.Polar2(45f * Array.IndexOf(TowerPriority, role), 1f);
        var to = at + away * 4f;
        return to.Length() < 20f ? to : at - away * 4f;
    }
}
