using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Aloalo.AloaloConstants;

namespace AnoMech.Scenarios.Aloalo;

// Another Aloalo Island (normal criterion). Each boss fights in its own room of the one territory,
// so each room is a zone with its own origin and entrance barrier.
public sealed class AloaloZone : IZone
{
    public static readonly AloaloZone Ketuduke = new("Ketuduke", Vector3.Zero, null);
    public static readonly AloaloZone Lala = new("Lala", new Vector3(200f, -300f, 0f),
        new EntranceBarrier(2002872, 0x99FD8E, 0x99FD97, new Vector3(200.28f, -300f, 25.77f), 0f));

    // UNVERIFIED: weather and BGM; the replays carry neither in a decoded form yet.
    public static readonly Phase KetudukePhase = new(Ketuduke, "Ketuduke", null, 0);
    public static readonly Phase LalaPhase = new(Lala, "Lala", null, 0);

    private readonly string room;
    // The export picks Ketuduke's room; the others name their own barrier.
    private readonly EntranceBarrier? barrier;

    private AloaloZone(string room, Vector3 origin, EntranceBarrier? barrier)
    {
        this.room = room;
        Origin = origin;
        this.barrier = barrier;
    }

    public EntranceBarrier EntranceBarrier => (barrier ?? DutyInitData.EntranceBarrier) with { Position = (barrier ?? DutyInitData.EntranceBarrier).Position - Origin };

    public PartyLayout Party => PartyLayout.LightParty;
    public bool SupportsSpectator => true;
    public string Name => "Another Aloalo Island";
    public string DisplayName => $"Aloalo: {room}";
    public uint TerritoryId => AloaloConstants.TerritoryId;
    public Vector3 Origin { get; }
    public DutyInitData DutyInitData => AloaloReplayData.DutyInitData;
    // The barrier stands outside the square; the party starts on the island's south edge.
    public Vector3 PlayerSpawn => new(0f, 0f, 16f);

    // game8 places no waymarks for these fights.
    public IReadOnlyList<WaymarkLayout> WaymarkPresets { get; } = [new("None", [])];

    // UNVERIFIED: that leaving the square kills; no retail pull left it.
    public void Run(SimWorld world) => world.EnforceSquareArenaBoundary(20f, "Fell off the island");
}
