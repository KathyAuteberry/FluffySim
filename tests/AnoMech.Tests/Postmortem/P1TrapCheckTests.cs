using AnoMech.Core.Game.Party;

namespace AnoMech.Tests.Postmortem;

public sealed class P1TrapCheckTests
{
    [Test]
    public void A_trap_shared_by_too_few_blames_the_missing_player()
    {
        var cause = P1Fixtures.Cause("p1-trap-short");

        Assert.That(cause.AtFault.Select(m => m.Role), Is.EqualTo(new PartyRole?[] { PartyRole.MainTank }));
        Assert.That(cause.Summary, Does.Contain("too far away to share"));
    }
}
