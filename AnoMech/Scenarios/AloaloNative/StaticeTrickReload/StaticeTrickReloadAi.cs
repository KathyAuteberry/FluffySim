using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.StaticeTrickReload;

public sealed class StaticeTrickReloadAi : IScenarioAi<StaticeTrickReloadState>
{
    public string Name => "JP – game8";
    public string Group => "JP";

    private const float ClearOfABurst = 13f;
    private const float InsideTheArena = 18.5f;
    private const float SpreadApart = 7.5f;
    private const float IntoTheSlice = 9f;
    private static readonly float[] AcrossTheSlice = [-0.2f, -0.07f, 0.07f, 0.2f];

    private StaticeTrickReloadState state = null!;

    public void Run(StaticeTrickReloadState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.3f, () => AiMove.ByRole((MainTank, new(0f, -3f)), (PhysRangedDps, new(2f, 1f)), (RegenHealer, new(0f, 3f)), (MeleeDpsA, new(-2f, 1f))), jitter: 0f);
        ai.Move(30f, () => state.StackFirst ? StackOn(new(0f, -4f)) : SpreadOnTheCardinals(), jitter: 0f);
        ai.Move(StaticeTrickReloadScenario.FirstTrapshootingLands + 0.2f, IntoTheSafeSlice, jitter: 0f);
        ai.Move(StaticeTrickReloadScenario.BombsSpawn + 0.5f, ClearOfTheBurstingTriangle, jitter: 0f);
    }

    private static IAiMove StackOn(Vector2 spot) => AiMove.ByRole(
        (MainTank, spot + new Vector2(-0.6f, 0f)), (PhysRangedDps, spot + new Vector2(0.6f, 0f)), (RegenHealer, spot + new Vector2(0f, 0.6f)), (MeleeDpsA, spot + new Vector2(0f, -0.6f)));

    private static IAiMove SpreadOnTheCardinals() => AiMove.ByRole((MainTank, new(0f, -9f)), (PhysRangedDps, new(9f, 0f)), (RegenHealer, new(0f, 9f)), (MeleeDpsA, new(-9f, 0f)));

    private IAiMove IntoTheSafeSlice()
    {
        var facing = StaticeTrickReloadState.SliceFacing(state.SafeSlice);
        return AiMove.ByRole([.. StaticeTrickReloadState.Seats.Select((r, i) =>
            (r, new Vector2(MathF.Sin(facing + AcrossTheSlice[i]), MathF.Cos(facing + AcrossTheSlice[i])) * IntoTheSlice))]);
    }

    private IEnumerable<Vector2> SafeSpots()
    {
        yield return Vector2.Zero;
        for (var r = 3f; r <= InsideTheArena; r += 1.5f)
            for (var a = 0; a < 48; a++)
                yield return new Vector2(MathF.Sin(a * MathF.Tau / 48f), MathF.Cos(a * MathF.Tau / 48f)) * r;
    }

    private IAiMove ClearOfTheBurstingTriangle()
    {
        var bursts = state.Bursting.Select(b => StaticeTrickReloadState.Bombs[b]).ToList();
        var safe = SafeSpots().Where(p => bursts.All(b => Vector2.Distance(p, b) >= ClearOfABurst)).ToList();
        if (!state.StackFirst) return StackOn(safe.OrderBy(p => p.Length()).First());
        var chosen = new List<Vector2> { safe.OrderBy(p => p.Length()).First() };
        while (chosen.Count < 4)
            chosen.Add(safe.Where(p => chosen.All(c => Vector2.Distance(p, c) >= SpreadApart))
                .OrderBy(p => chosen.Min(c => Vector2.Distance(p, c))).First());
        return AiMove.ByRole([.. StaticeTrickReloadState.Seats.Select((r, i) => (r, chosen[i]))]);
    }
}
