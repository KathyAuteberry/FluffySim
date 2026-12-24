using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Geometry;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.TeaNative.TeaConstants;
using static AnoMech.Core.Game.Planar;

namespace AnoMech.Scenarios.TeaNative.BjCc;

public sealed class TeaBjCcAi : TeaBjCcPartyAi
{
    public override string Name => "Mana – Healer-first Nisi";
    public override string Group => "Mana";
    private const float FlarethrowerAimNorthOfTornado = 10f;
    private const float ShieldFacing = 0f;
    private static readonly Vector2 D = new(-13.5f, 0f);
    private static readonly Vector2 OuterEast = new(13.7f, 0f);
    private static readonly Vector2 InnerEast = new(5.8f, 0f);
    protected override (float From, float Until, Vector2 Spot)[] SettlingTornadoes { get; } = [(53.2f, 58.0f, D), (82.9f, 87.7f, OuterEast), (112.65f, 117.45f, InnerEast)];
    private static readonly Vector2 LightningPartnerSpot = new(0f, -17f);
    private static readonly Vector2 LightningHolderSpot = new(3.8f, -15.2f);
    private static readonly Vector2 SpinCrusherBaitSpot = new(-2f, 17.5f);
    private static readonly Vector2 OffTankMissileSpot = new(0f, 18f);
    private static readonly Vector2 RangedMissileSpot = new(9f, 15.588f);
    private static readonly Vector2 OffTankMinefieldSpot = new(0f, 12.2f);
    private static readonly Vector2 RangedMinefieldSpot = new(6.1f, 10.566f);
    private static readonly Vector2 OffTankIceSpot = new(-12.6f, 9.1f);
    private static readonly Vector2 MainTankIceSpot = new(-11.5f, -11.7f);
    private static readonly Vector2 OutOfOffTankMinefield = new(-9f, 12.2f);
    private static readonly Vector2 OffTankAfterMines = new(1.8f, 11.1f);
    private static readonly Vector2 MainTankLineSpot = new(0f, -14.8f);
    private PartyRole? secondWaterHolder;
    private PartyRole? thirdWaterHolder;
    private bool thirdWaterVulnerableStaged;
    private PartyRole[] thirdWaterOthers = [];
    private readonly List<Vector2> mineSpots = [];

    private static readonly float[][] EdgeBearings =
    [
        [46.5f, 219.7f, 270f, 90f, 58.6f, 35.4f, 230.4f, 133.3f],
        [353.9f, 175.1f, 316.1f, 106.2f, 6.1f, 341.1f, 289.4f, 145.8f],
        [0.3f, 180.6f, 321.3f, 122.8f, 17.5f, 346.8f, 222f, 148.7f],
        [12.2f, 197.4f, 256f, 74.1f, 25.9f, 353.7f, 238f, 165f],
    ];

    protected override IReadOnlyList<PartyRole> FinalSupportLine => TeaManaP2Assignments.FinalSupportLine;
    protected override Vector2 LineupSide => Vector2.UnitX;
    protected override float EdgeBearing(int axis, PartyRole role) => EdgeBearings[axis][(int)role];
    protected override Vector2 SlotFromGaol(int index) => new(1.5f, -3.5f - 3.2f * (3 - index));

    protected override void PlanTheFight()
    {
        mineSpots.Clear();
        world.Events.Add(90f, KeepNisiClearance);
        secondWaterHolder = null;
        thirdWaterHolder = null;
        thirdWaterVulnerableStaged = false;
        thirdWaterOthers = [];

        ai.Move(0.3f, TakeClockSpots);
        ai.Move(5.1f, LureRobotsToCentre, jitter: 0f);
        ai.Move(8.0f, () => AiMove.ByRole((MainTank, ClockSpot(MainTank)), (OffTank, ClockSpot(OffTank))));

        world.Events.Add(25.3f, PickEdgeSpots);
        world.Events.Add(25.35f, RunToEdgeSpots);
        world.Events.Add(32.3f, ReturnToClockSpots);

        foreach (var dps in Dps)
            Pass(dps == MeleeDpsB ? 48.4f : 39.9f, dps, () => PartnerOf(dps));

        world.Events.Add(41.0f, TakeFirstStackSpots);
        world.Events.Add(45.0f, () => Go(MeleeDpsB, BesideCruiseChaser() + new Vector2(3f, 0f)));
        world.Events.Add(45.9f, DodgeSpinCrusher);
        world.Events.Add(48.7f, ReturnD2AfterFirstPass);
        world.Events.Add(49.6f, () => Go(OffTank, OffTankMissileSpot));

        world.Events.Add(53.9f, LeaveFirstStacks);
        world.Events.Add(61.95f, () =>
        {
            Go(OffTank, OffTankMinefieldSpot);
            Go(PhysRangedDps, RangedMinefieldSpot);
        });
        world.Events.Add(64.0f, () =>
        {
            if (state.IceTank == MainTank) Go(MainTank, MainTankIceSpot);
        });
        world.Events.Add(64.3f, NoteMineSpots);
        world.Events.Add(64.4f, LeaveMinefields);
        MitigateHiddenMine(65.8f, OffTank);
        world.Events.Add(66.9f, () =>
        {
            if (state.IceTank != OffTank) PopMines();
        });
        world.Events.Add(69.3f, () =>
        {
            if (state.IceTank == OffTank) PopMines();
            if (state.IceTank == MainTank) Go(MainTank, LightningPartnerSpot);
        });
        Pass(69.4f, PhysRangedDps, () => RegenHealer);
        Pass(69.4f, CasterDps, () => ShieldHealer);
        Pass(state.IceTank == MainTank ? 71.9f : 69.4f, MeleeDpsA, () => MainTank);
        Pass(state.IceTank == OffTank ? 72.0f : 69.6f, MeleeDpsB, () => OffTank);

        world.Events.Add(74.3f, TakeSecondStackSpots);
        for (var t = 65.75f; t < 83f; t += 0.5f) world.Events.Add(t, StepOutOfPuddles);
        world.Events.Add(83.7f, LeaveSecondStackSpots);
        world.Events.Add(84.0f, () => Go(RegenHealer, new Vector2(-6f, -2f)));
        world.Events.Add(84.0f, () => Go(ShieldHealer, new Vector2(-6f, 2f)));
        world.Events.Add(85.6f, BaitTheFlarethrower);
        world.Events.Add(92.6f, () => Go(MainTank, MainTankLineSpot));

        world.Events.Add(92.4f, StageThirdPass);
        world.Events.Add(93.8f, () => PassThirdSupport(RegenHealer));
        world.Events.Add(95.8f, () => PassThirdSupport(ShieldHealer));
        world.Events.Add(99.0f, () => PassThirdSupport(MainTank));
        world.Events.Add(101.0f, () => PassThirdSupport(OffTank));

        world.Events.Add(105.0f, StageThirdWaterVulnerable);
        world.Events.Add(106.0f, TakeThirdWaterSpots);
        world.Events.Add(105.6f, TakeThirdLightningSpots);
        world.Events.Add(116.0f, () => DragCruiseChaserBehindGaol(125.1f));

        world.Events.Add(113.1f, LeaveTheThirdTornado);
        world.Events.Add(113.4f, LineUpHolders);
        world.Events.Add(119.0f, StageJoiners);
        foreach (var (at, slot) in new[] { (120.8f, 0), (122.0f, 1), (123.2f, 2), (124.4f, 3) })
            world.Events.Add(at, () => JoinSlot(slot));
        world.Events.Add(125.3f, () => Go(OffTank, SlotApproach(OffTank), LineSlot(OffTank)));

        PlanAfterGavel();
        MitigateDoubleRocketPunch(150f);
        PlanSuperJump();
    }

    protected override Vector2 ClockSpot(PartyRole role) => role switch
    {
        MainTank => new(0f, -3.2f),
        OffTank => new(0f, 3.4f),
        RegenHealer => new(-3f, 0f),
        ShieldHealer => new(3f, 0f),
        MeleeDpsA => new(2.3f, -2f),
        PhysRangedDps => new(-2.5f, -2.5f),
        MeleeDpsB => new(-2.1f, 2.4f),
        _ => new(2.3f, 2.4f),
    };

    private IAiMove LureRobotsToCentre() => AiMove.ByRole(
        (MainTank, LureSpot(state.Objects.BruteJustice, MainTank, new Vector2(-0.5f, -0.3f))),
        (OffTank, LureSpot(state.Objects.CruiseChaser, OffTank, new Vector2(0.8f, 0.4f))));

    private void MoveWaterParty(IReadOnlyList<PartyRole> members, PartyRole holder, Vector2 centre)
    {
        Go(holder, centre);
        Vector2[] offsets = [new(-3f, -2.5f), new(3f, -2.5f), new(0f, 3.5f)];
        var others = members.Where(r => r != holder).ToArray();
        for (var i = 0; i < others.Length; i++) Go(others[i], centre + offsets[i]);
    }

    private void ReturnD2AfterFirstPass()
    {
        var letter = NisiOf(MeleeDpsB);
        if (letter is null || NisiOf(OffTank) != letter)
        {
            if (world.Events.Elapsed < 51f) world.Events.Add(.1f, ReturnD2AfterFirstPass);
            return;
        }
        if (state.FirstLightning == MeleeDpsB) Go(MeleeDpsB, new Vector2(5.5f, 0f), LightningHolderSpot);
        else
        {
            var others = FirstWaterDps().ToList();
            Vector2[] offsets = [new(-3f, -2.5f), new(3f, -2.5f), new(0f, 3.5f)];
            Go(MeleeDpsB, D + offsets[others.IndexOf(MeleeDpsB)]);
        }
    }

    private void StageThirdPass()
    {
        var line = TeaManaP2Assignments.ThirdPassLine;
        for (var i = 0; i < line.Count; i++)
        {
            var role = line[i];
            Go(role, new Vector2(0f, -14f + i * 5.2f));
        }
        Go(RegenHealer, new Vector2(-6f, -2f));
        Go(ShieldHealer, new Vector2(-6f, 2f));
    }

    private void PassThirdSupport(PartyRole support)
    {
        var dps = Dps.FirstOrDefault(d => PassThreePartner(d) == support);
        if (PassThreePartner(dps) != support) return;
        var side = support.IsTank() ? 3f : -3f;
        PassNow(dps, support, side, () => SideOf(support, side));
    }

    private void TakeFirstStackSpots()
    {
        Go(MainTank, LightningPartnerSpot);
        Go(OffTank, SpinCrusherBaitSpot);
        if (state.FirstWater == RegenHealer) Go(RegenHealer, D);
        else Go(ShieldHealer, new Vector2(3f, 4f), new Vector2(-9f, 4f), D);
        var water = FirstWaterDps();
        Go(water[0], new Vector2(-8f, -8f), new Vector2(-17f, -6f), D + new Vector2(-3f, -2.5f));
        Go(water[1], new Vector2(-6f, -5f), D + new Vector2(3f, -2.5f));
        Go(water[2], new Vector2(3f, 7f), new Vector2(-7f, 8f), D + new Vector2(0f, 3.5f));
        Go(state.FirstLightning, LightningRouteToMainTank(state.FirstLightning));
    }

    private PartyRole[] FirstWaterDps()
        => new[] { PhysRangedDps, MeleeDpsA, CasterDps, MeleeDpsB }.Where(r => r != state.FirstLightning).ToArray();

    private static Vector2[] LightningRouteToMainTank(PartyRole holder) => holder switch
    {
        CasterDps => [new(6f, -8f), LightningHolderSpot],
        PhysRangedDps => [new(-2f, -10f), LightningHolderSpot],
        MeleeDpsB => [new(-6f, 9f), new(-17.8f, 5f), new(-17.8f, -5.5f), new(-9f, -12.5f), new(3.8f, -12.5f), LightningHolderSpot],
        _ => [LightningHolderSpot],
    };

    private void DodgeSpinCrusher()
        => GoAvoiding(OffTank, [BesideCruiseChaser()], null, 0f, null);

    private Vector2 BesideCruiseChaser()
    {
        if (state.Objects.CruiseChaser is not { } cruiseChaser) return SpinCrusherBaitSpot;
        var facing = Forward(cruiseChaser.Rotation);
        return Flat(cruiseChaser.Position) + new Vector2(facing.Y, -facing.X) * 4.5f;
    }

    private void LeaveFirstStacks()
    {
        var water = FirstWaterDps();
        GoAvoiding(water[0], [new Vector2(-7f, -5.5f), new Vector2(-3.5f, -5.5f)], null, 0f, null);
        GoAvoiding(water[1], [new Vector2(3.5f, -2.5f)], null, 0f, null);
        GoAvoiding(water[2], [new Vector2(-5f, 6f), new Vector2(3.5f, 5.5f)], null, 0f, null);
        GoAvoiding(state.FirstLightning, [new Vector2(8f, -10f), new Vector2(8f, 3f)], null, 0f, null);
        world.Events.Add(.5f, () => GoAvoiding(RegenHealer, [new Vector2(-2.5f, -1.5f)], null, 0f, null));
        world.Events.Add(.8f, () => GoAvoiding(ShieldHealer, [new Vector2(-2.5f, 2f)], null, 0f, null));
        world.Events.Add(3f, () => Go(PhysRangedDps, RangedMissileSpot));
    }

    private void FlexForEnumerations()
    {
        var (west, east) = TeaManaP2Assignments.EnumerationParties(state.Enumerations);
        var westDps = west.Single(r => r.IsDps());
        var eastMarked = east.Single(state.Enumerations.Contains);
        Go(RegenHealer, new Vector2(-7f, -2f));
        Go(ShieldHealer, new Vector2(-7f, 2f));
        Go(westDps, new Vector2(-4f, 0f));
        Go(eastMarked, new Vector2(4f, 0f));
        var others = east.Where(r => r != eastMarked).ToArray();
        Go(others[0], new Vector2(7f, -2f));
        Go(others[1], new Vector2(7f, 2f));
    }

    private void NoteMineSpots()
    {
        mineSpots.Clear();
        mineSpots.AddRange(world.Children.OfType<SimEnemy>()
            .Where(e => e.IsActive && e.IsCasting && e.CastActionId == ActionId.HiddenMinefield && e.CastTargetLocation is not null)
            .Select(e => Flat(e.CastTargetLocation!.Value)));
        if (mineSpots.Count == 0) mineSpots.AddRange([OffTankMinefieldSpot, RangedMinefieldSpot]);
    }

    private void LeaveMinefields()
    {
        FlexForEnumerations();
        Go(OffTank, state.IceTank == OffTank ? OffTankIceSpot : OutOfOffTankMinefield);
    }

    private void PopMines()
    {
        if (Member(OffTank) is not { } offTank) return;
        var from = Flat(offTank.Position);
        var order = mineSpots.OrderBy(m => Vector2.Distance(m, from)).ToList();
        GoAvoiding(OffTank, [.. order, OffTankAfterMines], null, 0f, null);
    }

    private void TakeSecondStackSpots()
    {
        if (Holder(StatusId.CompressedWater) is not { } water) return;
        secondWaterHolder = water;
        var others = TeaManaP2Assignments.Dps.Where(r => r != water).ToArray();
        MoveToSecondWaterAfterPass(water, OuterEast);
        Vector2[] offsets = [new(-3f, -2.5f), new(3f, -2.5f), new(0f, 3.5f)];
        for (var i = 0; i < others.Length; i++) MoveToSecondWaterAfterPass(others[i], OuterEast + offsets[i]);
        MoveTankAfterSecondPass(MainTank, LightningPartnerSpot);
        Go(RegenHealer, LightningHolderSpot);
        Go(ShieldHealer, new Vector2(-5f, 0f));
        MoveTankAfterSecondPass(OffTank, FacingSpotForShield());
    }

    private void MoveToSecondWaterAfterPass(PartyRole role, Vector2 destination)
    {
        if (PairHasPassed(role))
        {
            Go(role, destination);
            return;
        }
        if (world.Events.Elapsed > 80f) return;
        PassNow(role, PartnerOf(role), 0f, null);
        world.Events.Add(.25f, () => MoveToSecondWaterAfterPass(role, destination));
    }

    private void MoveTankAfterSecondPass(PartyRole tank, Vector2 destination)
    {
        var dps = tank == MainTank ? MeleeDpsA : MeleeDpsB;
        if (PairHasPassed(dps)) Go(tank, destination);
        else if (world.Events.Elapsed < 80f) world.Events.Add(.25f, () => MoveTankAfterSecondPass(tank, destination));
    }

    private void LeaveSecondStackSpots()
    {
        if (secondWaterHolder is not { } holder) return;
        var others = TeaManaP2Assignments.Dps.Where(r => r != holder).ToArray();
        GoAvoiding(others[0], [new Vector2(-4f, 0f)], null, 0f, null);
        GoAvoiding(holder, [new Vector2(-1f, 3f)], null, 0f, null);
        GoAvoiding(others[1], [new Vector2(16f, -10f), new Vector2(8f, -11f), new Vector2(-2f, -5f)], null, 0f, null);
        GoAvoiding(others[2], [new Vector2(10f, 10f), new Vector2(0f, 8f)], null, 0f, null);
    }

    private Vector2 FacingSpotForShield()
    {
        if (state.Objects.CruiseChaser is not { } cruiseChaser || Member(OffTank) is not { } offTank) return new Vector2(1.1f, 7.2f);
        var stop = cruiseChaser.HitboxRadius + offTank.HitboxRadius + RobotReach;
        return Flat(cruiseChaser.Position) + Geometry.Polar(ShieldFacing, 1f) * (stop - 0.9f);
    }

    private void BaitTheFlarethrower()
    {
        var settled = SettlingTornadoes[1].Until - world.Events.Elapsed;
        if (settled > 0f && Vector2.Distance(FlarethrowerBaitSpot(), TornadoSpot(1)) < TornadoClearance)
            world.Events.Add(settled + 0.1f, BaitTheFlarethrower);
        else Go(MainTank, FlarethrowerBaitSpot());
    }

    private Vector2 FlarethrowerBaitSpot()
    {
        if (state.Objects.BruteJustice is not { } bruteJustice) return new Vector2(1.1f, -10.4f);
        var from = Flat(bruteJustice.Position);
        var tornado = TornadoSpot(1);
        var aim = tornado - from;
        var toward = aim.LengthSquared() > 0.01f ? Rotate(Vector2.Normalize(aim), -FlarethrowerAimNorthOfTornado) : new Vector2(1f, 0f);
        return from + toward * 1.1f;
    }

    private void StageThirdWaterVulnerable()
    {
        if (thirdWaterVulnerableStaged || Vulnerable() is not { } vulnerable) return;
        var transferred = state.NisiOnDps
            ? NisiOf(vulnerable) is { } held && Supports.Any(s => JudgmentOf(s) == held && NisiOf(s) == held)
            : NisiOf(vulnerable) is { } received && received == JudgmentOf(vulnerable);
        if (!transferred)
        {
            if (world.Events.Elapsed < 109f) world.Events.Add(.1f, StageThirdWaterVulnerable);
            return;
        }
        thirdWaterVulnerableStaged = true;
        Go(vulnerable, new Vector2(-8f, At(vulnerable).Y), new Vector2(-8f, 8f), new Vector2(-5f, 8f));
    }

    private void TakeThirdWaterSpots()
    {
        if (Holder(StatusId.CompressedWater) is not { } water || Vulnerable() is not { } vulnerable) return;
        var members = TeaManaP2Assignments.WaterParty(3, state.FirstWater, state.FirstLightning, vulnerable);
        thirdWaterHolder = water;
        thirdWaterOthers = members.Where(r => r != water).ToArray();
        if (!thirdWaterVulnerableStaged) StageThirdWaterVulnerable();
        MoveWaterParty(members, water, InnerEast);
    }

    private void TakeThirdLightningSpots()
    {
        var healer = Holder(StatusId.CompressedLightning) ?? RegenHealer;
        Go(healer, new Vector2(-13.5f, -1.5f));
        Go(OtherHealer(healer), new Vector2(-13.5f, 1.5f));
        Go(MainTank, new Vector2(0f, -13f));
    }

    private void DragCruiseChaserBehindGaol(float until)
    {
        var started = false;
        void Look()
        {
            var now = world.Events.Elapsed;
            if (now >= until || state.Objects.CruiseChaser is not { } cruiseChaser || Member(OffTank) is not { } offTank) return;
            var pillar = GaolSpot();
            var stop = cruiseChaser.HitboxRadius + offTank.HitboxRadius + RobotReach;
            var want = pillar + new Vector2(0f, 5.5f);
            var at = Flat(cruiseChaser.Position);
            if (!started)
            {
                started = true;
                Go(OffTank, pillar + new Vector2(8f, 11f), pillar + new Vector2(0f, 12f));
                world.Events.Add(4.5f, Look);
                return;
            }
            if (Vector2.Distance(at, want) > 0.6f)
            {
                var away = want - at;
                var spot = want + Vector2.Normalize(away) * stop;
                if (spot.Length() > ArenaEdge) spot = Vector2.Normalize(spot) * ArenaEdge;
                Go(OffTank, spot);
            }
            world.Events.Add(0.8f, Look);
        }
        Look();
    }

    private void LeaveTheThirdTornado()
    {
        if (thirdWaterHolder is not { } holder || thirdWaterOthers.Length != 3) return;
        GoAvoiding(thirdWaterOthers[0], [new Vector2(0f, 12f)], null, 0f, null);
        GoAvoiding(thirdWaterOthers[1], [new Vector2(8f, -13f)], null, 0f, null);
        GoAvoiding(thirdWaterOthers[2], [new Vector2(9f, 12f)], null, 0f, null);
        world.Events.Add(.6f, () => GoAvoiding(holder, [new Vector2(-6f, 0f)], null, 0f, null));
    }

    private void LineUpHolders()
    {
        foreach (var role in TeaManaP2Assignments.FinalSupportLine.Where(r => r != OffTank))
            Go(role, SlotApproach(role), LineSlot(role));
    }

    private void PlanAfterGavel()
    {
        world.Events.Add(135.5f, () =>
        {
            Go(MainTank, new Vector2(-15.1f, -4.9f));
            Go(OffTank, new Vector2(-15.4f, -3.9f));
            Go(RegenHealer, new Vector2(-9.1f, 7.2f));
            Go(ShieldHealer, new Vector2(-7.2f, -1.7f));
            Go(MeleeDpsA, new Vector2(-7.2f, 3.1f));
            Go(PhysRangedDps, new Vector2(-6.3f, 0.2f));
            Go(MeleeDpsB, new Vector2(-3.5f, 1.5f));
            Go(CasterDps, new Vector2(-8.4f, 5.4f));
        });
    }

    private void PlanSuperJump()
    {
        world.Events.Add(151.5f, () => Go(PhysRangedDps, new Vector2(17.5f, 0f)));
        world.Events.Add(156.0f, () =>
        {
            Go(RegenHealer, new Vector2(-15.5f, 6.5f));
            Go(ShieldHealer, new Vector2(-17.4f, 2.6f));
            Go(MeleeDpsA, new Vector2(-16.4f, 4.9f));
            Go(MeleeDpsB, new Vector2(-14.6f, 8.6f));
            Go(CasterDps, new Vector2(-17.2f, -5.6f));
        });
        world.Events.Add(159.3f, () => Go(PhysRangedDps, new Vector2(17.4f, -4.6f)));
        world.Events.Add(166.5f, () =>
        {
            Go(PhysRangedDps, new Vector2(-3.5f, 1.5f));
            Go(RegenHealer, new Vector2(-9.1f, 7.2f));
            Go(ShieldHealer, new Vector2(-7.2f, -1.7f));
            Go(MeleeDpsA, new Vector2(-7.2f, 3.1f));
            Go(MeleeDpsB, new Vector2(-6.3f, 0.2f));
            Go(CasterDps, new Vector2(-8.4f, 5.4f));
        });
    }
}
