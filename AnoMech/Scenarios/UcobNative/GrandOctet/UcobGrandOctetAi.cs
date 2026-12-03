using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UcobNative.GrandOctet.UcobGrandOctetScenario;

namespace AnoMech.Scenarios.UcobNative.GrandOctet;

public sealed class UcobGrandOctetAi : UcobTrioAi<UcobGrandOctetState>
{
    private const float RunSpeed = 5.9f;
    private const float SprintSpeed = 7.6f;
    private const float StepSeconds = 0.25f;
    private const float RunInAt = MegaflareDiveAt + 0.15f;
    private static readonly Vector2 TwintaniaLeft = new(-9f, -17f);
    private static readonly Vector2 StackOnTwintaniasRight = new(3f, -4f);

    private sealed record Plan(float StartsAt, float DegreesPerSecond, float StopAfter, float Radius);

    private Plan plan = null!;

    protected override void Play()
    {
        plan = ChooseTheRunningPace();
        StartOppositeBahamut();
        RunTogetherAheadOfTheDragons();
        GatherInTheMiddle();
        TwintaniaBaitOnTheLeftOthersTakeTowers();
        LeaveTheTwisters();
    }

    private Vector2 North(Vector2 spot) => UcobNativeSpawn.RotateFromNorth(spot, State.TwintaniaBearing);

    private float StartBearing
        => State.BahamutBearing + 180f + ((State.BahamutBearing + 180) % 360 == State.NaelBearing ? 45f * State.DiveDirection : 0f);

    private Vector2 GroupAt(Plan p, float time)
    {
        var turned = MathF.Min(MathF.Max(0f, time - p.StartsAt) * p.DegreesPerSecond, p.StopAfter);
        var radius = MathF.Max(0f, p.Radius - MathF.Max(0f, time - RunInAt) * SprintSpeed);
        return UcobNativeSpawn.Polar2(StartBearing + State.DiveDirection * turned, radius);
    }

    private Plan ChooseTheRunningPace()
    {
        List<Plan> plans = [];
        for (var start = FirstIconAt + 0.3f; start < FirstIconAt + 5.3f; start += 0.25f)
            for (var pace = 8f; pace <= 19f; pace += 1f)
                foreach (var stop in new[] { 160f, 225f, 360f })
                    foreach (var radius in new[] { 16f, 18.5f, 21f })
                        if (float.DegreesToRadians(pace) * radius <= RunSpeed) plans.Add(new Plan(start, pace, stop, radius));
        return plans.MaxBy(Margin)!;
    }

    private float Margin(Plan p)
    {
        var margin = Clears(p, State.NaelBearing, LunarDiveAt, LunarDiveAt + DiveSeconds, 4f);
        for (var i = 0; i < State.Dragons.Count; i++)
        {
            var icon = FirstIconAt + IconEvery * i;
            margin = MathF.Min(margin, Clears(p, State.Dragons[i].Bearing, icon + DragonLocksAfterIcon, icon + DragonCastsAfterIcon + DiveSeconds, 10f));
        }
        return MathF.Min(margin, Clears(p, State.BahamutBearing, MegaflareDiveAt, MegaflareDiveAt + DiveSeconds, 6f));
    }

    private float Clears(Plan p, int bearing, float locksAt, float hitsAt, float halfWidth)
    {
        var from = UcobNativeSpawn.Polar2(bearing, RimRadius);
        var along = Vector2.Normalize(GroupAt(p, locksAt) - from);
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
        for (var at = plan.StartsAt; at < RunInAt - StepSeconds; at += StepSeconds)
        {
            var next = at + StepSeconds;
            if (GroupAt(plan, next) != GroupAt(plan, at)) Place(at, _ => GroupAt(plan, next), jitter: 0f);
        }
    }

    private void GatherInTheMiddle() => Place(RunInAt, _ => Vector2.Zero, jitter: 0.5f, sprint: true);

    private bool Baits(PartyRole role) => role == State.TwintaniaBait;

    private Vector2? TowerOf(PartyRole role)
    {
        if (State.Stack.Contains(role)) return null;
        var nearestFirst = State.Towers.Select(b => UcobNativeSpawn.Polar2(b - State.TwintaniaBearing, TowerRadius))
            .OrderBy(t => Vector2.Distance(t, TwintaniaLeft)).ToArray();
        var takers = PerRole.All.Where(r => !State.Stack.Contains(r)).OrderBy(r => Baits(r) ? 0 : 1).ToArray();
        return nearestFirst[Array.IndexOf(takers, role)];
    }

    private void TwintaniaBaitOnTheLeftOthersTakeTowers()
    {
        Place(TowersAt + 0.3f, r => Baits(r) ? North(TwintaniaLeft) : null, jitter: 0f);
        Place(TwistingDiveAt + 0.2f, r => North(TowerOf(r) ?? StackOnTwintaniasRight), jitter: 0.3f, sprint: true);
    }

    private void LeaveTheTwisters()
        => Place(TwistingDiveAt + DiveSeconds + UcobTrio.TwisterAfterDive + UcobHazards.TwisterSnapshotAfterHit + 0.06f, r => TowerOf(r) is { } tower
            ? North(Vector2.Normalize(tower) * 18f)
            : North(StackOnTwintaniasRight + UcobNativeSpawn.Polar2(90f * PerRole.All.Where(State.Stack.Contains).ToList().IndexOf(r), 5f)));
}
