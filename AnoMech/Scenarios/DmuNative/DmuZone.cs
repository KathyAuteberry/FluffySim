using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Map;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.DmuNative;

public sealed class DmuZone : IZone
{
    public static readonly DmuZone Instance = new();

    // 77 between pulls; a pull turns it to 78 over 4s.
    public static readonly Phase P1 = new(Instance, "P1", 78, DmuConstants.Bgm.Opening);

    public static readonly Phase P2 = new(Instance, "P2", 79, DmuConstants.Bgm.Forsaken,
        arenaMapEffectOverrides: new Dictionary<byte, ushort> { [0x00] = 0x40 });

    public static readonly Phase P3 = new(Instance, "P3", 174, DmuConstants.Bgm.ChaosAndExdeath,
        arenaMapEffectOverrides: new Dictionary<byte, ushort> { [0x00] = 0x200, [0x13] = 4 });

    // P4 keeps P3's weather and track.
    public static readonly Phase P4 = new(Instance, "P4", 174, DmuConstants.Bgm.ChaosAndExdeath,
        arenaMapEffectOverrides: new Dictionary<byte, ushort> { [0x00] = 0x200, [0x13] = 4 });

    public static readonly Phase P5 = new(Instance, "P5", 175, DmuConstants.Bgm.FinalPhase,
        init: world =>
        {
            world.Map.DirectorUpdate(0x80000028U, 0x0U, 0x4U, 0x6U);
            world.Map.DirectorUpdate(0x8000000DU, 0x2U);
        },
        arenaMapEffectOverrides: new Dictionary<byte, ushort>
        {
            [0x00] = 0x800, [0x13] = 4,
            [0x14] = 1, [0x15] = 1, [0x16] = 1, [0x17] = 1, [0x18] = 1, [0x19] = 1, [0x1A] = 1,
            [0x1B] = 1, [0x1C] = 1, [0x1D] = 1, [0x1E] = 1, [0x1F] = 1, [0x20] = 1, [0x21] = 1,
        });

    public bool IsFluffySimNative => true;
    public string DisplayName => "Dancing Mad";
    public string Name => "Dancing Mad (Ultimate)";
    public uint TerritoryId => 1363;
    public Vector3 Origin => new(100f, 0f, 100f);
    public DutyInitData DutyInitData => DmuReplayData.DutyInitData;

    public IReadOnlyList<WaymarkLayout> WaymarkPresets { get; } =
    [
        new("Mana", [
            new(WaymarkSlot.A, new(0f, 0f, -13.5f)),
            new(WaymarkSlot.B, new(13.5f, 0f, 0f)),
            new(WaymarkSlot.C, new(0f, 0f, 13.5f)),
            new(WaymarkSlot.D, new(-13.5f, 0f, 0f)),
            new(WaymarkSlot.One, new(-9.546f, 0f, -9.546f)),
            new(WaymarkSlot.Two, new(9.545f, 0f, -9.546f)),
            new(WaymarkSlot.Three, new(9.545f, 0f, 9.545f)),
            new(WaymarkSlot.Four, new(-9.546f, 0f, 9.545f)),
        ]),
        new("Elemental", [
            new(WaymarkSlot.A, new(0f, 0f, -12f)),
            new(WaymarkSlot.B, new(12f, 0f, 0f)),
            new(WaymarkSlot.C, new(0f, 0f, 12f)),
            new(WaymarkSlot.D, new(-12f, 0f, 0f)),
            new(WaymarkSlot.One, new(-6f, 0f, -6f)),
            new(WaymarkSlot.Two, new(6f, 0f, -6f)),
            new(WaymarkSlot.Three, new(6f, 0f, 6f)),
            new(WaymarkSlot.Four, new(-6f, 0f, 6f)),
        ]),
    ];

    // What retail's director sends at every pull reset.
    public void Run(SimWorld world)
    {
        world.Map.DirectorUpdate(0x80000028U, 0x4U);
        world.Map.DirectorUpdate(0x8000000DU, 0x1U);
    }
}
