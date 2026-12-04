using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.TopNative.Sigma;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class TopSigmaTests
{
    [Test]
    public void OmegaFTakesTheFirstThreeByPriorityWithAtMostOneUnstacked()
    {
        PartyRole[] unstacked = [RegenHealer, MainTank];
        var spots = TopSigmaAi.HelloWorldSpots([MeleeDpsA, ShieldHealer], role => !unstacked.Contains(role));

        Assert.That(new[] { spots[0], spots[1], spots[2] }, Is.EquivalentTo(new[] { RegenHealer, OffTank, MeleeDpsB }));
        Assert.That(spots[1], Is.EqualTo(RegenHealer));
        Assert.That(spots[0], Is.EqualTo(OffTank));
        Assert.That(new[] { spots[3], spots[4], spots[5] }, Is.EqualTo(new[] { MainTank, PhysRangedDps, CasterDps }));
        Assert.That(new[] { spots[6], spots[7] }, Is.EqualTo(new[] { MeleeDpsA, ShieldHealer }));
    }

    [Test]
    public void TanksBaitTheArmsWhenAllThreeHaveAStack()
    {
        var spots = TopSigmaAi.HelloWorldSpots([CasterDps, PhysRangedDps], role => role != MeleeDpsA && role != ShieldHealer);

        Assert.That(new[] { spots[0], spots[2] }, Is.EquivalentTo(new[] { MainTank, OffTank }));
        Assert.That(spots[1], Is.EqualTo(RegenHealer));
    }
}
