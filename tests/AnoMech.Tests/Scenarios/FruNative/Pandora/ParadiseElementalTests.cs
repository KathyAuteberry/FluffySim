using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.FruNative.Pandora;
using AnoMech.Scenarios.FruNative.ParadiseRegained;

namespace AnoMech.Tests;

public class ParadiseElementalTests
{
    [Test, Combinatorial]
    public void RangedTakeTheLeftTowerAndMeleeTheRight([Values(0, 1, 2)] int rotation, [Values] bool eastSecond, [Values] bool darkFirst)
    {
        var scenario = new FruParadiseRegainedScenario();
        var inspected = 0;
        var run = ScenarioRun.Execute(typeof(FruParadiseRegainedScenario), 1, 5, new()
        {
            ScenarioFactory = () => scenario,
            Overrides = o =>
            {
                var settings = (FruParadiseRegainedStateOverrides)o;
                settings.Rotation = rotation;
                settings.EastSecond = eastSecond;
                settings.DarkFirst = darkFirst;
            },
            Probe = p =>
            {
                for (var tower = 0; tower < 3; tower++)
                {
                    if (!p.Crossed(FruParadiseRegainedState.TowerHitAt(tower) + .04f)) continue;
                    var state = scenario.LastState!;
                    var occupants = p.World.Party.ActiveMembers()
                        .Where(m => Vector3.Distance(m.Position, state.TowerPosition(tower)) < 3)
                        .Select(m => ((ISimPartyMember)m).Role).Where(r => !r.IsTank()).ToArray();
                    Assert.That(occupants, Is.EquivalentTo(Enum.GetValues<PartyRole>()
                        .Where(r => FruParadiseRegainedElementalAi.FixedTower(state, r) == tower)));
                    inspected++;
                }
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(inspected, Is.EqualTo(3));
    }

    [Test]
    public void EveryP5EntryOffersElemental()
    {
        IScenario[] entries = [new FruPandoraSequenceScenario(), new FruPandorasBoxScenario(), new FruPolarizingStrikesScenario(),
            new FruParadiseRegainedScenario(), new AnoMech.Scenarios.FruNative.FulgentBlade.FruFulgentBladeScenario()];
        foreach (var entry in entries) Assert.That(entry.AiStrats[1].Group, Is.EqualTo("Elemental"));
    }
}
