using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UcobNative.HeavensfallTrio.UcobHeavensfallTrioScenario;

namespace AnoMech.Scenarios.UcobNative.HeavensfallTrio;

public sealed class UcobHeavensfallTrioAi : UcobTrioAi<UcobHeavensfallTrioState>
{
    private static readonly PartyRole[] TowersClockwiseFromNael =
        [OffTank, ShieldHealer, MeleeDpsB, CasterDps, PhysRangedDps, MeleeDpsA, RegenHealer, MainTank];

    protected override void Play()
    {
        StackInTheMiddle();
        SpreadAroundTheDives();
        MoveOffTheTwisters();
        LeaveThePuddlesForTheKnockback();
        StepIntoTheTower();
        FollowTheCones();
        GatherForTheFireball();
    }

    private void StackInTheMiddle()
    {
        Place(0f, r => r == MainTank ? new(0f, -5f) : new(0f, 2f), jitter: 1f);
        Place(UcobTrio.VanishAt + 0.1f, _ => Vector2.Zero);
    }

    private float PairBearing(PartyRole role) => role switch
    {
        MainTank or OffTank => State.NaelBearing,
        RegenHealer or MeleeDpsA => State.MiddleBearing - 90f,
        ShieldHealer or MeleeDpsB => State.MiddleBearing + 90f,
        _ => State.NaelBearing + 180f,
    };

    private static float Side(PartyRole role) => role is MainTank or MeleeDpsA or ShieldHealer or CasterDps ? -1f : 1f;

    private void SpreadAroundTheDives()
        => Place(DivesAt + 0.2f, r => UcobNativeSpawn.Polar2(PairBearing(r) + 6f * Side(r), 19f), reaction: BotReaction.Quick);

    private void MoveOffTheTwisters()
        => Place(DivesHitAt + UcobTrio.TwisterAfterDive + UcobHazards.TwisterSnapshotAfterHit + 0.1f,
            r => UcobNativeSpawn.Polar2(PairBearing(r) + 24f * Side(r), 18.5f), reaction: BotReaction.Quick);

    private float TowerOf(PartyRole role)
        => State.Towers.OrderBy(t => (t - State.NaelBearing + 360f) % 360f).ElementAt(Array.IndexOf(TowersClockwiseFromNael, role));

    private void LeaveThePuddlesForTheKnockback()
    {
        Place(PuddlesAt + 0.15f, r => UcobNativeSpawn.Polar2(PairBearing(r) + 24f * Side(r), 11f), reaction: BotReaction.Quick);
        Place(PuddlesAt + 1.35f, r => UcobNativeSpawn.Polar2(TowerOf(r), 10.5f), jitter: 0f, reaction: BotReaction.Quick);
    }

    private void StepIntoTheTower() => Place(HeavensfallHitsAt + 0.7f, r => UcobNativeSpawn.Polar2(TowerOf(r), 20.5f), jitter: 0f);

    private float StartBesideTheFirstCones(PartyRole role)
        => new[] { -21f, 21f, 159f, 201f }.Select(o => State.FirstBurst + o)
            .MinBy(b => MathF.Abs(MathF.IEEERemainder(b - TowerOf(role), 360f)));

    private float ConeSide(PartyRole role)
        => MathF.Abs(MathF.IEEERemainder(StartBesideTheFirstCones(role) - State.FirstBurst, 360f)) > 90f ? 180f : 0f;

    private Vector2 OnTheAxis(PartyRole role, float pastFirstCone, float radius)
        => UcobNativeSpawn.Polar2(State.FirstBurst + ConeSide(role) + State.BurstDirection * pastFirstCone, radius);

    private void FollowTheCones()
    {
        Place(UcobHeavensfallTrioScenario.TowersAt + UcobTrio.TowerCastSeconds + 0.1f, r => UcobNativeSpawn.Polar2(StartBesideTheFirstCones(r), 17f), jitter: 0.4f);
        Place(FirstBurstAt + BurstCastSeconds + 0.1f, r => OnTheAxis(r, 0f, 9f), reaction: BotReaction.Quick);
        Place(HypernovasAt[2] + 0.9f, r => OnTheAxis(r, 45f, 9f), reaction: BotReaction.Tight);
    }

    private void GatherForTheFireball() => Place(UcobTrio.CastAt + 32.4f, r => r == MainTank ? new(0f, -1f) : Vector2.Zero, reaction: BotReaction.Prepared);
}
