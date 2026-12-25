using AnoMech.Core.Game.Party;
using AnoMech.Postmortem.Live;

namespace AnoMech.Tests.Postmortem.Live;

public class RoleCallTests
{
    [TestCase("D1", PartyRole.MeleeDpsA)]
    [TestCase(" d4 ", PartyRole.CasterDps)]
    [TestCase("ＭＴ", PartyRole.MainTank)]
    [TestCase("st", PartyRole.OffTank)]
    [TestCase("OT", PartyRole.OffTank)]
    [TestCase("Ｈ２です！", PartyRole.ShieldHealer)]
    [TestCase("D3でお願いします。", PartyRole.PhysRangedDps)]
    [TestCase("H1 よろしくお願いします", PartyRole.RegenHealer)]
    public void ReadsAMessageThatOnlyClaimsARole(string message, PartyRole role)
        => Assert.That(RoleCall.Read(message), Is.EqualTo(role));

    [TestCase("")]
    [TestCase("よろしくお願いします")]
    [TestCase("D1?")]
    [TestCase("D1 D2")]
    [TestCase("D1/D2")]
    [TestCase("D1さん")]
    [TestCase("D1 died")]
    [TestCase("MT swap after this")]
    [TestCase("D10")]
    [TestCase("D5")]
    [TestCase("STOP")]
    [TestCase("my D1 was late")]
    public void IgnoresEverythingElse(string message) => Assert.That(RoleCall.Read(message), Is.Null);

    [TestCase(PartyRole.MainTank, 21u, true)]
    [TestCase(PartyRole.MainTank, 24u, false)]
    [TestCase(PartyRole.ShieldHealer, 28u, true)]
    [TestCase(PartyRole.MeleeDpsB, 34u, true)]
    [TestCase(PartyRole.CasterDps, 34u, false)]
    [TestCase(PartyRole.CasterDps, 23u, true)]
    [TestCase(PartyRole.MeleeDpsA, 37u, false)]
    public void KnowsWhichJobsCanTakeARole(PartyRole role, uint job, bool fits) => Assert.That(RoleCall.Fits(role, job), Is.EqualTo(fits));

    [TestCase("\uE090Test Player", true)]
    [TestCase("Test Player", true)]
    [TestCase("\uE0E1PLD Test Player", true)]
    [TestCase("\uE0E1Test Player\uE05DZeromus", true)]
    [TestCase("\uE0E1PLD Test Players", false)]
    [TestCase("\uE0E1Latest Player", false)]
    [TestCase("\uE0E1PLD Contest Player", false)]
    [TestCase("\uE091Other Player", false)]
    [TestCase("", false)]
    public void RecognisesTheOwnNameWhateverStandsAroundIt(string sender, bool own) => Assert.That(RoleCall.IsOwnName(sender, "Test Player"), Is.EqualTo(own));
}
