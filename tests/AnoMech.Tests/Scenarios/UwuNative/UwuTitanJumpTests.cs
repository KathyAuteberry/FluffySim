using System.Numerics;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.UwuNative;
using AnoMech.Scenarios.UwuNative.WakingTitan;
using AnoMech.Scenarios.UwuNative.WokenTitan;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Tests;

public class UwuTitanJumpTests
{
    private const float TurnTakes = 0.45f;

    [Test]
    public void TitanFacesHisLandingSpotUntilHeIsGone([Values] bool woken, [Range(1, 12)] int seed)
    {
        var jumpAt = woken ? UwuWokenTitanScenario.JumpAt : UwuWakingTitanScenario.JumpAt;
        var facings = new List<(float Time, float Rotation, Vector3 At)>();
        Vector3? landing = null;
        var run = ScenarioRun.Execute(woken ? typeof(UwuWokenTitanScenario) : typeof(UwuWakingTitanScenario), 0, seed, new()
        {
            Probe = p =>
            {
                if (p.World.Children.OfType<SimEnemy>().FirstOrDefault(e => e.BNpcBaseId == BNpcBaseId.Titan) is not { } titan) return;
                if (p.Crossed(jumpAt + 0.5f)) landing = titan.Position;
                if (p.Time > jumpAt - UwuTitanJump.TurnsBefore + TurnTakes && p.Time < jumpAt - 0.05f) facings.Add((p.Time, titan.Rotation, titan.Position));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(facings, Is.Not.Empty);
        foreach (var (time, rotation, at) in facings)
        {
            var toLanding = Vector3.Normalize(landing!.Value - at);
            var facing = new Vector3(MathF.Sin(rotation), 0f, MathF.Cos(rotation));
            Assert.That(Vector3.Dot(facing, toLanding), Is.GreaterThan(0.999f), $"at {time:F2}");
        }
    }
}
