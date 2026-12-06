using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.FruNative.CrystallizeTime;

public sealed class FruCrystallizeTimeElementalAi : FruCrystallizeTimeAi
{
    public override string Name => "Elemental – Evansith (early pop, 4-4 Akh Morn)";
    public override string Group => "Elemental";
    protected override bool UsesNumberMarkers => false;
    protected override bool TanksWaitAtTheRecordingArms => false;
    protected override bool BotsAreKnockbackImmuneForTheRewind => false;
    protected override bool LonelyIceSprintsForTheDragon => false;
    protected override IReadOnlyList<PartyRole> Priority { get; } =
        [RegenHealer, ShieldHealer, MainTank, OffTank, MeleeDpsA, MeleeDpsB, PhysRangedDps, CasterDps];

    protected override Vector3? FixedSpreadSpot(PartyRole role) => TurnFromNortheast(InGroupOne(role)
        ? GroupOneNortheastSpread(role)
        : MirrorAcrossCorner(GroupOneNortheastSpread(role)));

    protected override Vector3 RewindSpot(PartyRole role) => TurnFromNortheast(InGroupOne(role)
        ? GroupOneNortheastRewind(role)
        : MirrorAcrossCorner(GroupOneNortheastRewind(role)));

    protected override Vector3 AkhMornSpot(PartyRole role) => new(0, 0, InGroupOne(role) ? -4.5f : 4.5f);

    private static Vector3 GroupOneNortheastRewind(PartyRole role) => role.IsTank() ? new(7.05f, 0, -11.2f) : new(4.7f, 0, -8.9f);

    private static Vector3 GroupOneNortheastSpread(PartyRole role) => role switch
    {
        MainTank or OffTank => new(9.4f, 0, -15.3f),
        RegenHealer or ShieldHealer => new(0, 0, -5.8f),
        MeleeDpsA or MeleeDpsB => new(-7.3f, 0, -2.5f),
        _ => new(-12.7f, 0, -12.2f),
    };

    private static Vector3 MirrorAcrossCorner(Vector3 spot) => new(-spot.Z, 0, -spot.X);

    private Vector3 TurnFromNortheast(Vector3 spot) => state.Corner switch
    {
        CrystallizeCorner.NW => new(spot.Z, 0, -spot.X),
        CrystallizeCorner.SE => new(-spot.Z, 0, spot.X),
        CrystallizeCorner.SW => -spot,
        _ => spot,
    };
}
