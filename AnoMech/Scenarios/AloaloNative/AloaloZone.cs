using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.AloaloNative.AloaloConstants;

namespace AnoMech.Scenarios.AloaloNative;

// Another Aloalo Island (normal criterion). Each boss fights in its own room of the one territory,
// so each room is a zone with its own origin and entrance barrier.
public sealed class AloaloZone : IZone
{
    public static readonly AloaloZone Ketuduke = new(Vector3.Zero, null, round: false);
    public static readonly AloaloZone Lala = new(new Vector3(200f, -300f, 0f),
        new EntranceBarrier(2002872, 0x99FD8E, 0x99FD97, new Vector3(200.28f, -300f, 25.77f), 0f), round: false);
    public static readonly AloaloZone Statice = new(new Vector3(-200f, -200f, 0f),
        new EntranceBarrier(2002872, 0x9A0E26, 0x9A0E28, new Vector3(-200f, -200f, 25.5f), 0f), round: true);

    // The territory's own music is silence; the duty's InstanceContent row plays BGM 991, and the
    // director switches to 883 during the Statice pulls. UNVERIFIED: weather, and that 991 is what
    // plays through Ketuduke and Lala.
    public static readonly Phase KetudukePhase = new(Ketuduke, "Ketuduke", null, DutyBgm);
    public static readonly Phase LalaPhase = new(Lala, "Lala", null, DutyBgm);
    public static readonly Phase StaticePhase = new(Statice, "Statice", null, StaticeBgm);

    private const ushort DutyBgm = 991;
    private const ushort StaticeBgm = 883;

    // The export picks Ketuduke's room; the others name their own barrier.
    private readonly EntranceBarrier? barrier;
    private readonly bool round;

    private AloaloZone(Vector3 origin, EntranceBarrier? barrier, bool round)
    {
        Origin = origin;
        this.barrier = barrier;
        this.round = round;
    }

    public EntranceBarrier EntranceBarrier => (barrier ?? DutyInitData.EntranceBarrier) with { Position = (barrier ?? DutyInitData.EntranceBarrier).Position - Origin };

    public PartyLayout Party => PartyLayout.LightParty;
    public string Name => "Another Aloalo Island";
    public bool IsFluffySimNative => true;
    public uint TerritoryId => AloaloConstants.TerritoryId;
    public Vector3 Origin { get; }
    public DutyInitData DutyInitData => AloaloReplayData.DutyInitData;
    // The barrier stands outside the square; the party starts on the island's south edge.
    public Vector3 PlayerSpawn => new(0f, 0f, 16f);

    // game8 places no waymarks for these fights.
    public IReadOnlyList<WaymarkLayout> WaymarkPresets { get; } = [new("None", [])];

    // Ketuduke and Lala fight on a 40 y square, Statice in a circle of radius 20.
    // UNVERIFIED: that leaving either kills; no retail pull left it.
    public void Run(SimWorld world)
    {
        if (round) world.EnforceArenaBoundary(20f, "Fell off the island");
        else world.EnforceSquareArenaBoundary(20f, "Fell off the island");
    }
}
