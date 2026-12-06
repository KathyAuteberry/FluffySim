using System;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.FruNative.MirrorMirror;

public sealed class FruMirrorMirrorElementalAi : FruMirrorMirrorAi
{
    public override string Name => "Elemental – Evansith";
    public override string Group => "Elemental";

    protected override Vector3 BanishPosition(FruMirrorMirrorState state, PartyRole role)
    {
        var mirror = MeleeGroup(role) ? MeleeRed(state) : RangedRed(state);
        var local = state.Pairs ? PairSpot(role) : SpreadSpot(role);
        var a = mirror * MathF.PI / 4f;
        return new(local.X * MathF.Cos(a) - local.Y * MathF.Sin(a), 0, local.X * MathF.Sin(a) + local.Y * MathF.Cos(a));
    }

    private static Vector2 PairSpot(PartyRole role) => role is PartyRole.MainTank or PartyRole.MeleeDpsA or PartyRole.RegenHealer or PartyRole.PhysRangedDps
        ? new(-5, -12)
        : new(6, -12);

    private static Vector2 SpreadSpot(PartyRole role) => role switch
    {
        PartyRole.MainTank => new(-4, -15),
        PartyRole.OffTank => new(5, -16),
        PartyRole.MeleeDpsA => new(-2, -7),
        PartyRole.MeleeDpsB => new(8, -9),
        PartyRole.RegenHealer => new(-7, -14),
        PartyRole.PhysRangedDps => new(-4, -6),
        PartyRole.CasterDps => new(1, -17),
        _ => new(10, -13),
    };
}
