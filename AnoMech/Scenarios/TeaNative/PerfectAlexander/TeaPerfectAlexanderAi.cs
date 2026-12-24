using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.TeaNative.PerfectAlexander;

public sealed class TeaPerfectAlexanderAi : TeaPerfectAlexanderPartyAi
{
    public override string Name => "Mana – Nukemaru";
    public override string Group => "Mana";

    internal static readonly PartyRole[] Prisoners = [RegenHealer, ShieldHealer, MainTank, OffTank, PhysRangedDps, CasterDps, MeleeDpsA];
    protected override IReadOnlyList<PartyRole> PrisonOrder => Prisoners;

    private static readonly Vector2 Centre = new(0f, 0f);

    protected override Vector2 SpreadSpot(PartyRole role) => role switch
    {
        MainTank => new(-5f, -10f),
        OffTank => new(5f, -10f),
        RegenHealer => new(-5f, 0f),
        ShieldHealer => new(5f, 0f),
        PhysRangedDps => new(-13f, 10f),
        MeleeDpsA => new(-4f, 10f),
        MeleeDpsB => new(4f, 10f),
        _ => new(13f, 10f),
    };

    private static bool InFirstStack(PartyRole role) => role is MainTank or OffTank or RegenHealer or ShieldHealer;

    private static PartyRole Counterpart(PartyRole role) => role switch
    {
        MainTank => MeleeDpsA,
        OffTank => MeleeDpsB,
        RegenHealer => PhysRangedDps,
        ShieldHealer => CasterDps,
        MeleeDpsA => MainTank,
        MeleeDpsB => OffTank,
        PhysRangedDps => RegenHealer,
        _ => ShieldHealer,
    };

    protected override Vector2 StackSpot(PartyRole role)
    {
        var marked = state.OpticalStackTargets;
        var swapped = marked.Count == 2 && InFirstStack(marked[0]) == InFirstStack(marked[1]) ? marked.Max() : (PartyRole?)null;
        var first = InFirstStack(role);
        if (swapped is { } mover && (role == mover || role == Counterpart(mover))) first = !first;
        return StackPosition(first) + RingOffset(role, 0.7f);
    }

    private static Vector2 StackPosition(bool first) => new(0f, first ? -7.5f : 7.5f);

    protected override Vector2 ForTheBetaStacks(BetaRole role) => role switch
    {
        BetaRole.DarkBeacon => new(0.6f, 6f),
        BetaRole.DarkUntethered => new(-1f, 6.4f),
        BetaRole.DarkFar => new(-0.2f, 7.3f),
        BetaRole.DarkNear => new(0.2f, 5.4f),
        _ => AfterTheMarch(role),
    };

    protected override Vector2 JudgmentStart(int firstSet, int lastSet) => lastSet switch
    {
        2 => SouthTile,
        1 => SouthEastTile,
        _ => firstSet == 2 ? Centre : EastTile,
    };

    protected override Vector2 JudgmentEnd(int firstSet, int lastSet) => firstSet switch
    {
        2 => SouthTile,
        1 => SouthEastTile,
        _ => lastSet == 1 ? EastTile : Centre,
    };
}
