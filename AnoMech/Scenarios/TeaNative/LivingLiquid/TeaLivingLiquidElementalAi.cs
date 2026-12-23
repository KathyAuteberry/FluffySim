using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Core.Game.Planar;

namespace AnoMech.Scenarios.TeaNative.LivingLiquid;

public sealed class TeaLivingLiquidElementalAi : IScenarioAi<TeaLivingLiquidState>, IFeedsTheJagdDolls
{
    public string Name => "Elemental – Tuufless";
    public string Group => "Elemental";

    private const float DollFeedHp = 0.25f;
    private const float SecondsBetweenLooks = 0.3f;
    private const float FeedFromBossCentre = 0.5f;
    private const float FeedOutsideBossFacing = 60f;
    private const float DollTooCloseToBoss = 5.5f;
    private const float HoldClearOfBosses = 9.8f;
    private const float EmbolusLookahead = 6f;
    private const float BossesMayLeaveAt = 41.3f;
    private const float BossesLeaveBy = 45.1f;
    private const float LineUpAt = 58f;
    private const float LastDollLook = 65f;

    private TeaLivingLiquidState state = null!;
    private SimWorld world = null!;
    private AiManager ai = null!;

    private TornadoT First => state.FirstTornadoes;
    private TornadoT Second => state.SecondTornadoes;

    public void Run(TeaLivingLiquidState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        ai = new AiManager(world, BotReaction.Read);

        ai.Move(0f, () => ByRole(
            (MainTank, new(0f, 6f)), (OffTank, new(-3f, 4f)), (RegenHealer, new(-2f, 5f)), (ShieldHealer, new(2f, 5f)),
            (MeleeDpsA, new(-1f, 3f)), (MeleeDpsB, new(1f, 3f)), (PhysRangedDps, new(-4f, 5f)), (CasterDps, new(4f, 5f))));
        ai.Move(2.5f, () => AiMove.Single(MainTank, new Vector2(0f, -4f)), jitter: 0f);

        SplitTheBossesAndBaitTheLonePuddle();
        FeedTheDolls();
        BaitLivingLiquidsFirstProteans();
        BaitLivingLiquidsSecondProteans();
        StackTheBossesForParting();
    }

    private void SplitTheBossesAndBaitTheLonePuddle()
    {
        ai.Move(20.3f, () => InFrame(First,
            (MainTank, 5f, -5f), (OffTank, -8.4f, 8.4f), (RegenHealer, -7f, -5f), (ShieldHealer, 8f, 8f),
            (MeleeDpsA, 6f, 1f), (MeleeDpsB, -6f, 1f), (PhysRangedDps, -3f, 8f), (CasterDps, 4f, 11f)));
        ai.Move(22.4f, () => InFrame(First, (MainTank, 8.4f, -14f)), jitter: 0f);
        ai.Move(25.5f, () => InFrame(First, (RegenHealer, -9f, -8f), (ShieldHealer, 14f, 8.8f)));
        ai.Move(27f, () => InFrame(First, (RegenHealer, -16.8f, -8f), (ShieldHealer, 16.6f, 8.2f)));
        ai.UseAction(29.85f, MainTank, Enmity.ProvokeActionId, () => state.Objects.LiquidHand);
        ai.Move(30.2f, () => InFrame(First, (OffTank, 9.6f, -8.7f)));
        ai.Move(33.5f, () => InFrame(First, (MainTank, 8.3f, -16.2f), (RegenHealer, -12.6f, -7.9f), (ShieldHealer, 12.6f, 7.9f)), reaction: BotReaction.Prepared);
        for (var k = 0; k < TeaLivingLiquidState.DollBearings.Length; k++)
        {
            var doll = k;
            ai.UseAction(FirstHitOnDoll(DollTaker(doll)), DollTaker(doll), JobActions.AutoAttackActionId, () => state.Objects.Dolls[doll]);
        }
        ai.UseAction(35f, MainTank, TeaLivingLiquidAi.Invulnerability);
        ai.Move(33.6f, StandOnTheirDolls);
        world.Events.Add(36f, PreparePartyMitigation);
        world.Events.Add(39f, ShieldAfterProtean);
    }

    private void FeedTheDolls()
    {
        ai.Move(39.5f, () => InFrame(First, (RegenHealer, -0.8f, 1.5f), (ShieldHealer, 0.8f, 1.5f)));
        CarryDollsToABoss(MeleeDpsA, 38.65f, null, feedFrom: 38.65f, backFrom: 46.5f, () => Guide(First, -0.4f, 2f));
        CarryDollsToABoss(MeleeDpsB, 38.65f, () => Guide(First, -7.5f, 6f), feedFrom: 44f, backFrom: 46.5f, () => Guide(First, 0.4f, 2.4f));
        CarryDollsToABoss(PhysRangedDps, 38.65f, () => Guide(First, -10.8f, 11f), feedFrom: 49.9f, backFrom: 53.6f, () => Guide(First, -2f, 4f));
        CarryDollsToABoss(CasterDps, 38.65f, () => Guide(First, 12f, 11f), feedFrom: 49.9f, backFrom: 53.6f, () => Guide(First, 2f, 4f));
        ai.UseAction(40.5f, OffTank, Enmity.ProvokeActionId, () => state.Objects.LiquidHand);
        ai.Move(49.4f, () => InFrame(First, (RegenHealer, -1f, 3f), (ShieldHealer, 1f, 3f), (MeleeDpsA, -1f, 4f), (MeleeDpsB, 1f, 4f)));
        world.Events.Add(BossesMayLeaveAt, BringBossesToTheCentreOnceTheFirstDollIsLow);
        ai.Move(LineUpAt, () => ByRole(PerRole.All.Select(role => (role, LineUpSpot(role))).ToArray()));
    }

    private void BringBossesToTheCentreOnceTheFirstDollIsLow()
    {
        if (state.Objects.Dolls[Enumerable.Range(0, TeaLivingLiquidState.DollBearings.Length).First(k => DollTaker(k) == MeleeDpsA)] is { IsActive: true } doll
            && doll.HpFraction >= DollFeedHp && world.Events.Elapsed < BossesLeaveBy)
        {
            world.Events.Add(SecondsBetweenLooks, BringBossesToTheCentreOnceTheFirstDollIsLow);
            return;
        }
        ai.Move(0f, () => InFrame(First, (MainTank, 5f, -5f), (OffTank, 3f, -3f)), reaction: BotReaction.Quick);
        ai.Move(1.3f, () => InFrame(First, (MainTank, -3.6f, 3.6f), (OffTank, -2.9f, 2.9f)), jitter: 0f, reaction: BotReaction.Quick);
        ai.Move(5f, () => InFrame(First, (MainTank, -2.8f, -2.4f), (OffTank, 3f, -3f)), reaction: BotReaction.Quick);
    }

    private void BaitLivingLiquidsFirstProteans()
    {
        ai.Move(65.9f, () => AroundLivingLiquid(First,
            (MainTank, -2.9f, -2.2f), (OffTank, 2.9f, -2.2f), (MeleeDpsA, -3f, 0f), (MeleeDpsB, 3f, 0f),
            (RegenHealer, -5f, 10f), (ShieldHealer, 5f, 10f), (PhysRangedDps, -9f, 7f), (CasterDps, 9f, 7f)));
        ai.Move(70.95f, () => AroundLivingLiquid(First,
            (MainTank, -3.3f, -3.3f), (OffTank, 4.5f, -4.5f), (MeleeDpsA, -5.5f, -2.5f), (MeleeDpsB, 5.5f, -2.5f),
            (RegenHealer, -1.1f, 2.5f), (ShieldHealer, 1.1f, 2.5f), (PhysRangedDps, -2.3f, 0.9f), (CasterDps, 2.3f, 0.9f)));
        ai.Move(75.2f, () => AroundLivingLiquid(First,
            (MainTank, -3.6f, -3.6f), (OffTank, 4.7f, -4.7f), (RegenHealer, -1f, 5f), (ShieldHealer, 1f, 5f),
            (MeleeDpsA, -1.5f, 4f), (MeleeDpsB, 1.5f, 4f), (PhysRangedDps, -2f, 5f), (CasterDps, 2f, 5f)));
    }

    private void BaitLivingLiquidsSecondProteans()
    {
        ai.Move(86.4f, () => InFrame(First, (MainTank, -2.5f, -2.5f), (OffTank, 3f, -3f)));
        ai.Move(92.7f, () => AroundLivingLiquid(Second,
            (MainTank, 0f, -3.8f), (OffTank, 0f, -4.4f), (PhysRangedDps, 0f, -5f), (CasterDps, 0f, -5.5f),
            (RegenHealer, 0f, 4f), (ShieldHealer, 0f, 4.5f), (MeleeDpsA, 0f, 3f), (MeleeDpsB, 0f, 3.5f)));
        foreach (var time in (float[])[95.98f, 98.48f, 100.98f, 103.48f])
        {
            ai.UseAction(time, RegenHealer, Esuna.ActionId, () => NextToCleanse(PerRole.All));
            ai.UseAction(time + 0.1f, ShieldHealer, Esuna.ActionId, () => NextToCleanse(PerRole.All.Reverse()));
        }
        ai.Move(103.1f, () => AroundLivingLiquid(Second,
            (MainTank, -2.1f, -2.9f), (OffTank, -3f, 0.1f), (MeleeDpsB, 3f, 0f), (MeleeDpsA, -2.4f, 2.4f)));
        ai.Move(103.1f, () => InFrame(Second,
            (RegenHealer, -10.5f, 7.3f), (ShieldHealer, 11.5f, 8f), (PhysRangedDps, 7.7f, -11.4f), (CasterDps, 11.3f, -7.7f)));
        ai.Move(106.1f, () => AroundLivingLiquid(Second, (MeleeDpsA, 0f, 3.2f)));
        ai.Move(109.05f, () => AroundLivingLiquid(Second,
            (MainTank, -3.4f, -4.6f), (OffTank, -4.7f, -5.3f), (MeleeDpsA, -5.7f, 1.2f), (MeleeDpsB, 5.9f, 1.2f),
            (RegenHealer, -1f, 2.8f), (ShieldHealer, 1.3f, 2.7f), (PhysRangedDps, 1.6f, -2.6f), (CasterDps, 2.8f, -1f)), sprint: true, reaction: BotReaction.Quick);
        ai.Move(111.1f, () => InFrame(Second, (MainTank, -8.6f, -10f), (OffTank, 15f, -10.3f)), jitter: 0f, sprint: true, reaction: BotReaction.Quick);
        ai.Move(112.05f, () => InFrame(Second, (MeleeDpsA, -11.2f, 7.8f), (MeleeDpsB, 11.2f, 7.8f)), reaction: BotReaction.Quick);
        ai.Move(112.4f, () => InFrame(Second, (MainTank, -8.1f, -16.4f)), jitter: 0f, reaction: BotReaction.Quick);
    }

    private void StackTheBossesForParting()
    {
        ai.Move(115.3f, () => InFrame(Second,
            (MeleeDpsA, -1.5f, 2f), (MeleeDpsB, 1.5f, 2f), (RegenHealer, -1f, 3f), (ShieldHealer, 1f, 3f),
            (PhysRangedDps, 0f, 1f), (CasterDps, 0f, 2f)));
        ai.Move(118.15f, () => InFrame(Second, (MainTank, -8.6f, -10f), (OffTank, 6.5f, -5f)), jitter: 0f, reaction: BotReaction.Quick);
        ai.Move(119.1f, () => InFrame(Second, (MainTank, 3f, 9f)), jitter: 0f, reaction: BotReaction.Quick);
        ai.Move(119.7f, () => InFrame(Second, (OffTank, -2f, 8f)), jitter: 0f, reaction: BotReaction.Quick);
        ai.Move(123.2f, () => InFrame(Second,
            (MeleeDpsA, -1.5f, -0.5f), (MeleeDpsB, -0.5f, -0.5f), (RegenHealer, -1f, 0.5f), (ShieldHealer, 0f, 0.5f),
            (PhysRangedDps, 0.5f, -0.5f), (CasterDps, 1f, 0.5f)));
    }

    private IAiMove StandOnTheirDolls() => ByRole(
        (MeleeDpsA, TeaConstants.Geometry.Polar(DollBearing(MeleeDpsA), 7f)),
        (MeleeDpsB, TeaConstants.Geometry.Polar(DollBearing(MeleeDpsB), 7f)),
        (PhysRangedDps, Guide(First, -9f, 12f)),
        (CasterDps, Guide(First, 3.7f, 14f)));

    private Vector2 LineUpSpot(PartyRole role)
    {
        var (x, z) = role switch
        {
            MainTank => (0f, -3.6f),
            OffTank => (0f, -4.2f),
            MeleeDpsA => (0f, 3f),
            MeleeDpsB => (0f, 4f),
            RegenHealer => (0f, 5f),
            ShieldHealer => (0f, 6f),
            PhysRangedDps => (0f, 7f),
            _ => (0f, 8f),
        };
        return LivingLiquidAt + Guide(First, x, z);
    }

    private SimCharacter? NextToCleanse(IEnumerable<PartyRole> order)
        => order.Select(world.Party.Get).FirstOrDefault(m => m.IsAlive() && m!.ShowsStatus(TeaConstants.StatusId.Throttle));

    private Vector2 LivingLiquidAt => Flat(state.Objects.LivingLiquid?.Position ?? Vector3.Zero);

    private static Vector2 Guide(TornadoT frame, float x, float z) => frame.Abs(new Vector2(-x, -z));

    private static IAiMove InFrame(TornadoT frame, params (PartyRole Role, float X, float Z)[] spots)
        => ByRole(spots.Select(s => (s.Role, Guide(frame, s.X, s.Z))).ToArray());

    private IAiMove AroundLivingLiquid(TornadoT frame, params (PartyRole Role, float X, float Z)[] spots)
        => ByRole(spots.Select(s => (s.Role, LivingLiquidAt + Guide(frame, s.X, s.Z))).ToArray());

    private static IAiMove ByRole(params (PartyRole Role, Vector2 Spot)[] spots)
    {
        var coords = new Vector2?[8];
        foreach (var (role, spot) in spots) coords[(int)role] = spot;
        return AiMove.Create(coords).NaturalOrder();
    }

    private void PreparePartyMitigation()
    {
        if (world.Party.Get(OffTank) is { } tank && tank.IsAlive() && world.Party.IsBotDriven(tank))
            state.Objects.LiquidHand?.AddStatus(1193, 15f);
        foreach (var (role, status) in new (PartyRole, ushort)[] { (RegenHealer, 3985), (PhysRangedDps, 1934) })
        {
            if (world.Party.Get(role) is not { } caster || !caster.IsAlive() || !world.Party.IsBotDriven(caster)) continue;
            var applied = role == PhysRangedDps ? caster.Proxy?.ClassJob switch { 31 => (ushort)1951, 38 => (ushort)1826, _ => status } : status;
            foreach (var member in world.Party.ActiveMembers())
                if (Vector3.Distance(caster.Position, member.Position) <= 30f + member.HitboxRadius)
                    member.AddStatus(applied, 15f);
        }
    }

    private void ShieldAfterProtean()
    {
        if (world.Party.Get(ShieldHealer) is not { } healer || !healer.IsAlive() || !world.Party.IsBotDriven(healer)) return;
        foreach (var member in world.Party.ActiveMembers())
            if (Vector3.Distance(healer.Position, member.Position) <= 30f + member.HitboxRadius)
                member.AddStatus(297, 30f);
    }

    private void CarryDollsToABoss(PartyRole taker, float holdFrom, Func<Vector2>? holdSpot, float feedFrom, float backFrom, Func<Vector2> backSpot)
    {
        var carried = false;
        var holding = false;
        void Look()
        {
            var now = world.Events.Elapsed;
            if (now > LastDollLook || world.Party.Get(taker) is not { } member || !member.IsAlive()) return;
            var dolls = DollsOn(member);
            if (dolls.Count == 0)
            {
                if (!carried) world.Events.Add(SecondsBetweenLooks, Look);
                else if (now >= LineUpAt) ai.Move(0f, () => AiMove.Single(taker, LineUpSpot(taker)));
                else ai.Move(MathF.Max(backFrom - now, 0f), () => AiMove.Single(taker, backSpot()));
                return;
            }
            carried = true;
            if (now >= feedFrom && dolls.All(d => d.HpFraction < DollFeedHp) && FeedSpot(member) is { } feed)
                ai.Move(0f, () => AiMove.Single(taker, feed), jitter: 0f, reaction: BotReaction.None);
            else if (!holding && holdSpot is not null)
            {
                holding = true;
                var spot = holdSpot();
                var hold = BossClearance(spot) >= HoldClearOfBosses ? spot : HoldSpotClearOfBosses(member) ?? spot;
                ai.Move(0f, () => AiMove.Single(taker, hold));
            }
            else if (dolls.Any(d => BossClearance(Flat(d.Position)) < DollTooCloseToBoss) && HoldSpotClearOfBosses(member) is { } away)
                ai.Move(0f, () => AiMove.Single(taker, away), jitter: 0f, reaction: BotReaction.None);
            world.Events.Add(SecondsBetweenLooks, Look);
        }
        world.Events.Add(holdFrom, Look);
    }

    private List<SimEnemy> DollsOn(SimCharacter member)
        => world.Children.OfType<SimTether>()
            .Where(t => t.IsActive && t.TetherId == TeaConstants.TetherId.DollFixate && t.B == member)
            .Select(t => t.A).OfType<SimEnemy>().Where(d => d.IsActive).ToList();

    private List<SimEnemy> Bosses()
        => new[] { state.Objects.LivingLiquid, state.Objects.LiquidHand }.OfType<SimEnemy>().Where(b => b.IsActive).ToList();

    private float BossClearance(Vector2 p)
    {
        var bosses = Bosses();
        return bosses.Count == 0 ? float.MaxValue : bosses.Min(b => Vector2.Distance(p, Flat(b.Position)));
    }

    private Vector2? FeedSpot(SimCharacter member)
    {
        var at = Flat(member.Position);
        Vector2? best = null;
        foreach (var boss in Bosses())
        {
            var centre = Flat(boss.Position);
            var facing = Forward(boss.Rotation);
            var side = Vector2.DistanceSquared(at, centre) < 0.01f ? -facing : Vector2.Normalize(at - centre);
            var spot = centre + BesideFacing(side, facing) * FeedFromBossCentre;
            if (!Dry(spot) || !PathClearOfEmboli(at, spot, member.HitboxRadius)) continue;
            if (best is null || Vector2.Distance(at, spot) < Vector2.Distance(at, best.Value)) best = spot;
        }
        return best;
    }

    private static Vector2 BesideFacing(Vector2 side, Vector2 facing)
    {
        var turn = ((Bearing(side) - Bearing(facing) + 540f) % 360f) - 180f;
        return MathF.Abs(turn) >= FeedOutsideBossFacing ? side : TeaConstants.Geometry.Polar(Bearing(facing) + MathF.CopySign(FeedOutsideBossFacing, turn), 1f);
    }

    private Vector2? HoldSpotClearOfBosses(SimCharacter member)
    {
        var at = Flat(member.Position);
        var bosses = Bosses().Select(b => Flat(b.Position)).ToList();
        (Vector2 Spot, float Clearance, float Walk)? best = null;
        for (var bearing = 0f; bearing < 360f; bearing += 15f)
        foreach (var radius in (float[])[8f, 10f, 12f])
        {
            var spot = TeaConstants.Geometry.Polar(bearing, radius);
            if (!Dry(spot) || !PathClearOfEmboli(at, spot, member.HitboxRadius)) continue;
            if (bosses.Any(b => DistanceToSegment(b, at, spot) < DollTooCloseToBoss)) continue;
            var clearance = MathF.Min(BossClearance(spot), HoldClearOfBosses);
            var walk = Vector2.Distance(at, spot);
            if (best is null || clearance > best.Value.Clearance || (clearance == best.Value.Clearance && walk < best.Value.Walk))
                best = (spot, clearance, walk);
        }
        return best?.Spot;
    }

    private bool Dry(Vector2 p)
        => p.Length() <= 18.5f && TornadoSpots(First).All(t => Vector2.Distance(p, t) >= TeaConstants.Geometry.PuddleRadius + 0.8f);

    private bool PathClearOfEmboli(Vector2 from, Vector2 to, float radius)
    {
        foreach (var orb in state.Objects.Emboli.Where(o => o.IsActive))
        {
            var at = Flat(orb.Position);
            var ahead = at + Forward(orb.Rotation) * EmbolusLookahead;
            var reach = OrbRadius(orb) + radius + 0.5f;
            var steps = Math.Max(1, (int)(Vector2.Distance(from, to) / 0.5f));
            for (var i = 0; i <= steps; i++)
                if (DistanceToSegment(Vector2.Lerp(from, to, (float)i / steps), at, ahead) < reach) return false;
        }
        return true;
    }

    private PartyRole DollTaker(int k)
    {
        var relative = ((TeaLivingLiquidState.DollBearings[k] - First.OpenSide) % 360f + 360f) % 360f;
        return relative switch
        {
            < 90f => PhysRangedDps,
            < 180f => MeleeDpsB,
            < 270f => MeleeDpsA,
            _ => CasterDps,
        };
    }

    private static List<Vector2> TornadoSpots(TornadoT frame) => [frame.Tornado(TornadoT.West), frame.Tornado(TornadoT.East), frame.Tornado(TornadoT.South)];

    private static float FirstHitOnDoll(PartyRole taker) => taker switch
    {
        MeleeDpsA or MeleeDpsB => 35.7f,
        PhysRangedDps => 35.45f,
        _ => 36.74f,
    };

    private float DollBearing(PartyRole role)
        => TeaLivingLiquidState.DollBearings[Enumerable.Range(0, TeaLivingLiquidState.DollBearings.Length).First(k => DollTaker(k) == role)];

    private static float Bearing(Vector2 v) => (float.RadiansToDegrees(MathF.Atan2(v.X, -v.Y)) + 360f) % 360f;

    private static float OrbRadius(SimEnemy orb) => orb.PacketSpawnPending ? TeaConstants.Geometry.EmbolusRadius : orb.HitboxRadius;
}
