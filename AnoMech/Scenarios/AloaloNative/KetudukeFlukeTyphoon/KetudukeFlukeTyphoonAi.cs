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
        var ai = new AiManager(world);
        ai.Move(0.3f, () => AiMove.ByRole((MainTank, new(4f, -4f)), (PhysRangedDps, new(6f, -8f)), (RegenHealer, new(-4f, 4f)), (MeleeDpsA, new(-6f, 8f))), jitter: 0.3f);
        ai.Move(9f, () => AiMove.ByRole((MainTank, new(18f, 6f)), (PhysRangedDps, new(19f, -19f)), (RegenHealer, new(-3f, -2f)), (MeleeDpsA, new(-7.5f, 9.5f))), jitter: 0f);
        ai.Move(15f, () => AiMove.ByRole((MeleeDpsA, KetudukeFlukeTyphoonState.Bubbles[5])), jitter: 0f);
        ai.Move(24.2f, () => AiMove.ByRole((MeleeDpsA, KetudukeFlukeTyphoonState.Bubbles[5] + new Vector2(KetudukeFlukeTyphoonState.Push, 0f))), jitter: 0f);
        ai.Move(26.05f, () => AiMove.ByRole(
            (MeleeDpsA, KetudukeFlukeTyphoonState.Towers[0]), (MainTank, KetudukeFlukeTyphoonState.Towers[1]),
            (PhysRangedDps, KetudukeFlukeTyphoonState.Towers[2]), (RegenHealer, KetudukeFlukeTyphoonState.Towers[3])), jitter: 0f);
    }
}
