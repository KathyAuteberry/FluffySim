using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.AloaloNative.StaticeTrickReload;

namespace AnoMech.Tests;

public class StaticeTrickReloadTests
{
    // Retail loads: LLLLLMLM (spread first, slice 5) and MLLMLLLL (stack first, slice 3).
    [TestCase(false, 5, "LLLLLMLM")]
    [TestCase(true, 3, "MLLMLLLL")]
    public void TheLoadsSpellTheOrderAndTheSlice(bool stackFirst, int slice, string loads)
    {
        var state = new StaticeTrickReloadState(new Rng(1), new() { StackFirst = stackFirst, SafeSlice = slice });
        Assert.That(string.Concat(state.Misloads.Select(m => m ? 'M' : 'L')), Is.EqualTo(loads));
    }

    [Test]
    public void TheSlicesRunClockwiseFromNorth()
    {
        Assert.That(Vector2.Distance(StaticeTrickReloadState.SliceAt(1), new Vector2(0f, -12f)), Is.LessThan(0.01f));
        Assert.That(Vector2.Distance(StaticeTrickReloadState.SliceAt(2), new Vector2(10.39f, -6f)), Is.LessThan(0.01f));
    }

    [Test]
    public void TheBotsClearEveryVariant([Values(false, true)] bool stackFirst, [Range(1, 6)] int slice, [Values(0, 1, 3)] int lit)
    {
        var run = ScenarioRun.Execute(typeof(StaticeTrickReloadScenario), 0, slice + lit, new()
        {
            Overrides = o =>
            {
                var overrides = (StaticeTrickReloadStateOverrides)o;
                overrides.StackFirst = stackFirst;
                overrides.SafeSlice = slice;
                overrides.LitBomb = lit;
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void StandingInAnUnsafeSliceDies()
    {
        var run = ScenarioRun.Execute(typeof(StaticeTrickReloadScenario), 0, 2, new()
        {
            PlayerRole = PartyRole.MainTank,
            Overrides = o => ((StaticeTrickReloadStateOverrides)o).SafeSlice = 4,
            Takeovers = [new Takeover(36f, new Vector2(0f, -9f))],
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Any(d => d.Role == PartyRole.MainTank), run.ToString);
    }
}
