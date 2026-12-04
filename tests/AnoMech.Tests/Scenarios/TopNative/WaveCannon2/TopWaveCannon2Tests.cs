using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.TopNative.WaveCannon2;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Tests;

public class TopWaveCannon2Tests
{
    private static readonly Dictionary<PartyRole, float> BeamBearings = new()
    {
        [PhysRangedDps] = 0, [CasterDps] = 45, [ShieldHealer] = 90, [MeleeDpsB] = 135,
        [OffTank] = 180, [MeleeDpsA] = 225, [RegenHealer] = 270, [MainTank] = 315,
    };

    [Test]
    public void EveryRoleTakesItsBeamSpot([Values] bool inFirst)
    {
        var inspected = false;
        var run = ScenarioRun.Execute(typeof(TopWaveCannon2Scenario), 0, 3, new()
        {
            Overrides = o => ((TopWaveCannon2StateOverrides)o).InFirst = inFirst,
            Probe = p =>
            {
                if (!p.Crossed(19.05f)) return;
                foreach (var (role, bearing) in BeamBearings)
                {
                    var spot = p.Member(role)!.Position;
                    var actual = float.RadiansToDegrees(MathF.Atan2(spot.X, -spot.Z));
                    Assert.That(MathF.Abs(Delta(actual, bearing)), Is.LessThan(20f), role.ToString);
                }
                inspected = true;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(inspected);
    }

    [Test]
    public void TheWildChargeStackIsEastWithTanksInFront()
    {
        var inspected = false;
        var run = ScenarioRun.Execute(typeof(TopWaveCannon2Scenario), 0, 4, new()
        {
            Probe = p =>
            {
                if (!p.Crossed(27.1f)) return;
                foreach (var role in Enum.GetValues<PartyRole>())
                {
                    var spot = p.Member(role)!.Position;
                    Assert.That(MathF.Abs(spot.Z), Is.LessThan(1.5f), role.ToString);
                    Assert.That(spot.X, role.IsTank() ? Is.InRange(4f, 8f) : Is.InRange(10f, 14f), role.ToString);
                }
                inspected = true;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(inspected);
    }

    private static float Delta(float a, float b) => (a - b + 540f) % 360f - 180f;
}
