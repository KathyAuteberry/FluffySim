using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.AloaloNative.KetudukeFlukeGale;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.KetudukeAngrySeas;

public sealed class KetudukeAngrySeasAi : IScenarioAi<KetudukeAngrySeasState>
{
    public string Name => "JP – game8";
    public string Group => "JP";

    private const float BesideTheLine = 6f;
    private const float NorthDepth = 18f;
    private const float SouthDepth = 12f;
    private const float StackDepth = 12f;
    private const float PartnerOffset = 1f;

    public void Run(KetudukeAngrySeasState state, SimWorld world)
    {
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.3f, () => AiMove.ByRole((MainTank, new(-2f, -7f)), (PhysRangedDps, new(2f, -9f)), (RegenHealer, new(-2f, 9f)), (MeleeDpsA, new(2f, 7f))), jitter: 0.3f);
        ai.Move(12.3f, () => EachOnTheirCorner(BesideTheLine), jitter: 0f);
        ai.Move(17.7f, () => EachOnTheirCorner(BesideTheLine + KetudukeAngrySeasState.Push), jitter: 0f, reaction: BotReaction.None);
        ai.Move(18.55f, EachHalfStacksOnItsSide, jitter: 0f);
    }

    private static float WestOrEast(PartyRole role) => role is MainTank or RegenHealer ? -1f : 1f;
    private static bool North(PartyRole role) => KetudukeFlukeGaleState.NorthPair.Contains(role);

    private static IAiMove EachOnTheirCorner(float fromTheLine) => AiMove.ByRole([.. new[] { MainTank, PhysRangedDps, RegenHealer, MeleeDpsA }
        .Select(r => (r, new Vector2(WestOrEast(r) * fromTheLine, North(r) ? -NorthDepth : SouthDepth)))]);

    private static IAiMove EachHalfStacksOnItsSide() => AiMove.ByRole([.. new[] { MainTank, PhysRangedDps, RegenHealer, MeleeDpsA }
        .Select(r => (r, new Vector2(WestOrEast(r) * PartnerOffset, North(r) ? -StackDepth : StackDepth)))]);
}
