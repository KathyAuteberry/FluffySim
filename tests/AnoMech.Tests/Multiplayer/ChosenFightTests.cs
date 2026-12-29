using System.Reflection;
using AnoMech.Multiplayer;
using AnoMech.Scenarios;
using AnoMech.Scenarios.DsrNative.Strength2;
using AnoMech.Scenarios.FruNative.DiamondDust;

namespace AnoMech.Tests;

// The host's pick as a guest whose list of fights is another one finds it.
public class ChosenFightTests
{
    private static readonly PeerBuildInfo Build = new("4.3.0.0", "AAAA");

    private static IScenario Of<T>(TestClient client) => client.Game.Catalog.Scenarios.Single(s => s.GetType() == typeof(T));
    private static int IndexOf(TestClient client, IScenario scenario) => client.Game.Catalog.Scenarios.ToList().IndexOf(scenario);
    private static IScenario? Shown(TestClient client)
    {
        IScenario? shown = null;
        client.Do(() => shown = client.Multiplayer.TryResolveScenario());
        return shown;
    }

    private static void Pick<T>(Room room)
    {
        room.Host.Do(() => room.Host.Multiplayer.PublishSelectedScenario(Of<T>(room.Host)));
        room.Run(0.5);
    }

    // As a host whose own list has that id in the picked fight's place.
    private static void PickUnder<T>(Room room, string id)
    {
        Pick<T>(room);
        room.Host.Multiplayer.Session.ScenarioId = id;
        room.GuestTakesASeat();
    }

    [TestCase(null)]
    [TestCase(0, Description = "a 4.2.0 host")]
    [TestCase(1, Description = "a 4.2.0 guest")]
    public void AGuestShowsTheHostsPick(int? on420)
    {
        var room = new Room(Build, Build, on420);
        Pick<DsrStrength2Scenario>(room);
        Assert.That(Shown(room.Guest), Is.SameAs(Of<DsrStrength2Scenario>(room.Guest)));
        Assert.That(room.Guest.Multiplayer.Session.ScenarioId, on420 == null ? Is.EqualTo(Of<DsrStrength2Scenario>(room.Host).FullName()) : Is.Null);
    }

    [Test]
    public void TheIdDecidesOverThePlace()
    {
        var room = new Room(Build, Build);
        PickUnder<FruDiamondDustScenario>(room, Of<DsrStrength2Scenario>(room.Host).FullName());
        Assert.That(room.Guest.Multiplayer.Session.ScenarioIndex, Is.EqualTo(IndexOf(room.Host, Of<FruDiamondDustScenario>(room.Host))));
        Assert.That(Shown(room.Guest), Is.SameAs(Of<DsrStrength2Scenario>(room.Guest)));
    }

    // Its index is another fight's in the guest's list.
    [Test]
    public void AFightTheGuestLacksDoesNotStart()
    {
        var room = new Room(Build, Build);
        var id = Of<FruDiamondDustScenario>(room.Host).FullName();
        TakeOutOfCatalog(room.Guest, id);
        room.GuestTakesASeat();
        room.Host.Do(() => room.Host.Multiplayer.StartScenario(new ScenarioSelection(Of<FruDiamondDustScenario>(room.Host), 0, 0, 1, null)));
        room.Run(2);
        Assert.That(Shown(room.Guest), Is.Null);
        room.Guest.Do(() => Assert.That(room.Guest.Multiplayer.MissingScenario, Is.EqualTo(id)));
        Assert.That(room.Host.Multiplayer.StartCheckFailureReason, Does.Contain("Guest").And.Contain("doesn't have the fight"));
        foreach (var client in new[] { room.Host, room.Guest }) Assert.That(client.Fake.Zone.IsActive, Is.False, client.Name);
    }

    private static void TakeOutOfCatalog(TestClient client, string id)
    {
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        IReadOnlyList<IScenario> rest = client.Game.Catalog.Scenarios.Where(s => s.FullName() != id).ToList();
        var catalog = typeof(ScenarioCatalog).GetConstructor(hidden, [typeof(IReadOnlyList<IScenario>)])!.Invoke([rest]);
        typeof(AnoMech.Core.Game.Game).GetField("<Catalog>k__BackingField", hidden)!.SetValue(client.Game, catalog);
    }

    [Test]
    public void AFightEveryoneHasStarts()
    {
        var room = new Room(Build, Build);
        room.GuestTakesASeat();
        room.Host.Do(() => room.Host.Multiplayer.StartScenario(new ScenarioSelection(Of<FruDiamondDustScenario>(room.Host), 0, 0, 1, null)));
        room.Run(2);
        Assert.That(room.Host.Multiplayer.StartCheckFailureReason, Is.Null);
        foreach (var client in new[] { room.Host, room.Guest }) Assert.That(client.Fake.Zone.IsActive, Is.True, client.Name);
        Assert.That(Shown(room.Guest), Is.SameAs(Of<FruDiamondDustScenario>(room.Guest)));
    }
}
