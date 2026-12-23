using AnoMech.Postmortem;

namespace AnoMech.Tests.Postmortem.Fru;

public sealed class FruPhasesTests
{
    [Test]
    public void Each_phase_begins_with_its_boss_first_action()
    {
        var pull = new Pull { Index = 1, Territory = 1238, Start = DateTimeOffset.UnixEpoch, Outcome = Outcome.Wipe, WipeAt = 1000, Length = 1000 };
        (double T, uint Action)[] openers = [(165, 40191), (435, 40265), (608, 40246), (855, 40306)];
        foreach (var (t, action) in openers) pull.Hits.Add(new(t, 1, 0x40000001, "Boss", action, "Opener", 0x10000001, 0, 1, HitKind.Damage, 1, 100, 100, null, null, 0));
        Assert.That(new double[] { 100, 164, 165, 434, 435, 607, 700, 854, 900 }.Select(t => Phases.At(pull, t)),
            Is.EqualTo(new[] { "Phase 1", "Phase 1", "Phase 2", "Phase 2", "Phase 3", "Phase 3", "Phase 4", "Phase 4", "Phase 5" }));
    }
}
