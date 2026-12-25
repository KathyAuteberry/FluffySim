using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.UcobNative.Twintania;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UcobNative.Adds.UcobAddsScenario;

namespace AnoMech.Scenarios.UcobNative.Adds;

public sealed class UcobAddsAi : IScenarioAi<UcobAddsState>, ILearnTexts
{
    public string Name => "Elemental – Tuufless";
    public string Group => "Elemental";

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["PickUpTheBossesWhileD3WaitsToBaitLiquidHell"] = "Tanks pick up the bosses, D3 waits at the south-west edge, everyone else gathers ({where})",
        ["D3WalksOutToBaitLiquidHell"] = "Walk out to bait Liquid Hell ({where})",
        ["D3BaitsLiquidHellAlongTheSouthEdge"] = "Bait Liquid Hell along the south edge, then come back in ({where})",
        ["TakeTheNeurolinksForTheHatches"] = "Hatch marks take the Neurolinks, everyone else keeps clear ({where})",
        ["FrontLinksLeaveOnceTheirHatchesHit"] = "Your Hatch has hit: leave the Neurolink ({where})",
        ["StepOffTheTwistersWhileTheSouthLinkTakesItsHatch"] = "Step off the Twisters, the last Hatch takes the south Neurolink ({where})",
        ["GatherForNaelsLine"] = "Gather for Nael's line ({where})",
        ["ResolveNaelsLine"] = "Follow Nael's line ({where})",
        ["SpreadForTheTwisters"] = "Spread for the Twisters ({where})",
        ["GatherForMegaflareAndTheTankBusters"] = "Step off the Twisters: tanks to their bosses, everyone else stacks ({where})",
        ["TanksSwapPlacesAfterTheBusters"] = "Swap bosses with the other tank ({where})",
    };

    public float ReachFor(string label) => label switch
    {
        nameof(FrontLinksLeaveOnceTheirHatchesHit) => 0.8f,
        nameof(TakeTheNeurolinksForTheHatches) or nameof(StepOffTheTwistersWhileTheSouthLinkTakesItsHatch)
            or nameof(D3BaitsLiquidHellAlongTheSouthEdge) => 1f,
        nameof(GatherForNaelsLine) or nameof(ResolveNaelsLine) => 1.25f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    private const float ReactsAfterSnapshot = 0.1f;
    private const float StepAwayFromTwister = 3f;
    private const float RavenSpreadRadius = 9.2f;
    private const float TwisterSpreadRadius = 12f;
    private const float FrontHatchTakenAfter = 6.35f;
    private const float GatherAfterTwisterHit = 1.9f;
    private const float TooShortToGrade = 1.5f;

    private static readonly Vector2 Gather = new(0f, -4f);
    private static readonly Vector2 Stack = new(0f, 0f);
    private static readonly Vector2 TwintaniaTank = new(-3f, -16.5f);
    private static readonly Vector2 NaelTank = new(3f, -16.5f);
    private static readonly Vector2[] Links = [new(-7.57f, -4.38f), new(7.57f, -4.38f), new(0f, 8.75f)];
    private static readonly Vector2 SouthOfTheSouthLink = new(0f, 12.25f);
    private static readonly Vector2[] OutOfTheFrontLinks = [new(-11f, -2f), new(11f, -2f)];
    private static readonly Vector2[] Edges = [new(-8f, -17.5f), new(8f, -17.5f), new(-15f, 4f)];
    private static readonly Vector2 LiquidHellExit = new(6f, 8f);
    private static readonly Vector2[] LiquidHellRoute = [.. new[] { 210f, 195f, 180f, 165f, 150f }.Select(b => UcobNativeSpawn.Polar2(b, 19.5f))];

    private static readonly Dictionary<PartyRole, Vector2> HatchSpots = new()
    {
        [RegenHealer] = new(-17f, -11f), [ShieldHealer] = new(17f, -11f),
    };

    private static readonly Dictionary<PartyRole, Vector2> DynamoSpots = new()
    {
        [MainTank] = new(-0.5f, -15f), [OffTank] = new(3f, -14f), [MeleeDpsA] = new(-1f, -8.5f), [MeleeDpsB] = new(3f, -8.5f),
        [RegenHealer] = new(-12f, 10f), [ShieldHealer] = new(12f, 10f), [PhysRangedDps] = new(-5f, 12f), [CasterDps] = new(5f, 12f),
    };

    private static readonly Dictionary<PartyRole, Vector2> ChariotSpots = new(DynamoSpots)
    {
        [MainTank] = new(-9f, 0f), [OffTank] = new(9f, 0f), [MeleeDpsA] = new(-8f, 1f), [MeleeDpsB] = new(8f, 1f),
    };

    private static readonly Dictionary<PartyRole, float> SpreadBearings = new()
    {
        [MainTank] = 337.5f, [OffTank] = 22.5f, [MeleeDpsA] = 292.5f, [MeleeDpsB] = 67.5f,
        [RegenHealer] = 247.5f, [ShieldHealer] = 112.5f, [PhysRangedDps] = 202.5f, [CasterDps] = 157.5f,
    };

    private AiManager ai = null!;
    private UcobAddsState state = null!;
    private readonly List<(float At, PartyRole? Role, Func<IAiMove> Move, float Jitter, string Label)> orders = [];

    public void Run(UcobAddsState stateParam, SimWorld world)
    {
        state = stateParam;
        ai = new AiManager(world, BotReaction.Read);
        orders.Clear();
        PickUpTheBossesWhileD3WaitsToBaitLiquidHell();
        for (var r = 0; r < UcobAddsState.Rotations; r++)
        {
            if (r > 0) D3WalksOutToBaitLiquidHell(r);
            D3BaitsLiquidHellAlongTheSouthEdge(r);
            TakeTheNeurolinksForTheHatches(r);
            FrontLinksLeaveOnceTheirHatchesHit(r);
            StepOffTheTwistersWhileTheSouthLinkTakesItsHatch(r);
            GatherForNaelsLine(r);
            ResolveNaelsLine(r);
            SpreadForTheTwisters(r);
            GatherForMegaflareAndTheTankBusters(r);
            TanksSwapPlacesAfterTheBusters(r);
        }
        ScheduleOrdersDueByTheNextOne(world.Party.PlayerRole);
    }

    private void ScheduleOrdersDueByTheNextOne(PartyRole player)
    {
        foreach (var order in orders.OrderBy(o => o.At))
        {
            var next = orders.Where(o => o.At > order.At && (o.Role is null || o.Role == player)).Select(o => o.At).DefaultIfEmpty(EndsAt).Min();
            var deadline = next - order.At > TooShortToGrade ? next - 0.1f : next + 0.05f;
            var previous = orders.Where(o => o.At < order.At && (o.Role is null || o.Role == player)).Select(o => (float?)o.At).Max();
            ai.Move(order.At, order.Move, jitter: order.Jitter, deadline: deadline, order: order.Label,
                previewAt: order.Label is nameof(GatherForNaelsLine) or nameof(D3BaitsLiquidHellAlongTheSouthEdge) ? previous + 0.1f : null, reaction: order.Label switch
            {
                nameof(D3BaitsLiquidHellAlongTheSouthEdge) => BotReaction.Tight,
                nameof(StepOffTheTwistersWhileTheSouthLinkTakesItsHatch) or nameof(GatherForMegaflareAndTheTankBusters) => BotReaction.Quick,
                _ => null,
            });
        }
    }

    private void Each(float at, Func<PartyRole, Vector2> spot, [CallerMemberName] string label = "")
        => orders.Add((at, null, () => AiMove.ByRole(PerRole.All.Select(r => (r, spot(r))).ToArray()), 0.2f, label));

    private void One(float at, PartyRole role, Vector2 spot, [CallerMemberName] string label = "")
        => orders.Add((at, role, () => AiMove.ByRole((role, spot)), 0f, label));

    private static bool HoldsTwintania(PartyRole role, float at) => role == TwintaniaHolderAt(at);

    private static PartyRole AsMainTankSeat(PartyRole role, float at) => role is MainTank or OffTank
        ? HoldsTwintania(role, at) ? MainTank : OffTank
        : role;

    private static Vector2 TankSpot(PartyRole role, float at) => HoldsTwintania(role, at) ? TwintaniaTank : NaelTank;

    private static Vector2 Spread(PartyRole role, float at, float radius) => UcobNativeSpawn.Polar2(SpreadBearings[AsMainTankSeat(role, at)], radius);

    private static float TwisterHit(int index) => TwisterCasts[index] + UcobTwintaniaScenario.TwisterHitsAfter;

    private static float Dodge(int index) => TwisterHit(index) + UcobHazards.TwisterSnapshotAfterHit + ReactsAfterSnapshot;

    private int LinkOf(int rotation, PartyRole role) => Enumerable.Range(0, Links.Length).FirstOrDefault(l => state.InLink(rotation, l) == role, -1);

    private Vector2 EdgeOf(int rotation)
    {
        var unmarked = state.Unmarked[rotation];
        return unmarked == CasterDps ? Edges[2] : Edges[Array.IndexOf(UcobAddsState.Dps, unmarked)];
    }

    private Vector2 HatchSpot(int rotation, PartyRole role, float at)
    {
        if (role is MainTank or OffTank) return TankSpot(role, at);
        if (HatchSpots.TryGetValue(role, out var healer)) return healer;
        return LinkOf(rotation, role) switch
        {
            0 or 1 => Links[LinkOf(rotation, role)],
            2 => SouthOfTheSouthLink,
            _ => EdgeOf(rotation),
        };
    }

    private Vector2 WhereTheTwisterCaught(int rotation, PartyRole role, float at)
        => LinkOf(rotation, role) is 0 or 1 ? OutOfTheFrontLinks[LinkOf(rotation, role)] : HatchSpot(rotation, role, at);

    private static Vector2 Toward(Vector2 from, Vector2 to, float distance) => from + Vector2.Normalize(to - from) * distance;

    private void PickUpTheBossesWhileD3WaitsToBaitLiquidHell()
        => Each(0f, r => r is MainTank or OffTank ? TankSpot(r, 0f) : r == PhysRangedDps ? LiquidHellRoute[0] : Gather);

    private void D3WalksOutToBaitLiquidHell(int rotation) => One(LiquidHellAt[rotation] - 5.5f, PhysRangedDps, LiquidHellRoute[0]);

    private void D3BaitsLiquidHellAlongTheSouthEdge(int rotation)
    {
        var at = LiquidHellAt[rotation];
        for (var i = 1; i < LiquidHellRoute.Length; i++) One(at + (i - 1) * LiquidHellEvery + 0.1f, PhysRangedDps, LiquidHellRoute[i]);
        One(at + (LiquidHellRoute.Length - 1) * LiquidHellEvery + 0.1f, PhysRangedDps, LiquidHellExit);
    }

    private void TakeTheNeurolinksForTheHatches(int rotation)
    {
        var at = HatchesAt[rotation] + 0.3f;
        Each(at, r => HatchSpot(rotation, r, at));
    }

    private void FrontLinksLeaveOnceTheirHatchesHit(int rotation)
    {
        for (var link = 0; link < 2; link++) One(HatchesAt[rotation] + FrontHatchTakenAfter, state.InLink(rotation, link), OutOfTheFrontLinks[link]);
    }

    private void StepOffTheTwistersWhileTheSouthLinkTakesItsHatch(int rotation)
    {
        var at = Dodge(2 * rotation);
        Each(at, r =>
        {
            if (r is MainTank or OffTank) return DynamoSpots[AsMainTankSeat(r, at)];
            if (LinkOf(rotation, r) == 2) return Links[2];
            var caught = WhereTheTwisterCaught(rotation, r, at);
            return Toward(caught, Gather, StepAwayFromTwister);
        });
    }

    private void GatherForNaelsLine(int rotation)
    {
        var at = TwisterHit(2 * rotation) + GatherAfterTwisterHit;
        var southLink = state.InLink(rotation, 2);
        Each(at, r => r is MainTank or OffTank ? DynamoSpots[AsMainTankSeat(r, at)] : r == southLink ? Links[2] : Gather);
    }

    private void ResolveNaelsLine(int rotation)
    {
        var line = state.Line(rotation);
        Each(QuoteAt[rotation] + 0.3f, r => LineSpot(line[0], r, QuoteAt[rotation]));
        for (var i = 1; i < line.Count; i++)
        {
            var mechanic = line[i];
            var at = LineAt[rotation][i - 1] + 0.25f;
            Each(at, r => LineSpot(mechanic, r, at));
        }
    }

    private static Vector2 LineSpot(UcobNaelQuotes.Mechanic mechanic, PartyRole role, float at)
    {
        var seat = AsMainTankSeat(role, at);
        if (mechanic == UcobNaelQuotes.Dynamo) return DynamoSpots[seat];
        if (mechanic == UcobNaelQuotes.Chariot) return ChariotSpots[seat];
        if (mechanic == UcobNaelQuotes.Beam) return Stack;
        return Spread(role, at, RavenSpreadRadius);
    }

    private void SpreadForTheTwisters(int rotation)
    {
        var at = LineAt[rotation][2] + 0.25f;
        Each(at, r => Spread(r, at, TwisterSpreadRadius));
    }

    private void GatherForMegaflareAndTheTankBusters(int rotation)
    {
        var at = Dodge(2 * rotation + 1);
        Each(at, r => r is MainTank or OffTank ? TankSpot(r, at) : Gather);
    }

    private void TanksSwapPlacesAfterTheBusters(int rotation)
    {
        var at = TankBustersAt[rotation] + SwapAfterBusters - 0.2f;
        var swapped = TankBustersAt[rotation] + SwapAfterBusters;
        One(at, MainTank, TankSpot(MainTank, swapped));
        One(at, OffTank, TankSpot(OffTank, swapped));
    }
}
