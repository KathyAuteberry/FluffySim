using System;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.LalaArcaneBlight;

public sealed class LalaArcaneBlightAi : IScenarioAi<LalaArcaneBlightState>
{
    public string Name => "JP – game8";
    public string Group => "JP";

    private const float InTheSafeQuarter = 8f;

    public void Run(LalaArcaneBlightState state, SimWorld world)
    {
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.3f, () => AiMove.ByRole((MainTank, new(0f, -4f)), (PhysRangedDps, new(3f, 6f)), (RegenHealer, new(-3f, 6f)), (MeleeDpsA, new(0f, 4f))), jitter: 0.3f);
        ai.Move(16.6f, () =>
        {
            var safe = new Vector2(MathF.Sin(state.SafeFacing), MathF.Cos(state.SafeFacing)) * InTheSafeQuarter;
            var across = new Vector2(safe.Y, -safe.X) / InTheSafeQuarter;
            return AiMove.ByRole((MainTank, safe - across), (PhysRangedDps, safe + across), (RegenHealer, safe - across * 2f), (MeleeDpsA, safe + across * 2f));
        }, jitter: 0f);
    }
}
