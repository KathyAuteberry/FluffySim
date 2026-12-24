using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.TeaNative.AlexanderPrime;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Core.Game.Planar;
using static AnoMech.Scenarios.TeaNative.TeaConstants;

namespace AnoMech.Tests;

public class ElementalAlexanderPrimeTests
{
    private const int Elemental = 1;

    [Test]
    public void InceptionFollowsTheGuide([Values] bool alexanderPrimeNorth)
    {
        var scenario = new TeaAlexanderPrimeScenario(P3Practice.Inception);
        var checks = 0;
        var run = Run(scenario, o => o.AlexanderPrimeNorth = alexanderPrimeNorth, p =>
        {
            Vector2 At(PartyRole role) => Flat(p.Member(role)!.Position);
            List<PartyRole> Nearest(Vector2 from) => PerRole.All.OrderBy(r => Vector2.Distance(At(r), from)).ToList();
            var towardAlexanderPrime = alexanderPrimeNorth ? -1f : 1f;
            var bruteJustice = new Vector2(-21.5f, 0f);
            var state = scenario.LastState!;
            if (p.Crossed(12f))
            {
                Assert.That(At(OffTank).Y, Is.LessThan(-5f));
                checks++;
            }
            if (p.Crossed(48.9f))
            {
                var crystals = state.CrystalHolders.Select(At).ToList();
                Assert.That(crystals.All(c => c.Y * towardAlexanderPrime < -6f), Is.True);
                Assert.That(crystals.Select(c => crystals.Where(o => o != c).Min(o => Vector2.Distance(o, c))), Is.All.InRange(10.05f, 11.5f));
                var orbs = state.OrbHolders.Select(At).ToList();
                Assert.That(orbs.Count(o => MathF.Abs(o.X) > 17f), Is.EqualTo(2));
                Assert.That(orbs.All(o => o.Y * towardAlexanderPrime > -1.5f), Is.True);
                checks++;
            }
            if (p.Crossed(60.1f))
            {
                Assert.That(Nearest(bruteJustice).Take(2), Is.EqualTo(new[] { MainTank, OffTank }));
                Assert.That(At(MainTank).Y * towardAlexanderPrime, Is.LessThan(-3f));
                Assert.That(PerRole.All.Where(r => !r.IsTank()).All(r => At(r).X < 0f && At(r).Y * towardAlexanderPrime > 10f), Is.True);
                checks++;
            }
            if (p.Crossed(62.2f))
            {
                Assert.That(Nearest(bruteJustice)[0], Is.EqualTo(OffTank));
                checks++;
            }
            if (p.Crossed(64.3f))
            {
                Assert.That(Nearest(bruteJustice)[0].IsTank(), Is.False);
                checks++;
            }
            if (p.Crossed(76.5f))
            {
                Assert.That(PerRole.All.All(r => p.Member(r)!.HasStatus(StatusId.EnigmaCodex)), Is.True);
                checks++;
            }
            if (p.Crossed(85.9f))
            {
                Assert.That(Nearest(Vector2.Zero).Take(3), Is.EquivalentTo(new[] { RegenHealer, ShieldHealer, state.RestrainingOrderDps }));
                Assert.That(At(RegenHealer).Y, Is.LessThan(-1.5f));
                Assert.That(At(ShieldHealer).Y, Is.GreaterThan(1.5f));
                Assert.That(At(state.RestrainingOrderDps).X, Is.LessThan(-1.5f));
                Assert.That(Nearest(bruteJustice)[^1], Is.EqualTo(OffTank));
                checks++;
            }
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(checks, Is.EqualTo(7));
    }

    [Test]
    public void WormholeFollowsNineStop([Values] bool bruteJusticeNorthWest, [Values] bool puddlesMirrored)
    {
        var scenario = new TeaAlexanderPrimeScenario(P3Practice.Wormhole);
        var checks = 0;
        var run = Run(scenario, o => (o.BruteJusticeNorthWest, o.PuddlesMirrored) = (bruteJusticeNorthWest, puddlesMirrored), p =>
        {
            Vector2 At(PartyRole role) => Flat(p.Member(role)!.Position);
            var state = scenario.LastState!;
            Vector2 Number(int n) => At(state.Numbers[n - 1]);
            if (p.Crossed(141.8f))
            {
                var bruteJustice = new Vector2(bruteJusticeNorthWest ? -15.2f : 15.2f, -15.2f);
                var opposite = bruteJusticeNorthWest ? 4 : 3;
                Assert.That(Vector2.Distance(Number(opposite), bruteJustice),
                    Is.EqualTo(PerRole.All.Max(r => Vector2.Distance(At(r), bruteJustice))).Within(0.01f));
                Assert.That(Number(7 - opposite).Length(), Is.GreaterThan(Number(opposite).Length() + 0.5f));
                checks++;
            }
            foreach (var (soak, west, east) in new[] { (146.4f, 5, 6), (150.6f, 7, 8), (154.8f, 1, 2) })
                if (p.Crossed(soak))
                {
                    var spots = TeaAlexanderPrimeScenario.WormholeSpots(puddlesMirrored);
                    Assert.That(Vector2.Distance(Number(west), Flat(spots[0])), Is.LessThan(8f));
                    Assert.That(Vector2.Distance(Number(east), Flat(spots[1])), Is.LessThan(8f));
                    checks++;
                }
            if (p.Crossed(165.5f))
            {
                foreach (var marked in state.Enumerations)
                {
                    var sharers = PerRole.All.Where(r => Vector2.Distance(At(r), At(marked)) < 5f).ToList();
                    Assert.That(sharers, Has.Count.EqualTo(3));
                    Assert.That(sharers.Any(r => r.IsTank()), Is.False);
                    Assert.That(sharers.Count(r => r is RegenHealer or PhysRangedDps), Is.EqualTo(At(marked).X < 0f ? 2 : 0));
                }
                checks++;
            }
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(checks, Is.EqualTo(5));
    }

    [Test]
    public void MeleesSwapOnlyWhenOneSideHoldsBothEnumerations()
    {
        foreach (var first in TeaAlexanderPrimeState.Dps)
        foreach (var second in TeaAlexanderPrimeState.Dps.Where(r => r > first))
        {
            PartyRole[] marked = [first, second];
            var west = PerRole.All.Where(r => TeaElementalP3Assignments.EnumerationSpot(r, marked).X < -1f).ToList();
            var swapped = marked is [MeleeDpsA, PhysRangedDps] or [MeleeDpsB, CasterDps];
            Assert.That(west, Is.EquivalentTo(new[] { RegenHealer, PhysRangedDps, swapped ? MeleeDpsB : MeleeDpsA }));
            Assert.That(marked.Count(west.Contains), Is.EqualTo(1));
        }
    }

    private static ScenarioRun Run(TeaAlexanderPrimeScenario scenario, Action<TeaAlexanderPrimeStateOverrides> configure, Action<ScenarioProbe> probe)
        => ScenarioRun.Execute(typeof(TeaAlexanderPrimeScenario), Elemental, Random.Shared.Next(), new ScenarioRunOptions
        {
            ScenarioFactory = () => scenario,
            Spectator = true,
            Overrides = o => configure((TeaAlexanderPrimeStateOverrides)o),
            Probe = probe,
        });
}
