using AnoMech.Core.Game.Party;

namespace AnoMech.Tests.Postmortem;

public sealed class P1WaveCannonCheckTests
{
    [Test]
    public void Soaking_a_tower_after_the_beam_leads_to_the_short_trap()
    {
        var cause = P1Fixtures.Cause("p1-vulnerable-soak");

        Assert.That(cause.AtFault.Select(m => m.Role), Is.EqualTo(new PartyRole?[] { PartyRole.PhysRangedDps }));
        Assert.That(cause.Summary, Does.Contain("still in a tower"));
        Assert.That(P1Fixtures.Run("p1-vulnerable-soak").Chain.Select(f => f.Mechanic), Is.EqualTo(new[] { "Wave Cannon towers", "Double-trouble Trap" }));
    }
}
