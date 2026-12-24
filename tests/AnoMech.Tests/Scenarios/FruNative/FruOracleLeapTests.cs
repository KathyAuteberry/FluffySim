#pragma warning disable CA1416
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.FruNative.Apocalypse;
using AnoMech.Scenarios.FruNative.CrystallizeTime;
using AnoMech.Scenarios.FruNative.Darklit;

namespace AnoMech.Tests;

public class FruOracleLeapTests
{
    [Test, Combinatorial]
    public void TheClientCarriesTheLeapAndTheServerMovesHerOnlyAsSheLands(
        [Values(40289u, 40182u)] uint action, [Values(0, 1)] int strat)
        => CheckLeap(typeof(FruApocalypseScenario), strat, action, action == 40289 ? .71f : 1.07f);

    [Test, Combinatorial]
    public void DarklitLeapsTheSameWay([Values(40289u, 40284u)] uint action, [Values(0, 1)] int strat)
        => CheckLeap(typeof(FruDarklitScenario), strat, action, action == 40289 ? .71f : 1.07f);

    [Test]
    public void CrystallizeTimeLeapsTheSameWay([Values(0, 1)] int strat)
        => CheckLeap(typeof(FruCrystallizeTimeScenario), strat, 40289, .71f);

    [Test]
    public void SheStaysPutForATargetWithinReach()
    {
        Vector3? start = null;
        var checks = 0;
        ScenarioRun.Execute(typeof(FruDarklitScenario), 0, 3, new()
        {
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (Caster(p, 40285) is not { } caster) return;
                start ??= caster.Position;
                Assert.That(Vector3.Distance(caster.Position, start.Value), Is.LessThan(.05f));
                checks++;
            },
        });
        Assert.That(checks, Is.GreaterThan(70));
    }

    private static void CheckLeap(Type scenario, int strat, uint action, float landsAfter)
    {
        float? hitAt = null;
        Vector3 start = default, target = default;
        var landed = false;
        var run = ScenarioRun.Execute(scenario, strat, 3, new()
        {
            WriteArtifactsOnFailure = false,
            Overrides = o => { if (o is FruApocalypseStateOverrides a) { a.Advanced = true; a.SpiritTarget = PartyRole.CasterDps; } },
            Probe = p =>
            {
                if (landed || Caster(p, action) is not { } caster) return;
                var client = (FakeBattleChara)caster.Proxy!;
                var effect = client.EffectSourceSnapshots.Last(s => s.Effect.ActionId == action);
                if (hitAt is null)
                {
                    hitAt = p.Time;
                    start = effect.Position;
                    target = p.World.Party.ActiveMembers().Single(m => m.GameObjectId == effect.Effect.AnimationTarget).Position + p.World.ScenarioOrigin;
                    Assert.That(Vector3.Distance(start, target), Is.GreaterThan(7.6f));
                }
                var since = p.Time - hitAt.Value;
                if (since < landsAfter - .05f)
                {
                    Assert.That(Vector3.Distance(client.Position, start), Is.LessThan(.01f), $"moved {since:F2} s after the hit");
                    return;
                }
                if (since < landsAfter + .05f) return;
                target = p.World.Party.ActiveMembers().Single(m => m.GameObjectId == effect.Effect.AnimationTarget).Position + p.World.ScenarioOrigin;
                Assert.That(Vector3.Distance(client.Position, target), Is.EqualTo(7.54f).Within(.7f));
                landed = true;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(landed, Is.True);
    }

    private static SimEnemy? Caster(ScenarioProbe p, uint action) => p.World.Children.OfType<SimEnemy>()
        .FirstOrDefault(e => e.Proxy is FakeBattleChara c && c.EffectSourceSnapshots.Any(s => s.Effect.ActionId == action));
}
