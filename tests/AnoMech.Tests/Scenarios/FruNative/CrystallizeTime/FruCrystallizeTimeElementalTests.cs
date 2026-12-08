using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Game;
using AnoMech.Scenarios.FruNative;
using AnoMech.Scenarios.FruNative.CrystallizeTime;

namespace AnoMech.Tests;

public class FruCrystallizeTimeElementalTests
{
    private const int Elemental = 1;

    [Test, Combinatorial]
    public void EachBlueDebuffCleansesAtItsOwnWaymark([Values] CrystallizeCorner corner, [Values] bool slowNorthwest, [Values] BotDifficulty difficulty)
    {
        var scenario = new FruCrystallizeTimeScenario();
        var inspected = false;
        var run = ScenarioRun.Execute(typeof(FruCrystallizeTimeScenario), Elemental, 11, new()
        {
            ScenarioFactory = () => scenario,
            BotDifficulty = difficulty,
            Overrides = o =>
            {
                var settings = (FruCrystallizeTimeStateOverrides)o;
                settings.Corner = corner;
                settings.SlowNorthwest = slowNorthwest;
            },
            Probe = p =>
            {
                if (p.Crossed(20f)) Assert.That(p.World.SoftMarkers.Count, Is.Zero);
                if (!p.Crossed(FruCrystallizeTimeState.ReturnSavedAt)) return;
                inspected = true;
                var state = scenario.LastState!;
                Assert.That(state.PuddleConsumers, Has.Count.EqualTo(4));
                var order = state.AllDragonPuddles.OrderBy(d => d.Value.X).Select(d => state.Debuff(state.PuddleConsumers[d.Key])).ToArray();
                Assert.That(order, Is.EqualTo(new[]
                {
                    CrystallizeDebuff.BlueEruption, CrystallizeDebuff.BlueIce, CrystallizeDebuff.BlueWater, CrystallizeDebuff.BlueDarkness,
                }));
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(inspected, Is.True);
    }

    [Test, Combinatorial]
    public void BlueCleansesSitByTheirElementalWaymark([Values] CrystallizeCorner corner, [Values] bool slowNorthwest)
    {
        var waymarks = FruZone.Instance.WaymarkPresets.Single(p => p.Name == "Elemental").Markers.ToDictionary(m => m.Slot, m => m.Offset);
        var spot = new Dictionary<CrystallizeDebuff, WaymarkSlot>
        {
            [CrystallizeDebuff.BlueEruption] = WaymarkSlot.D,
            [CrystallizeDebuff.BlueDarkness] = WaymarkSlot.B,
            [CrystallizeDebuff.BlueIce] = WaymarkSlot.Four,
            [CrystallizeDebuff.BlueWater] = WaymarkSlot.Three,
        };
        var scenario = new FruCrystallizeTimeScenario();
        var inspected = false;
        var run = ScenarioRun.Execute(typeof(FruCrystallizeTimeScenario), Elemental, 5, new()
        {
            ScenarioFactory = () => scenario,
            Overrides = o =>
            {
                var settings = (FruCrystallizeTimeStateOverrides)o;
                settings.Corner = corner;
                settings.SlowNorthwest = slowNorthwest;
            },
            Probe = p =>
            {
                if (!p.Crossed(FruCrystallizeTimeState.ReturnSavedAt)) return;
                inspected = true;
                var state = scenario.LastState!;
                foreach (var (dropper, puddle) in state.AllDragonPuddles)
                {
                    var debuff = state.Debuff(state.PuddleConsumers[dropper]);
                    Assert.That(Vector3.Distance(puddle, waymarks[spot[debuff]]), Is.LessThan(5f), debuff.ToString());
                }
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(inspected, Is.True);
    }

    [Test]
    public void WestRedPlayersFollowThePartyFinderOrder([Values(0, 1, 2, 3, 4, 5, 6, 7)] int seed)
    {
        PartyRole[] order = [PartyRole.RegenHealer, PartyRole.ShieldHealer, PartyRole.MainTank, PartyRole.OffTank,
            PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];
        var scenario = new FruCrystallizeTimeScenario();
        var run = ScenarioRun.Execute(typeof(FruCrystallizeTimeScenario), Elemental, seed, new()
        {
            ScenarioFactory = () => scenario,
            Probe = p =>
            {
                if (!p.Crossed(22.7f)) return;
                foreach (var debuff in new[] { CrystallizeDebuff.RedAero, CrystallizeDebuff.RedIce })
                {
                    var pair = scenario.LastState!.Holders(debuff).OrderBy(r => Array.IndexOf(order, r)).ToArray();
                    Assert.That(p.Member(pair[0])!.Position.X, Is.Negative);
                    Assert.That(p.Member(pair[1])!.Position.X, Is.Positive);
                }
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test, Combinatorial]
    public void EachLightPartyLeadsOneHallowedWingsWithoutKnockbackImmunity([Values] CrystallizeCorner corner, [Values] bool tankMitigation)
    {
        var scenario = new FruCrystallizeTimeScenario();
        var before = new Dictionary<PartyRole, Vector3>();
        var landed = 0;
        var run = ScenarioRun.Execute(typeof(FruCrystallizeTimeScenario), Elemental, 3, new()
        {
            ScenarioFactory = () => scenario,
            Overrides = o =>
            {
                var settings = (FruCrystallizeTimeStateOverrides)o;
                settings.Corner = corner;
                settings.RequireTankMitigation = tankMitigation;
            },
            Probe = p =>
            {
                var state = scenario.LastState!;
                var party = Enum.GetValues<PartyRole>();
                if (p.Crossed(54f) || p.Crossed(58.2f))
                {
                    var second = p.Time > 56f;
                    var wall = state.WaveOrigin(second, 0);
                    var closest = party.OrderByDescending(r => Vector3.Dot(p.Member(r)!.Position, wall)).ToArray();
                    var groupOneLeads = second == (corner is CrystallizeCorner.NE or CrystallizeCorner.SW);
                    var leadingTank = groupOneLeads ? PartyRole.MainTank : PartyRole.OffTank;
                    Assert.That(closest[0], Is.EqualTo(leadingTank));
                    Assert.That(closest[4], Is.EqualTo(groupOneLeads ? PartyRole.OffTank : PartyRole.MainTank));
                    Assert.That(closest.Take(4), Is.EquivalentTo(party.Where(r => (int)r % 2 == (groupOneLeads ? 0 : 1))));
                    Assert.That(party.Any(r => p.Member(r)!.HasStatus(1209) || p.Member(r)!.HasStatus(160)), Is.False);
                    foreach (var role in party) before[role] = p.Member(role)!.Position;
                }
                if (!p.Crossed(57.5f) && !p.Crossed(61.5f)) return;
                landed++;
                var away = -Vector3.Normalize(state.WaveOrigin(p.Time > 60f, 0));
                foreach (var role in party)
                    Assert.That(Vector3.Dot(p.Member(role)!.Position - before[role], away), Is.GreaterThan(15f), role.ToString());
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(landed, Is.EqualTo(2));
    }
}
