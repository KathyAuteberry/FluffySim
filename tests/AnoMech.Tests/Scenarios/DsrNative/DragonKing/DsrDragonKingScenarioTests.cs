using System.Linq;
using System.Numerics;
using AnoMech.Scenarios.DsrNative.DragonKing;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.DsrNative.DsrP7Constants;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

public class DsrDragonKingScenarioTests
{
    private static void Pinned(DsrDragonKingStateOverrides o)
    {
        var pinned = DsrDragonKingStateTests.Pinned();
        o.ExaflareHeadings = pinned.ExaflareHeadings;
        o.Elements = pinned.Elements;
        o.GigaflareOrder = pinned.GigaflareOrder;
    }

    private static void IceFirst(DsrDragonKingStateOverrides o)
    {
        Pinned(o);
        o.Elements = [AscalonElement.Ice, .. o.Elements!.Skip(1)];
    }

    [Test]
    public void StandingOnAnExaflareStartKills()
        => Negative<DsrDragonKingScenario>(MeleeDpsB)
            .Overrides<DsrDragonKingStateOverrides>(Pinned)
            .TeleportAt(22.50f, to: new Vector2(-6.93f, -4f))
            .ShouldKill(ActionId.ExaflaresEdgeFirst, MeleeDpsB);

    [Test]
    public void StayingNearTheDragonKingForFlamesKills()
        => Negative<DsrDragonKingScenario>(CasterDps)
            .Overrides<DsrDragonKingStateOverrides>(Pinned)
            .TeleportAt(22.50f, to: new Vector2(2f, 0f))
            .ShouldKill(ActionId.FlamesOfAscalon, CasterDps);

    [Test]
    public void StayingAwayForIceKills()
        => Negative<DsrDragonKingScenario>(CasterDps)
            .Overrides<DsrDragonKingStateOverrides>(IceFirst)
            .TeleportAt(22.50f, to: new Vector2(0f, -15f))
            .ShouldKill(ActionId.IceOfAscalon, CasterDps);

    [Test]
    public void BaitingTrinityTwiceInARowKills()
        => Negative<DsrDragonKingScenario>(MeleeDpsA)
            .Overrides<DsrDragonKingStateOverrides>(Pinned)
            .TeleportAt(34.50f, to: new Vector2(0f, 0.5f))
            .ShouldKill(ActionId.TrinityNearest, MeleeDpsA);

    [Test]
    public void StandingInTheMiddleForGigaflareKills()
        => Negative<DsrDragonKingScenario>(CasterDps)
            .Overrides<DsrDragonKingStateOverrides>(Pinned)
            .TeleportAt(70.30f, to: Vector2.Zero)
            .ShouldKill(ActionId.GigaflaresEdgeFirst, CasterDps);

    [Test]
    public void AnEmptyMornAfahTowerTakesThePartyDown()
        => Negative<DsrDragonKingScenario>(MainTank)
            .WithScenario(() => new DsrDragonKingScenario(DsrP7Practice.MornAfahsEdge))
            .TeleportAt(DsrDragonKingScenario.MornAfahsEdgeCast + 1f, to: Vector2.Zero)
            .FreezeAt(DsrDragonKingScenario.MornAfahsEdgeCast + 1.1f)
            .ShouldKillSomeone(ActionId.MornAfahsEdgeTanksFirst);

    [Test]
    public void TheMainTankStayingInItsTowerDiesToTheSecondSet()
        => Negative<DsrDragonKingScenario>(MainTank)
            .WithScenario(() => new DsrDragonKingScenario(DsrP7Practice.MornAfahsEdge))
            .FreezeAt(DsrDragonKingScenario.MornAfahsEdgeFirstTowers + 0.1f)
            .ShouldKill(ActionId.MornAfahsEdgeRepeatHit, MainTank);
}
