#pragma warning disable CA1416
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios;
using AnoMech.Scenarios.FruNative;
using AnoMech.Scenarios.Top;
using static AnoMech.Core.EnemyActions.Distribution;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;

namespace AnoMech.Tests;

public class SimPartyTests
{
    private static readonly PartyRole[] LightSeats = [PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps];

    private sealed record LightPartyRun(FakeGame Fake, Game Game, List<PartyRole> Deaths) : IDisposable
    {
        public SimParty Party => Game.World.Party;
        public void Dispose() => Game.Dispose();
    }

    private static LightPartyRun Start(LightPartyScenario scenario, PartyRole role = PartyRole.MainTank, float seconds = 0.5f)
    {
        var fake = FakeGame.Install();
        fake.BattleCharas.Player.ClassJob = PartyPresets.Standard[(int)role].ClassJob;
        DalamudServices.Install(nameof(Plugin.Config), new Configuration());
        var game = new Game();
        DalamudServices.Install(nameof(Plugin.Game), game);
        var deaths = new List<PartyRole>();
        game.PartyMemberKilled += (r, _, _, _) => deaths.Add(r);
        string? refusal = null;
        game.EnterAndStart(new(scenario, new LocalPartyProvider { RoleOverride = role }, null, 0, 7), SessionMode.Local, r => refusal ??= r);
        for (var frame = 0; frame < 1200 && refusal is null && (game.ActiveScenario is null || game.World.Events.Elapsed < seconds); frame++)
            fake.Frame(1f / 60f, game.Tick);
        Assert.That(refusal, Is.Null);
        Assert.That(game.ActiveScenario, Is.SameAs(scenario));
        return new LightPartyRun(fake, game, deaths);
    }

    [Test]
    public void FourSeatScenarioSeatsOnlyItsFourSeats()
    {
        using var run = Start(new LightPartyScenario());
        Assert.That(run.Party.Layout, Is.SameAs(PartyLayout.LightParty));
        Assert.That(run.Party.FilledSlots().Select(s => s.role), Is.EqualTo(LightSeats));
        Assert.That(run.Party.Player, Is.Not.Null);
        Assert.That(run.Party.PlayerRole, Is.EqualTo(PartyRole.MainTank));
        Assert.That(LightSeats.Skip(1).Select(run.Party.Get), Is.All.TypeOf<SimPartyNpc>());
        Assert.That(new[] { PartyRole.OffTank, PartyRole.ShieldHealer, PartyRole.MeleeDpsB, PartyRole.CasterDps }.Select(run.Party.Get), Is.All.Null);
    }

    [Test]
    public void ActiveMembersAreTheFourSeated()
    {
        using var run = Start(new LightPartyScenario());
        Assert.That(run.Party.ActiveMembers().ToList(), Has.Count.EqualTo(4));
        run.Party.Get(PartyRole.MeleeDpsA)!.Die(0, "test");
        Assert.That(run.Party.ActiveMembers().ToList(), Has.Count.EqualTo(3));
        Assert.That(run.Party.AllMembers().ToList(), Has.Count.EqualTo(4));
    }

    [Test]
    public void PartyHudListsTheFourMembersWithThePlayerFirst()
    {
        using var run = Start(new LightPartyScenario(), PartyRole.PhysRangedDps);
        var hud = run.Fake.PartyHud.Members;
        Assert.That(hud.Select(m => m.Role), Is.EqualTo(new[] { PartyRole.PhysRangedDps, PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.MeleeDpsA }));
        Assert.That(hud.Select(m => m.Actor).Distinct().Count(), Is.EqualTo(4));
    }

    [Test]
    public void ACasterPlayerTakesTheRangedSeat()
    {
        using var run = Start(new LightPartyScenario(), PartyRole.CasterDps);
        Assert.That(run.Party.PlayerRole, Is.EqualTo(PartyRole.PhysRangedDps));
        Assert.That(run.Party.Get(PartyRole.CasterDps), Is.Null);
    }

    [Test]
    public void RandomPicksStayInsideTheLayout()
    {
        using var run = Start(new LightPartyScenario());
        var rng = new Rng(3);
        var picks = Enumerable.Range(0, 200).Select(_ => run.Party.GetRandom(rng)).ToList();
        Assert.That(picks, Is.All.Not.Null);
        Assert.That(picks.Select(p => ((ISimPartyMember)p!).Role).Distinct(), Is.EquivalentTo(LightSeats));
    }

    [Test]
    public void AFourPlayerStackIsFullWithFour()
    {
        using var run = Start(new LightPartyScenario { StackMin = 4 }, seconds: 4f);
        Assert.That(run.Game.Status, Is.EqualTo(SessionStatus.Succeeded));
        Assert.That(run.Deaths, Is.Empty);
    }

    [Test]
    public void TheEmptySeatsDoNotCountTowardsAStack()
    {
        using var run = Start(new LightPartyScenario { StackMin = 5 }, seconds: 4f);
        Assert.That(run.Deaths, Is.EquivalentTo(LightSeats));
    }

    [Test]
    public void ReseatingWithTheFullLayoutFillsEverySeat()
    {
        using var run = Start(new LightPartyScenario());
        run.Game.World.SeatParty(new LocalPartyProvider { RoleOverride = PartyRole.MainTank }.Roster((uint)JobId.Warrior, PartyLayout.Full), PartyLayout.Full);
        Assert.That(run.Party.Layout, Is.SameAs(PartyLayout.Full));
        Assert.That(run.Party.FilledSlots().Select(s => s.role), Is.EqualTo(Enum.GetValues<PartyRole>()));
        Assert.That(run.Party.ActiveMembers().ToList(), Has.Count.EqualTo(8));
    }

    // Everyone gathers on the centre at 0.5 s; a stack on the tank there covers whoever is seated.
    private sealed class LightPartyScenario : IScenario
    {
        public string Name => "Light party";
        public IPhase Phase => FruZone.P1;
        public PartyLayout Party => PartyLayout.LightParty;
        public IReadOnlyList<IScenarioAi> AiStrats => [];
        public int? StackMin { get; init; }

        public void Run(SimWorld world, int? selectedAi)
        {
            if (StackMin is not { } min)
            {
                world.Events.Add(30f, () => { });
                return;
            }
            var caster = world.SpawnEnemy(new EnemySpawnConfig(15724))!;
            world.Events.Add(0.5f, () =>
            {
                foreach (var member in world.Party.AllMembers())
                    member.SetPosition(new Placement(new Vector3(0f, 0f, 1f), 0f));
            });
            world.Events.Add(1f, () => caster.Cast(TopActions.Spotlight with
            {
                Cast = new() { CastSecondsOverride = 0 },
                Effects = [Damage(split: Stack(min))],
            }, world.Party.Get(PartyRole.MainTank)));
            world.Events.Add(3f, () => { });
        }
    }
}
