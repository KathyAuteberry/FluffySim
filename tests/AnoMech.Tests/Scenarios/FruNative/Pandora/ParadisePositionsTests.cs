using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.FruNative.ParadiseRegained;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.FruNative.ParadiseRegained.FruParadiseRegainedState;

namespace AnoMech.Tests;

public class ParadisePositionsTests
{
    private const int Mana = 0;
    private const int Elemental = 1;

    private sealed class Track
    {
        public readonly Dictionary<PartyRole, List<(float Time, Vector3 Spot)>> Seats = Enum.GetValues<PartyRole>().ToDictionary(r => r, _ => new List<(float, Vector3)>());

        // Turned so the first tower lies south.
        public Vector3 At(PartyRole role, float time) => Seats[role].Last(s => s.Time <= time).Spot;

        public float Speed(PartyRole role, float from, float to) => Vector3.Distance(At(role, from), At(role, to)) / (to - from);
    }

    private static Track Run(int strat, int rotation, bool eastSecond, bool darkFirst, BotDifficulty difficulty = BotDifficulty.Easy, int seed = 3)
    {
        var track = new Track();
        var back = 2f * MathF.PI / 3f * rotation;
        var run = ScenarioRun.Execute(typeof(FruParadiseRegainedScenario), strat, seed, new()
        {
            BotDifficulty = difficulty,
            Overrides = o =>
            {
                var settings = (FruParadiseRegainedStateOverrides)o;
                settings.Rotation = rotation;
                settings.EastSecond = eastSecond;
                settings.DarkFirst = darkFirst;
            },
            Probe = p =>
            {
                foreach (var role in Enum.GetValues<PartyRole>())
                    if (p.Member(role) is { } member)
                        track.Seats[role].Add((p.Time, Vector3.Transform(member.Position, Quaternion.CreateFromAxisAngle(Vector3.UnitY, back))));
            },
        });
        Assert.That(run.Passed, run.ToString);
        return track;
    }

    private static readonly Vector3 FirstTower = new(0f, 0f, 7f);

    [Test, Combinatorial]
    public void ManaMainTankStandsOppositeTheFirstTowerAndThenGoesInOrOut([Values(0, 1, 2)] int rotation, [Values] bool eastSecond, [Values] bool darkFirst, [Values] BotDifficulty difficulty)
    {
        var track = Run(Mana, rotation, eastSecond, darkFirst, difficulty);

        Assert.That(track.Seats[MainTank].Where(s => s.Time is > 6f and < 15.8f).Min(s => Vector3.Distance(s.Spot, FirstTower)), Is.GreaterThan(TowerRadius));
        foreach (var time in new[] { 10.5f, 13f, TowerHitAt(0) })
            Assert.That(Vector3.Distance(track.At(MainTank, time), new Vector3(0f, 0f, -7f)), Is.LessThan(1f), $"{time}");
        Assert.That(track.At(MainTank, TowerHitAt(1)).Length(), darkFirst ? Is.GreaterThan(13.5f) : Is.LessThan(3f));
    }

    [Test, Combinatorial]
    public void HealersSoakThenSprintClearOfTheSecondCleaveWithoutTakingTheBuster([Values(Mana, Elemental)] int strat, [Values(0, 1, 2)] int rotation, [Values] bool darkFirst)
    {
        var track = Run(strat, rotation, eastSecond: true, darkFirst);

        foreach (var healer in new[] { RegenHealer, ShieldHealer })
        {
            Assert.That(Vector3.Distance(track.At(healer, 11f), FirstTower), Is.LessThan(TowerRadius));
            Assert.That(Vector3.Distance(track.At(healer, TowerHitAt(0)), FirstTower), Is.LessThan(TowerRadius));
            Assert.That(track.At(healer, TowerHitAt(1)).Z, Is.LessThan(-2.5f));
            Assert.That(track.Seats[healer].Where(s => s.Time is > 16.2f and < 19.2f).Zip(track.Seats[healer].Where(s => s.Time is > 16.7f and < 19.2f),
                (a, b) => Vector3.Distance(a.Spot, b.Spot) / (b.Time - a.Time)).Max(), Is.GreaterThan(AiManager.RunSpeed + 1f));
            var tank = track.At(MainTank, 20.2f).Length();
            Assert.That(track.At(healer, 20.2f).Length(), darkFirst ? Is.LessThan(tank) : Is.GreaterThan(tank));
        }
    }

    [Test, Combinatorial]
    public void EveryoneIsInPlaceWellBeforeTheFirstCleaveAndThenStandsStill([Values(Mana, Elemental)] int strat, [Values(0, 1, 2)] int rotation, [Values] bool darkFirst)
    {
        var track = Run(strat, rotation, eastSecond: false, darkFirst);

        foreach (var role in Enum.GetValues<PartyRole>())
            Assert.That(Vector3.Distance(track.At(role, 13.2f), track.At(role, TowerHitAt(0))), Is.LessThan(0.1f), $"{role}");
    }

    [Test, Combinatorial]
    public void ElementalMainTankTakesTheCleaveInTheLeftTowerForDarkAndTheRightForLight([Values(0, 1, 2)] int rotation, [Values] bool darkFirst)
    {
        var track = Run(Elemental, rotation, eastSecond: true, darkFirst);

        Assert.That(Vector3.Distance(track.At(MainTank, TowerHitAt(0)), new Vector3(darkFirst ? -6.06f : 6.06f, 0f, -3.5f)), Is.LessThan(1f));
        Assert.That(track.At(MainTank, 20.2f).Length(), darkFirst ? Is.InRange(9f, 11f) : Is.LessThan(3f));
    }
}
