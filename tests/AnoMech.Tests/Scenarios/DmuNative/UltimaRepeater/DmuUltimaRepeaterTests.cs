using System.Numerics;
using AnoMech.Scenarios.DmuNative;
using AnoMech.Scenarios.DmuNative.UltimaRepeater;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;

namespace AnoMech.Tests;

public class DmuUltimaRepeaterTests
{
    [TestCase(1)]
    [TestCase(2)]
    public void ATankOutOfTheTankStackIsLeftAlone(int seed)
        => Negative<DmuUltimaRepeaterScenario>(OffTank)
            .Seed(seed)
            .TeleportAt(DmuUltimaRepeaterScenario.CastAt + DmuUltimaRepeaterScenario.FirstTellAfterCast - 0.5f, new Vector2(0f, 0f))
            .ShouldKillSomeone(DmuP5Actions.Id.FellForcesTank);
}
