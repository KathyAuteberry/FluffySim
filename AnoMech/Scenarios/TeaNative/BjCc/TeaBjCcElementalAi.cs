using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.TeaNative.TeaConstants;
using static AnoMech.Core.Game.Planar;

namespace AnoMech.Scenarios.TeaNative.BjCc;

public sealed class TeaBjCcElementalAi : TeaBjCcPartyAi, IAssignsTheRobots
{
    public override string Name => "Elemental – Tuufless";
    public override string Group => "Elemental";

    public PartyRole TankFor(Robot robot) => robot == Robot.CruiseChaser ? MainTank : OffTank;

    private static readonly Vector2 NorthWater = new(0f, -12f);
    private static readonly Vector2 SouthWater = new(0f, 15.2f);
    private static readonly Vector2 SouthEastWater = new(9f, 9f);
    private static readonly Vector2 LightningBesideOffTank = new(7.5f, 4.2f);
    private static readonly Vector2 WestTankSpot = new(-5.5f, 0f);
    private static readonly Vector2 EastTankSpot = new(5.5f, 0f);

    private static readonly float[][] EdgeBearings =
    [
        [100f, 240f, 270f, 62f, 212f, 145f, 330f, 35f],
        [105f, 256f, 285f, 78f, 192f, 172f, 342f, 8f],
        [122f, 236f, 302f, 56f, 205f, 180f, 5f, 30f],
        [82f, 240f, 268f, 58f, 214f, 188f, 12f, 35f],
    ];

    private const float OwnLaneIntoTheLineup = 3f;

    private PartyRole westMelee;
    private PartyRole eastMelee;
    private readonly List<PartyRole> thirdPassOrder = [];

    protected override (float From, float Until, Vector2 Spot)[] SettlingTornadoes { get; } =
        [(53.2f, 58.0f, NorthWater), (82.9f, 87.7f, SouthWater), (112.65f, 117.45f, SouthEastWater)];

    protected override IReadOnlyList<PartyRole> FinalSupportLine { get; } = [MainTank, RegenHealer, OffTank, ShieldHealer];
    protected override Vector2 LineupSide => Vector2.UnitY;
    protected override Vector2 SlotFromGaol(int index) => new(-3.6f - 3.2f * index, 0f);

    protected override Vector2 ClockSpot(PartyRole role) => role switch
    {
        MainTank => new(4f, 1f),
        OffTank => new(-4f, 1f),
        RegenHealer => new(-4f, -1.8f),
        ShieldHealer => new(4f, -1.8f),
        MeleeDpsA => new(-1.5f, 3.5f),
        MeleeDpsB => new(1.5f, 3.5f),
        PhysRangedDps => new(-1.5f, -4.4f),
        _ => new(1.5f, -4.4f),
    };

    protected override float EdgeBearing(int axis, PartyRole role) => EdgeBearings[axis][(int)role];

    protected override void PlanTheFight()
    {
        westMelee = MeleeDpsA;
        eastMelee = MeleeDpsB;
        thirdPassOrder.Clear();

        ai.Move(0.3f, TakeClockSpots);
        ai.Move(5.1f, StackTheRobots, jitter: 0f);
        ai.Move(8.0f, () => AiMove.ByRole((MainTank, ClockSpot(MainTank)), (OffTank, ClockSpot(OffTank))));
        world.Events.Add(18f, KeepNisiClearance);

        world.Events.Add(25.3f, PickEdgeSpots);
        world.Events.Add(25.3f, KeepEdgeSpotsInOrder);
        world.Events.Add(25.35f, RunToEdgeSpots);
        world.Events.Add(33.2f, ReturnWithOffTankInside);
        world.Events.Add(36.2f, () => Go(MainTank, new Vector2(-4.2f, 1f)));
        world.Events.Add(38.6f, StackTheRobotsWithTanksSwapped);

        foreach (var dps in new[] { MeleeDpsB, PhysRangedDps, CasterDps })
            Pass(41.2f, dps, () => PartnerOf(dps));
        world.Events.Add(43.2f, TakeFirstLightningAndHealerSpots);
        world.Events.Add(43.6f, () => JoinFirstWater(PhysRangedDps, new Vector2(-4f, 1f)));
        world.Events.Add(43.6f, () => JoinFirstWater(CasterDps, new Vector2(4f, 1f)));
        world.Events.Add(43.8f, HoldTheRobotsBetweenTheTanks);
        world.Events.Add(45.4f, () => JoinFirstWater(MeleeDpsB, new Vector2(0f, 4.4f)));
        world.Events.Add(45.9f, () => Go(MainTank, new Vector2(-1.5f, 5.5f)));
        Pass(48.4f, MeleeDpsA, () => MainTank);
        world.Events.Add(49.4f, SendD1FromFirstPass);
        world.Events.Add(49.6f, () => Go(MainTank, WestTankSpot));

        world.Events.Add(54.6f, LeaveFirstStacks);
        world.Events.Add(61.9f, () => BaitAtBothSides(13.3f));
        world.Events.Add(63.75f, GroupForEnumerations);
        world.Events.Add(63.75f, () => Go(state.IceTank, new Vector2(SideOfTank(state.IceTank) * 6.6f, -8.1f)));
        MitigateHiddenMine(65.8f, MainTank);
        MitigateHiddenMine(65.8f, OffTank);
        world.Events.Add(66.9f, () => PopMine(OtherTank(state.IceTank)));
        world.Events.Add(69.3f, () => PopMine(state.IceTank));
        for (var t = 65.75f; t < 80f; t += 0.5f) world.Events.Add(t, StepOutOfPuddles);

        Pass(69.6f, PhysRangedDps, () => RegenHealer);
        Pass(69.6f, CasterDps, () => ShieldHealer);
        world.Events.Add(70.4f, () => MeetNearestMelee(OtherTank(state.IceTank)));
        world.Events.Add(71.9f, () => MeetNearestMelee(state.IceTank));
        world.Events.Add(72.6f, () => PassAgainUntilShared(NearestMelee(OtherTank(state.IceTank)), OtherTank(state.IceTank), 77f));
        world.Events.Add(73.8f, () => PassAgainUntilShared(NearestMelee(state.IceTank), state.IceTank, 77f));
        world.Events.Add(74.6f, TakeSecondWater);
        world.Events.Add(79.4f, SettleRobotsForSecondLightning);
        world.Events.Add(81.4f, ShareSecondLightning);

        world.Events.Add(83.8f, GatherWestForTheShield);
        world.Events.Add(83.8f, () => Go(MainTank, WestOfCruiseChaser()));
        world.Events.Add(84.0f, () => Go(RegenHealer, TollgateSpot(RegenHealer)));
        world.Events.Add(87.9f, () => Go(OffTank, FlarethrowerBaitSpot()));
        world.Events.Add(90.0f, () => Go(MainTank, TollgateSpot(MainTank)));
        world.Events.Add(93.0f, () => Go(OffTank, TollgateSpot(OffTank)));
        world.Events.Add(93.2f, () => Go(ShieldHealer, TollgateSpot(ShieldHealer)));

        world.Events.Add(97.3f, () => PassThroughTheTollgate(RegenHealer));
        world.Events.Add(97.6f, () => PassThroughTheTollgate(ShieldHealer));
        world.Events.Add(98.6f, () => PassThroughTheTollgate(MainTank));
        world.Events.Add(98.9f, () => PassThroughTheTollgate(OffTank));

        world.Events.Add(104.4f, () => Go(ShieldHealer, new Vector2(5f, 11.5f)));
        world.Events.Add(104.8f, ShareThirdLightning);
        world.Events.Add(113.2f, LineUpBehindTheIce);
        world.Events.Add(113.3f, PullCruiseChaserPastTheIce);
        world.Events.Add(113.3f, StageJoinersFromTheWest);
        world.Events.Add(114.5f, StageJoinersFromTheSouthEast);
        foreach (var (at, slot) in new[] { (121.2f, 3), (122.2f, 2), (123.2f, 1), (124.2f, 0) })
            world.Events.Add(at, () => JoinSlot(slot));
        world.Events.Add(125.3f, () => Go(MainTank, SlotApproach(MainTank), LineSlot(MainTank)));

        world.Events.Add(135.5f, StackTanksApartFromTheParty);
        MitigateDoubleRocketPunch(150f);
        world.Events.Add(152f, () => Go(PhysRangedDps, new Vector2(0f, 16f)));
        world.Events.Add(154f, WaitOutTheRayInTheNorth);
        world.Events.Add(159.3f, () => Go(PhysRangedDps, new Vector2(0.3f, 18.7f)));
        world.Events.Add(166.5f, GatherForTheLastWhirlwinds);
    }

    private static PartyRole OtherTank(PartyRole tank) => tank == MainTank ? OffTank : MainTank;

    private static float SideOfTank(PartyRole tank) => tank == MainTank ? -1f : 1f;

    private IAiMove StackTheRobots() => AiMove.ByRole(
        (OffTank, LureSpot(state.Objects.BruteJustice, OffTank, new Vector2(-0.4f, 0f))),
        (MainTank, LureSpot(state.Objects.CruiseChaser, MainTank, new Vector2(0.4f, 0f))));

    private void ReturnWithOffTankInside()
    {
        ReturnToClockSpots();
        Go(OffTank, new Vector2(0f, -1.2f));
    }

    private void StackTheRobotsWithTanksSwapped()
    {
        Go(OffTank, LureSpot(state.Objects.BruteJustice, OffTank, new Vector2(0.2f, 0.4f)));
        Go(MainTank, LureSpot(state.Objects.CruiseChaser, MainTank, new Vector2(-0.2f, -0.1f)));
    }

    private void HoldTheRobotsBetweenTheTanks()
    {
        Go(OffTank, new Vector2(6.8f, 0f));
        Go(MainTank, WestTankSpot);
    }

    private void TakeFirstLightningAndHealerSpots()
    {
        Go(state.FirstWater, NorthWater);
        Go(OtherHealer(state.FirstWater), new Vector2(state.FirstWater == RegenHealer ? 18.6f : -18.6f, 0f));
        if (state.FirstLightning == MeleeDpsA) Go(MeleeDpsA, new Vector2(1.5f, 7f));
        else
        {
            Go(state.FirstLightning, LightningBesideOffTank);
            Go(MeleeDpsA, new Vector2(-0.5f, 7.2f));
        }
    }

    private void JoinFirstWater(PartyRole dps, Vector2 fromHolder)
    {
        if (dps != state.FirstLightning) Go(dps, NorthWater + fromHolder);
    }

    private void SendD1FromFirstPass()
    {
        if (!PairHasPassed(MeleeDpsA) && world.Events.Elapsed < 51.5f) world.Events.Add(0.1f, SendD1FromFirstPass);
        else Go(MeleeDpsA, state.FirstLightning == MeleeDpsA ? LightningBesideOffTank : new Vector2(-4f, 6f));
    }

    private void LeaveFirstStacks()
    {
        BaitAtBothSides(18.6f);
        Go(MeleeDpsA, EnumerationSpot(MeleeDpsA));
        Go(MeleeDpsB, EnumerationSpot(MeleeDpsB));
        Go(PhysRangedDps, EnumerationSpot(PhysRangedDps));
        Go(CasterDps, EnumerationSpot(CasterDps));
        Go(OffTank, EastTankSpot);
    }

    private void BaitAtBothSides(float distance)
    {
        Go(RegenHealer, new Vector2(-distance, 0f));
        Go(ShieldHealer, new Vector2(distance, 0f));
    }

    private Vector2 EnumerationSpot(PartyRole role)
    {
        if (role == westMelee) return new Vector2(-3.4f, 5.6f);
        if (role == eastMelee) return new Vector2(3.4f, 5.6f);
        return role switch
        {
            PhysRangedDps => new(-3.4f, 9f),
            CasterDps => new(3.4f, 9f),
            RegenHealer => new(-6.3f, 7.8f),
            _ => new(6.3f, 7.8f),
        };
    }

    private void GroupForEnumerations()
    {
        var marked = state.Enumerations;
        if (marked.Contains(MeleeDpsA) == marked.Contains(PhysRangedDps)) (westMelee, eastMelee) = (MeleeDpsB, MeleeDpsA);
        foreach (var role in new[] { MeleeDpsA, MeleeDpsB, RegenHealer, ShieldHealer }) Go(role, EnumerationSpot(role));
    }

    private void PopMine(PartyRole tank) => Go(tank, new Vector2(SideOfTank(tank) * 12.5f, 0f));

    private PartyRole NearestMelee(PartyRole tank) => tank == MainTank ? westMelee : eastMelee;

    private void MeetNearestMelee(PartyRole tank) => Go(tank, new Vector2(SideOfTank(tank) * 3.2f, 3.2f));

    private bool ShareNisi(PartyRole a, PartyRole b) => NisiOf(a) is { } letter && NisiOf(b) == letter;

    private void PassAgainUntilShared(PartyRole dps, PartyRole support, float until)
    {
        if (ShareNisi(dps, support) || world.Events.Elapsed >= until) return;
        PassNow(dps, support, 0f, null);
        world.Events.Add(1f, () => PassAgainUntilShared(dps, support, until));
    }

    private void TakeSecondWater()
    {
        GoOnceShared(westMelee, MainTank, SouthWater + new Vector2(-2.2f, -2f));
        GoOnceShared(eastMelee, OffTank, SouthWater + new Vector2(2.2f, -2f));
        GoOnceShared(PhysRangedDps, RegenHealer, SouthWater + new Vector2(-2.2f, 1.8f));
        GoOnceShared(CasterDps, ShieldHealer, SouthWater + new Vector2(2.2f, 1.8f));
        Go(RegenHealer, new Vector2(-15.5f, 1f));
        Go(ShieldHealer, new Vector2(13f, 6.5f));
    }

    private void GoOnceShared(PartyRole dps, PartyRole support, Vector2 destination)
    {
        if (ShareNisi(dps, support) || world.Events.Elapsed > 78f) Go(dps, destination);
        else world.Events.Add(0.1f, () => GoOnceShared(dps, support, destination));
    }

    private void SettleRobotsForSecondLightning()
    {
        Go(OffTank, LureSpot(state.Objects.BruteJustice, OffTank, new Vector2(2.5f, 0f)));
        Go(MainTank, LureSpot(state.Objects.CruiseChaser, MainTank, new Vector2(-3.5f, -1.5f)));
    }

    private void ShareSecondLightning()
    {
        Go(OffTank, new Vector2(1.2f, 0.5f));
        Go(MainTank, new Vector2(-2.2f, -2f));
    }

    private void GatherWestForTheShield()
    {
        Go(MeleeDpsA, new Vector2(-13f, -3.4f));
        Go(MeleeDpsB, new Vector2(-13f, 0f));
        Go(PhysRangedDps, new Vector2(-16.2f, -3.4f));
        Go(CasterDps, new Vector2(-16.2f, 0f));
    }

    private Vector2 WestOfCruiseChaser()
        => (state.Objects.CruiseChaser is { } cruiseChaser ? Flat(cruiseChaser.Position) : new Vector2(-3.5f, -1.5f)) + new Vector2(-4f, 0f);

    private Vector2 FlarethrowerBaitSpot()
    {
        var from = state.Objects.BruteJustice is { } bruteJustice ? Flat(bruteJustice.Position) : new Vector2(2.5f, 0f);
        return from + Vector2.Normalize(TornadoSpot(1) - from) * 1.2f;
    }

    private static Vector2 TollgateSpot(PartyRole role) => role switch
    {
        RegenHealer => new(0f, -8.4f),
        MainTank => new(0f, -4f),
        OffTank => new(0f, 5.8f),
        _ => new(0f, 11f),
    };

    private void PassThroughTheTollgate(PartyRole support)
    {
        if (Dps.Where(d => PassThreePartner(d) == support).Cast<PartyRole?>().FirstOrDefault() is not { } dps) return;
        thirdPassOrder.Add(dps);
        PassNow(dps, support, -3f, () => ThirdWaterSpot(dps));
        world.Events.Add(3.4f, () => PassAgainUntilShared(dps, support, 105.4f));
        world.Events.Add(3.5f, () => GoOnceThroughTheTollgate(dps, support));
    }

    private void GoOnceThroughTheTollgate(PartyRole dps, PartyRole support)
    {
        if (ShareNisi(dps, support) || world.Events.Elapsed > 106.5f) Go(dps, ThirdWaterSpot(dps));
        else world.Events.Add(0.1f, () => GoOnceThroughTheTollgate(dps, support));
    }

    private Vector2 ThirdWaterSpot(PartyRole dps)
    {
        var vulnerable = Vulnerable();
        if (dps == vulnerable) return new Vector2(-14f, 1f);
        Vector2[] farthestFirst = [new(11.5f, 8.5f), new(8.5f, 11.5f), new(7.5f, 7.5f)];
        return farthestFirst[Math.Min(thirdPassOrder.Where(r => r != vulnerable).ToList().IndexOf(dps), 2)];
    }

    private void ShareThirdLightning()
    {
        Go(MainTank, new Vector2(3.6f, -9.2f));
        Go(OffTank, new Vector2(-3.5f, 1.5f));
    }

    private void LineUpBehindTheIce()
    {
        foreach (var role in new[] { RegenHealer, OffTank, ShieldHealer }) Go(role, SlotApproach(role), LineSlot(role));
    }

    private void StageJoinersFromTheWest()
    {
        foreach (var dps in Dps)
            if (At(dps).X < -4f) Go(dps, SlotStaging(dps));
    }

    private void StageJoinersFromTheSouthEast()
    {
        foreach (var dps in Dps)
            if (At(dps).X >= -4f) Go(dps, SlotStaging(dps) + LineupSide * OwnLaneIntoTheLineup, SlotStaging(dps));
    }

    private void PullCruiseChaserPastTheIce()
    {
        if (world.Events.Elapsed >= 125f || state.Objects.CruiseChaser is not { } cruiseChaser) return;
        var beyondTheIce = GaolSpot() + new Vector2(4.8f, 1.2f);
        if (Vector2.Distance(Flat(cruiseChaser.Position), beyondTheIce) > 0.5f)
        {
            var spot = LureSpot(cruiseChaser, MainTank, beyondTheIce);
            Go(MainTank, spot.Length() > ArenaEdge ? Vector2.Normalize(spot) * ArenaEdge : spot);
        }
        world.Events.Add(0.8f, PullCruiseChaserPastTheIce);
    }

    private void StackTanksApartFromTheParty()
    {
        Go(MainTank, new Vector2(9f, -12.4f));
        Go(OffTank, new Vector2(10f, -11.4f));
        Go(RegenHealer, new Vector2(-6.5f, -12.5f));
        Go(ShieldHealer, new Vector2(-8.6f, -12f));
        Go(MeleeDpsA, new Vector2(-4.4f, -10f));
        Go(MeleeDpsB, new Vector2(-4.4f, -13f));
        Go(PhysRangedDps, new Vector2(-6.5f, -10f));
        Go(CasterDps, new Vector2(-8.6f, -9.6f));
    }

    private void WaitOutTheRayInTheNorth()
    {
        Go(MainTank, new Vector2(7f, -15.4f));
        Go(OffTank, new Vector2(9f, -14.6f));
        Go(RegenHealer, new Vector2(-6.5f, -15.4f));
        Go(ShieldHealer, new Vector2(-8.6f, -14.8f));
        Go(MeleeDpsA, new Vector2(-4.4f, -16f));
        Go(MeleeDpsB, new Vector2(-2.4f, -16.4f));
        Go(CasterDps, new Vector2(-10.6f, -13.6f));
    }

    private void GatherForTheLastWhirlwinds()
    {
        foreach (var role in PerRole.All) Go(role, ClockSpot(role));
    }
}
