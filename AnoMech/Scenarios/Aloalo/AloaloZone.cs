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
    public static readonly AloaloZone Ketuduke = new("Ketuduke", Vector3.Zero);

    // UNVERIFIED: weather and BGM; the replays carry neither in a decoded form yet.
    public static readonly Phase KetudukePhase = new(Ketuduke, "Ketuduke", null, 0);

    private readonly string room;

    private AloaloZone(string room, Vector3 origin)
    {
        this.room = room;
        Origin = origin;
    }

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
