using System.Numerics;
using AnoMech.Scenarios.Uwu;
using AnoMech.Scenarios.UwuNative.Annihilation;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

public class UwuAnnihilationTests
{
    [Test]
    public void StandingWithTheMesohighHolderKills()
        => Negative<UwuAnnihilationScenario>(MainTank)
            .TeleportAt(UwuAnnihilationScenario.MesohighAt[0] - 0.3f, new Vector2(-3f, 6f))
            .FreezeAt(UwuAnnihilationScenario.MesohighAt[0] - 0.2f)
            .ShouldKill(UwuConstants.ActionId.Mesohigh, MainTank);

}
