using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Top;

namespace AnoMech.Scenarios.TopNative.WaveCannon2;

public sealed class TopWaveCannon2Ai : IScenarioAi<TopWaveCannon2State>
{
    public string Name => "Elemental – Tuufless";
    public string Group => "Elemental";

    private static readonly PartyRole[] SlotRoles =
    [
        PartyRole.PhysRangedDps, PartyRole.OffTank, PartyRole.ShieldHealer, PartyRole.RegenHealer,
        PartyRole.MeleeDpsB, PartyRole.MeleeDpsA, PartyRole.MainTank, PartyRole.CasterDps,
    ];

    private static readonly Vector2 PartyStack = new(12, 0);

    private TopWaveCannon2State state = null!;

    public void Run(TopWaveCannon2State s, SimWorld world)
    {
        state = s;
        var ai = new AiManager(world, BotReaction.Read);

        ai.Move(2f, Corners(6, 9));
        ai.Move(10.5f, Corners(4, 11), reaction: BotReaction.Tight);

        if (state.InFirst)
        {
            ai.Move(14.5f, Split(11, -5, -11), reaction: BotReaction.Quick);
            ai.Move(18.5f, Support(1, -10), reaction: BotReaction.Quick);
            ai.Move(20.5f, Split(9, 1, -8), reaction: BotReaction.Tight);
        }
        else
        {
            ai.Move(14.5f, Corners(9, 9), reaction: BotReaction.Quick);
            ai.Move(16.5f, Split(11, 1, -10), reaction: BotReaction.None);
            ai.Move(18.5f, Split(9, 1, -8), reaction: BotReaction.Tight);
        }
        ai.Move(21.5f, WildChargeStack, jitter: .9f, arrivalTime: 27f);
    }

    private ISwapStep RolesOnCorners()
    {
        return AiMove.Create(
            new(1f, -1f),
            new(-1f, 1f),
            new(-1f, -1f),
            new(1f, 1f),
            new(-1f, 1f),
            new(1f, 1f),
            new(1f, -1f),
            new(-1f, -1f)
        ).Assignments(SlotRoles);
    }

    private ISwapStep SupportOnCorners()
    {
        return AiMove.Create(
            new(1f, -1f),
            new(-1f, 1f),
            new(-1f, -1f),
            new(1f, 1f)
        ).Assignments(SlotRoles);
    }

    public Func<IAiMove> Corners(float inFirst, float outFirst)
    {
        return () => RolesOnCorners()
            .ApplyPositions(Position(inFirst, outFirst), MirrorEastWest);
    }

    public Func<IAiMove> Split(float dpsCorner, float supRight, float supFront)
    {
        return () => RolesOnCorners()
            .ApplyPositions(AdjustDps(dpsCorner), AdjustSupport(supRight, supFront), MirrorEastWest);
    }

    private Func<IAiMove> Support(float right, float front)
    {
        return () => SupportOnCorners()
            .ApplyPositions(AdjustSupport(right, front), MirrorEastWest);
    }

    private IAiMove WildChargeStack()
    {
        return AiMove.ByRole(
            (PartyRole.MainTank, new(6, -0.5f)), (PartyRole.OffTank, new(6, 0.5f)),
            (PartyRole.RegenHealer, PartyStack), (PartyRole.ShieldHealer, PartyStack),
            (PartyRole.MeleeDpsA, PartyStack), (PartyRole.MeleeDpsB, PartyStack),
            (PartyRole.PhysRangedDps, PartyStack), (PartyRole.CasterDps, PartyStack));
    }

    public Action<IAiPositions> AdjustDps(float dist)
    {
        return p =>
        {
            p.Multiply(4, dist);
            p.Multiply(5, dist);
            p.Multiply(6, dist);
            p.Multiply(7, dist);
        };
    }

    public Action<IAiPositions> AdjustSupport(float right, float front)
    {
        return p =>
        {
            p.AddX(0, -right);
            p.AddY(0, front);
            p.AddX(1, right);
            p.AddY(1, -front);
            p.AddX(2, front);
            p.AddY(2, right);
            p.AddX(3, -front);
            p.AddY(3, -right);
        };
    }

    private static void MirrorEastWest(IAiPositions move) => move.MultiplyX(-1f);

    private Action<IAiPositions> Position(float inFirst, float outFirst)
    {
        return p => p.Multiply(state.InFirst ? inFirst : outFirst);
    }
}
