using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;
using AnoMech.Scenarios.TopNative.HelloWorld;
using AnoMech.Scenarios.TopNative.OversampledWaveCannon;
using AnoMech.Scenarios.TopNative.Pantokrator;
using AnoMech.Scenarios.TopNative.Transition;
using Game = AnoMech.Core.Game.Game;

namespace AnoMech.Tests;

// What a solo player picks for themself, through the calls the settings rows make: the rows edit
// whichever seat the window last showed, which solo must not matter.
public class TopSoloSettingsTests
{
    private const PartyRole SeatTheWindowShows = PartyRole.MainTank;
    private static readonly IEnumerable<int> Seeds = Enumerable.Range(0, 50);

    private Game game = null!;
    private FakeGame fake = null!;

    [SetUp]
    public void PlaySolo()
    {
        fake = FakeGame.Install();
        DalamudServices.Install(nameof(Plugin.Multiplayer), null!);
        DalamudServices.Install(nameof(Plugin.Config), new Configuration());
        PerRole.ForceSeats = false;
        game = new Game();
        DalamudServices.Install(nameof(Plugin.Game), game);
    }

    [TearDown]
    public void EndGame() => game.Dispose();

    // Every fixed role, then Role on Auto, where the seat follows the job.
    private static IEnumerable<TestCaseData> EverySeat()
        => PerRole.All.SelectMany(role => new[]
        {
            new TestCaseData(role, role).SetArgDisplayNames($"{role}"),
            new TestCaseData(null, role).SetArgDisplayNames($"Auto as {PartyPresets.Standard[(int)role].Name}"),
        });

    private SimParty Seat(PartyRole? chosen, PartyRole jobOf)
    {
        var job = PartyPresets.Standard[(int)jobOf].ClassJob;
        fake.BattleCharas.Player.ClassJob = job;
        var roster = new LocalPartyProvider { RoleOverride = chosen }.Roster(job, PartyLayout.Full);
        game.World.Party.Apply(roster, PartyLayout.Full, game.World);
        Assert.That(game.World.Party.PlayerRole, Is.EqualTo(chosen ?? PartyPresets.SkipRoleForJob(job)));
        return game.World.Party;
    }

    [TestCaseSource(nameof(EverySeat))]
    public void OversampledMonitorChoiceReachesTheFight(PartyRole? chosen, PartyRole jobOf)
    {
        var party = Seat(chosen, jobOf);
        foreach (var monitor in new[] { true, false })
        {
            var overrides = new TopOversampledWaveCannonStateOverrides();
            overrides.Monitor.Set(SeatTheWindowShows, monitor);
            foreach (var seed in Seeds)
            {
                var state = new TopOversampledWaveCannonState(new Rng(seed), party, overrides);
                Assert.That(state.Monitors.Contains(party.PlayerRole), Is.EqualTo(monitor), $"seed {seed}");
                Assert.That(state.Monitors, Has.Count.EqualTo(3), $"seed {seed}");
            }
        }
    }

    [TestCaseSource(nameof(EverySeat))]
    public void TransitionDebuffChoiceReachesTheFight(PartyRole? chosen, PartyRole jobOf)
    {
        var party = Seat(chosen, jobOf);
        foreach (var debuff in Enum.GetValues<SniperDebuff>())
        {
            var overrides = new TopTransitionStateOverrides();
            overrides.Debuff.Set(SeatTheWindowShows, debuff);
            foreach (var seed in Seeds)
                Assert.That(new TopTransitionState(new Rng(seed), party, overrides).Debuffs[party.PlayerRole], Is.EqualTo(debuff), $"seed {seed}");
        }
    }

    [TestCaseSource(nameof(EverySeat))]
    public void HelloWorldFirstLoopChoiceReachesTheFight(PartyRole? chosen, PartyRole jobOf)
    {
        var party = Seat(chosen, jobOf);
        foreach (var role in Enum.GetValues<HelloRole>())
        {
            var overrides = new TopHelloWorldStateOverrides();
            overrides.FirstRole.Set(SeatTheWindowShows, role);
            foreach (var seed in Seeds)
                Assert.That(new TopHelloWorldState(new Rng(seed), party, overrides).RoleOf(party.PlayerRole, 0), Is.EqualTo(role), $"seed {seed}");
        }
    }

    [TestCaseSource(nameof(EverySeat))]
    public void PantokratorWaveCannonChoiceReachesTheFightExceptForTanks(PartyRole? chosen, PartyRole jobOf)
    {
        var party = Seat(chosen, jobOf);
        foreach (var first in new[] { true, false })
        {
            var overrides = new TopPantokratorStateOverrides();
            overrides.FirstWaveCannon.Set(SeatTheWindowShows, first);
            foreach (var seed in Seeds)
            {
                var state = new TopPantokratorState(new Rng(seed), party, overrides);
                Assert.That(state.FirstWaveCannon.Contains(party.PlayerRole), Is.EqualTo(first && !party.PlayerRole.IsTank()), $"seed {seed}");
                Assert.That(state.SecondWaveCannon.Contains(party.PlayerRole), Is.EqualTo(!first && !party.PlayerRole.IsTank()), $"seed {seed}");
            }
        }
    }
}
