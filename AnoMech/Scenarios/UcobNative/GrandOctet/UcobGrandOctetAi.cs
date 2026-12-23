using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UcobNative.GrandOctet.UcobGrandOctetScenario;

namespace AnoMech.Scenarios.UcobNative.GrandOctet;

public sealed class UcobGrandOctetAi : UcobTrioAi<UcobGrandOctetState>, ILearnTexts
{
    private const float LeaveTheMiddleAt = UcobTrio.CastAt + 11.6f;
    private const float RunAt = UcobTrio.CastAt + 18.6f;
    private const float SprintAt = UcobTrio.CastAt + 26.6f;
    private const float RunInAt = MegaflareDiveAt + 0.15f;
    private const float RunRadius = 20f;
    private const float StepSeconds = 0.25f;
    private const float SprintStepSeconds = 0.8f;
    private static readonly Vector2 TwintaniaLeft = new(-9f, -17f);
    private static readonly Vector2 TwintaniaRight = new(9f, -17f);
    private static readonly Vector2 TwintaniaSpot = new(0f, -RimRadius);
    private static readonly Vector2 AwayFromTheTowers = new(0f, 4f);
    private static readonly PartyRole[] TowerPriority = [MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps, RegenHealer, ShieldHealer, OffTank, MainTank];

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["TankLimitBreakWhenTheTowersAppear"] = "Towers: tank LB3 ({action}) now, so it covers the Megaflare stack",
    };

    protected override void Play()
    {
        RunOutOppositeBahamut();
        RunTogetherAheadOfTheDragons();
        GatherInTheMiddle();
        Ai.Order(TowersAt + 0.3f, TowersAt + 3f, TankLimitBreakWhenTheTowersAppear);
        World.Events.Add(TowersAt + 1f, BotTankLimitBreak);
        TwintaniaBaitOnTheLeftFourTakeTowers();
        LeaveTheTwisters();
    }

    private Vector2 North(Vector2 spot) => UcobNativeSpawn.RotateFromNorth(spot, State.TwintaniaBearing);

    private float StartBearing
        => State.BahamutBearing + 180f + ((State.BahamutBearing + 180) % 360 == State.NaelBearing ? 45f * State.DiveDirection : 0f);

    private static float DegreesRunBy(float time) => float.RadiansToDegrees(
        (MathF.Max(0f, MathF.Min(time, SprintAt) - RunAt) * AiManager.RunSpeed + MathF.Max(0f, time - SprintAt) * AiManager.SprintSpeed) / RunRadius);

    private Vector2 GroupAt(float time) => UcobNativeSpawn.Polar2(StartBearing + State.DiveDirection * DegreesRunBy(time), RunRadius);

    private void RunOutOppositeBahamut()
    {
        Place(0f, r => r == MainTank ? new(0f, -5f) : new(0f, 5f), jitter: 1.5f);
        Place(UcobTrio.BossesAppearAt, _ => Vector2.Zero, jitter: 0.5f);
        Place(LeaveTheMiddleAt, _ => GroupAt(RunAt), jitter: 0.2f);
    }

    private void RunTogetherAheadOfTheDragons()
    {
        for (var at = RunAt; at < SprintAt - 0.01f; at += StepSeconds) StepAlongTheRim(at, StepSeconds, sprint: false);
        for (var at = SprintAt; at < RunInAt - 0.1f; at += SprintStepSeconds) StepAlongTheRim(at, SprintStepSeconds, sprint: true);
    }

    private void StepAlongTheRim(float at, float seconds, bool sprint) =>
        Place(at, _ => GroupAt(at + seconds), jitter: 0f, sprint: sprint, reaction: BotReaction.Tight);

    private void GatherInTheMiddle() => Place(RunInAt, _ => Vector2.Zero, jitter: 0.5f, sprint: true, reaction: BotReaction.Tight);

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
        var takers = TowerPriority.Where(r => !BaitsTwintania(r)).Take(towers.Length).ToList();
        return takers.Contains(role) ? towers[takers.IndexOf(role)] : null;
    }

    private void TwintaniaBaitOnTheLeftFourTakeTowers()
    {
        Place(TowersAt + 0.3f, r => North(BaitsTwintania(r) ? TwintaniaLeft : TowerOf(r) ?? AwayFromTheTowers), jitter: 0.3f, reaction: BotReaction.None);
        PlaceOne(TwistingDiveAt + 0.2f, State.TwintaniaBait, () => North(TwintaniaRight), sprint: true);
    }

    private void LeaveTheTwisters()
        => Place(TwistingDiveAt + DiveSeconds + UcobTrio.TwisterAfterDive + UcobHazards.TwisterSnapshotAfterHit + 0.06f,
            r => World.Party.Get(r) is { } member && member.IsAlive() ? StepAwayFromTheTwisters(r, new Vector2(member.Position.X, member.Position.Z)) : null, reaction: BotReaction.Quick);

    private static Vector2 StepAwayFromTheTwisters(PartyRole role, Vector2 at)
    {
        var away = at.Length() > 8f ? Vector2.Normalize(at) : UcobNativeSpawn.Polar2(45f * Array.IndexOf(TowerPriority, role), 1f);
        var to = at + away * 4f;
        return to.Length() < 20f ? to : at - away * 4f;
    }
}
