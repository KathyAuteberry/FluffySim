using AnoMech.Core.Game.Party;
using AnoMech.Multiplayer;

namespace AnoMech.Tests;

public class LobbyPartyProviderTests
{
    private static readonly Guid Other = new("6f1c2a52-6a6b-4b8e-9d1e-6c7f2b1a9e01");

    private static MultiplayerManager Lobby(params (PartyRole Role, Guid Peer)[] claims)
    {
        FakeGame.Install();
        DalamudServices.Install(nameof(Plugin.Config), new Configuration());
        var lobby = new MultiplayerManager();
        foreach (var (role, peer) in claims) lobby.Session.ClaimedBy[role] = peer;
        return lobby;
    }

    [TestCase(false)]
    [TestCase(true)]
    public void LightPartyRosterLeavesTheOtherSeatsEmpty(bool isPeer)
    {
        using var lobby = Lobby((PartyRole.RegenHealer, Guid.Empty), (PartyRole.MeleeDpsA, Other));
        var roster = new LobbyPartyProvider(lobby, isPeer).Roster(0, PartyLayout.LightParty);
        Assert.That(roster[(int)PartyRole.RegenHealer], Is.TypeOf<PlayerSlot>());
        Assert.That(roster[(int)PartyRole.MeleeDpsA], Is.TypeOf<PuppetSlot>());
        var free = isPeer ? typeof(PuppetSlot) : typeof(BotSlot);
        Assert.That(roster[(int)PartyRole.MainTank], Is.TypeOf(free));
        Assert.That(roster[(int)PartyRole.PhysRangedDps], Is.TypeOf(free));
        foreach (var role in Enum.GetValues<PartyRole>().Where(r => !PartyLayout.LightParty.Has(r)))
            Assert.That(roster[(int)role], Is.Null, role.ToString());
    }

    [Test]
    public void ASeatOutsideTheLayoutRefusesTheStart()
    {
        using var lobby = Lobby((PartyRole.MainTank, Guid.Empty), (PartyRole.CasterDps, Other));
        var provider = new LobbyPartyProvider(lobby, false);
        Assert.That(provider.SeatingRefusal(PartyLayout.LightParty), Does.Contain(nameof(PartyRole.CasterDps)));
        Assert.That(provider.SeatingRefusal(PartyLayout.Full), Is.Null);
    }

    [Test]
    public void SeatsInsideTheLayoutAreAccepted()
    {
        using var lobby = Lobby((PartyRole.MainTank, Guid.Empty), (PartyRole.PhysRangedDps, Other));
        var provider = new LobbyPartyProvider(lobby, false);
        Assert.That(provider.SeatingRefusal(PartyLayout.LightParty), Is.Null);
    }
}
