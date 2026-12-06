using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.AloaloNative.LalaSpatialTactics;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Tests;

public class LalaSpatialTacticsTests
{
    // The first retail layout: fonts at (-8,-16), (8,-16), (-8,8), (0,-8), (16,8) and (-16,-8), the globe at (8,16).
    [Test]
    public void TheFontsMatchTheFirstRetailLayout()
    {
        var state = new LalaSpatialTacticsState(new Rng(1), new() { HalfTurned = false });
        Assert.That(state.FontSteps.Select(LalaSpatialTacticsState.TileOf), Is.EquivalentTo(new[]
            { new Vector2(-8f, -16f), new Vector2(8f, -16f), new Vector2(-8f, 8f), new Vector2(0f, -8f), new Vector2(16f, 8f), new Vector2(-16f, -8f) }));
        Assert.That(LalaSpatialTacticsState.TileOf(state.GlobeStep), Is.EqualTo(new Vector2(8f, 16f)));
    }

    [Test]
    public void TheBotsClearEveryLayout([Values(false, true)] bool halfTurned, [Range(1, 8)] int seed)
    {
        var run = ScenarioRun.Execute(typeof(LalaSpatialTacticsScenario), 0, seed, new()
        {
            Overrides = o => ((LalaSpatialTacticsStateOverrides)o).HalfTurned = halfTurned,
        });
        Assert.That(run.Passed, run.ToString);
    }

    // Standing still on the middle tile takes the globe and one cross: right only for two stacks. Arcane Blight may still kill there.
    [Test]
    public void StandingStillDiesUnlessItMatchesTheStacks([Range(1, 6)] int seed)
    {
        LalaSpatialTacticsScenario? scenario = null;
        var run = ScenarioRun.Execute(typeof(LalaSpatialTacticsScenario), 0, seed, new()
        {
            PlayerRole = PartyRole.MainTank,
            Overrides = o => ((LalaSpatialTacticsStateOverrides)o).HalfTurned = false,
            ScenarioFactory = () => scenario = new LalaSpatialTacticsScenario(),
            Takeovers = [new Takeover(1f, new Vector2(0f, 0f))],
            WriteArtifactsOnFailure = false,
        });
        var stacks = scenario!.LastState!.Stacks[PartyRole.MainTank];
        Assert.That(run.Deaths.Any(d => d.Role == PartyRole.MainTank && d.ActionId is LalaActionId.MassiveExplosion or LalaActionId.LeftoverExplosion), Is.EqualTo(stacks != 2), run.ToString);
    }
}
