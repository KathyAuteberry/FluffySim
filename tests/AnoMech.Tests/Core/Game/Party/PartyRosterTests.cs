using AnoMech.Core.Game.Party;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.FruNative;

namespace AnoMech.Tests;

public class PartyRosterTests
{
    private static readonly PartyRole[] LightSeats = [PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps];

    private static PartyRole[] Filled(IReadOnlyList<PartySlot?> roster)
        => roster.Select((slot, i) => (slot, role: (PartyRole)i)).Where(s => s.slot is not null).Select(s => s.role).ToArray();

    [Test]
    public void LightPartyIsOneTankOneHealerAndTwoDps()
    {
        Assert.That(PartyLayout.LightParty.Seats, Is.EqualTo(LightSeats));
        Assert.That(PartyLayout.LightParty.IsFull, Is.False);
        Assert.That(PartyLayout.Full.Seats, Is.EqualTo(Enum.GetValues<PartyRole>()));
        Assert.That(PartyLayout.Full.IsFull, Is.True);
    }

    [Test]
    public void ExistingZonesKeepTheFullParty() => Assert.That(FruZone.P1.Zone.Party, Is.SameAs(PartyLayout.Full));

    [Test]
    public void LightPartyRosterFillsOnlyItsFourSeats()
    {
        var roster = new LocalPartyProvider { RoleOverride = PartyRole.MainTank }.Roster((uint)JobId.Warrior, PartyLayout.LightParty);
        Assert.That(roster, Has.Count.EqualTo(8));
        Assert.That(Filled(roster), Is.EqualTo(LightSeats));
        Assert.That(roster[(int)PartyRole.MainTank], Is.TypeOf<PlayerSlot>());
        Assert.That(LightSeats.Skip(1).Select(r => roster[(int)r]), Is.All.TypeOf<BotSlot>());
        Assert.That(((BotSlot)roster[(int)PartyRole.PhysRangedDps]!).Preset, Is.EqualTo(PartyPresets.Standard[(int)PartyRole.PhysRangedDps]));
    }

    [TestCase(JobId.Paladin, PartyRole.MainTank)]
    [TestCase(JobId.Warrior, PartyRole.MainTank)]
    [TestCase(JobId.Scholar, PartyRole.RegenHealer)]
    [TestCase(JobId.WhiteMage, PartyRole.RegenHealer)]
    [TestCase(JobId.Dragoon, PartyRole.MeleeDpsA)]
    [TestCase(JobId.Monk, PartyRole.MeleeDpsA)]
    [TestCase(JobId.Bard, PartyRole.PhysRangedDps)]
    [TestCase(JobId.BlackMage, PartyRole.PhysRangedDps)]
    public void PlayerTakesTheLightPartySeatOfTheirJobsKind(JobId job, PartyRole seat)
    {
        var roster = new LocalPartyProvider().Roster((uint)job, PartyLayout.LightParty);
        Assert.That(roster[(int)seat], Is.TypeOf<PlayerSlot>());
        Assert.That(Filled(roster), Is.EqualTo(LightSeats));
    }

    [Test]
    public void ARoleOverrideOutsideTheLayoutMovesToItsKindsSeat()
    {
        var roster = new LocalPartyProvider { RoleOverride = PartyRole.CasterDps }.Roster((uint)JobId.BlackMage, PartyLayout.LightParty);
        Assert.That(roster[(int)PartyRole.PhysRangedDps], Is.TypeOf<PlayerSlot>());
        Assert.That(roster[(int)PartyRole.CasterDps], Is.Null);
    }

    [Test]
    public void SoloLightPartySeatsOnlyThePlayer()
    {
        var roster = new LocalPartyProvider { RoleOverride = PartyRole.RegenHealer, Solo = true }.Roster((uint)JobId.WhiteMage, PartyLayout.LightParty);
        Assert.That(Filled(roster), Is.EqualTo(new[] { PartyRole.RegenHealer }));
    }

    [Test]
    public void FullLayoutRosterSeatsEveryRoleAsBefore()
    {
        var roster = new LocalPartyProvider { RoleOverride = PartyRole.CasterDps }.Roster((uint)JobId.BlackMage, PartyLayout.Full);
        Assert.That(Filled(roster), Is.EqualTo(Enum.GetValues<PartyRole>()));
        Assert.That(roster[(int)PartyRole.CasterDps], Is.TypeOf<PlayerSlot>());
        for (var i = 0; i < 7; i++)
            Assert.That(roster[i], Is.EqualTo(new BotSlot(PartyPresets.Standard[i])));
    }

    [Test]
    public void TheFullPartyUsesJapaneseSeatLabels()
    {
        Assert.That(Enum.GetValues<PartyRole>().Select(PartyLayout.Full.Label), Is.EqualTo(new[] { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" }));
    }

    [Test]
    public void TheLightPartyLabelsItsSeatsTankHealerAndTwoDps()
    {
        Assert.That(LightSeats.Select(PartyLayout.LightParty.Label), Is.EqualTo(new[] { "T", "H", "D1", "D2" }));
        Assert.That(PartyLayout.LightParty.Label(PartyRole.CasterDps), Is.EqualTo("D4"));
    }
}
