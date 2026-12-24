using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.TeaNative.AlexanderPrime;

public static class TeaElementalP3Assignments
{
    public static Vector2 InitialNumberSpot(int number, bool bruteJusticeNorthWest) => number switch
    {
        3 when bruteJusticeNorthWest => new(-13.2f, 12.9f),
        4 when !bruteJusticeNorthWest => new(13.2f, 12.9f),
        _ => TeaManaP3Assignments.InitialNumberSpot(number),
    };

    public static Vector2 FlameSpot(PartyRole role) => role switch
    {
        MainTank => new(-18.0f, -5.0f),
        OffTank => new(-14.5f, 0.5f),
        RegenHealer => new(-12.4f, 13.6f),
        ShieldHealer => new(-11.6f, 13.0f),
        MeleeDpsA => new(-12.8f, 12.6f),
        MeleeDpsB => new(-12.0f, 12.2f),
        PhysRangedDps => new(-11.2f, 14.2f),
        _ => new(-10.8f, 13.6f),
    };

    public static Vector2 SwordSpot(PartyRole role, PartyRole restrainingOrderDps, List<PartyRole> stack)
    {
        if (role == OffTank) return new(18.6f, 0f);
        if (role == RegenHealer) return new(0f, -2.4f);
        if (role == ShieldHealer) return new(0f, 2.8f);
        if (role == restrainingOrderDps) return new(-2.2f, 0f);
        return new Vector2[] { new(7.4f, -.6f), new(8.2f, 0f), new(7.4f, .6f), new(8.4f, -1.1f) }[stack.IndexOf(role)];
    }

    public static Vector2 HeatStackSpot(PartyRole role) => role switch
    {
        MeleeDpsA => new(-2.2f, -0.6f),
        PhysRangedDps => new(-2.2f, 0.6f),
        MeleeDpsB => new(2.2f, -0.6f),
        CasterDps => new(2.2f, 0.6f),
        MainTank => new(0f, -1.0f),
        OffTank => new(0f, 1.0f),
        RegenHealer => new(-0.5f, 0f),
        _ => new(0.5f, 0f),
    };

    public static Vector2 EnumerationSpot(PartyRole role, IReadOnlyList<PartyRole> marked)
    {
        var melees = marked.Count(IsWest) == 1 ? 1f : -1f;
        return role switch
        {
            MainTank => new(0f, -8f),
            OffTank => new(0f, 8f),
            RegenHealer => new(-6.6f, -0.6f),
            PhysRangedDps => new(-6.2f, 0.8f),
            ShieldHealer => new(6.6f, -0.6f),
            CasterDps => new(6.2f, 0.8f),
            MeleeDpsA => new(-5.4f * melees, -0.2f),
            MeleeDpsB => new(5.4f * melees, -0.2f),
            _ => throw new ArgumentOutOfRangeException(nameof(role)),
        };
    }

    private static bool IsWest(PartyRole role) => role is MeleeDpsA or PhysRangedDps or RegenHealer;
}
