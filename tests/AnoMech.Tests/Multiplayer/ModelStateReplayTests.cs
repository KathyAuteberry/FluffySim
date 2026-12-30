using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Multiplayer;

namespace AnoMech.Tests;

public class ModelStateReplayTests
{
    private const uint ModelStateCategory = 0x3F;

    [Test]
    public void AGuestHeldInTheAirComesDownWhenTheHostsRunIsCleared()
    {
        var fake = FakeGame.Install();
        using var world = new SimWorld(new EventScheduler());
        var natives = PeerNatives.Install();
        try
        {
            var own = natives.LocalPlayer.Inner;
            var replay = new PacketReplay(natives, world, PartyRole.CasterDps);
            replay.Apply(new ControlPacket(PacketActor.Seat(PartyRole.CasterDps), ModelStateCategory, [28, 0, 0, 0, 0, 0, 0, 0]));
            Assert.That(own.ModelState, Is.EqualTo(28));
            replay.Clear();
            Assert.That(own.ModelState, Is.Zero);
            var sent = Sent(fake);
            replay.Clear();
            Assert.That(Sent(fake), Is.EqualTo(sent), "nothing to undo, nothing sent");
        }
        finally { natives.Uninstall(); }
    }

    private static int Sent(FakeGame fake) => fake.BattleCharas.Timeline.Rows.Count(r => r["kind"] == "ac_self" && r["id"] == $"0x{ModelStateCategory:X}");
}
