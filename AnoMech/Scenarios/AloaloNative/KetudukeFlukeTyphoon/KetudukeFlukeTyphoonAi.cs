using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.KetudukeFlukeTyphoon;

public sealed class KetudukeFlukeTyphoonAi : IScenarioAi<KetudukeFlukeTyphoonState>
{
    public string Name => "JP – game8";
    public string Group => "JP";

    public void Run(KetudukeFlukeTyphoonState state, SimWorld world)
    {
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.3f, () => AiMove.ByRole((MainTank, new(-4f, 4f)), (PhysRangedDps, new(-6f, 8f)), (RegenHealer, new(4f, -4f)), (MeleeDpsA, new(6f, -8f))), jitter: 0.3f);
        ai.Move(9f, () => AiMove.ByRole((MainTank, new(-3f, -2f)), (PhysRangedDps, new(-7.5f, 9.5f)), (RegenHealer, new(18f, 6f)), (MeleeDpsA, new(19f, -19f))), jitter: 0f);
        ai.Move(15f, () => AiMove.ByRole((PhysRangedDps, KetudukeFlukeTyphoonState.Bubbles[5])), jitter: 0f);
        ai.Move(24.2f, () => AiMove.ByRole((PhysRangedDps, KetudukeFlukeTyphoonState.Bubbles[5] + new Vector2(KetudukeFlukeTyphoonState.Push, 0f))), jitter: 0f);
        ai.Move(26.05f, () => AiMove.ByRole(
            (PhysRangedDps, KetudukeFlukeTyphoonState.Towers[0]), (RegenHealer, KetudukeFlukeTyphoonState.Towers[1]),
            (MeleeDpsA, KetudukeFlukeTyphoonState.Towers[2]), (MainTank, KetudukeFlukeTyphoonState.Towers[3])), jitter: 0f, reaction: BotReaction.Tight);
    }
}
