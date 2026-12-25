using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.AloaloNative.KetudukeStrewnBubbles;

public sealed class KetudukeStrewnBubblesAi : IScenarioAi<KetudukeStrewnBubblesState>
{
    public string Name => "JP – game8";
    public string Group => "JP";

    private const float BesideTheCentreLine = 2.5f;
    private const float OutsideTheCircle = 16f;
    private const float InsideTheDonut = 3.5f;
    private const float FarOutsideTheCircle = 15.5f;
    private const float PartnerOffset = 0.5f;

    private KetudukeStrewnBubblesState state = null!;

    public void Run(KetudukeStrewnBubblesState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.3f, () => PairsOnTheirSide(0f, 7f), jitter: 0f);
        ai.Move(12f, () => PairsOnTheirSide(-1f, state.CircleFirst ? OutsideTheCircle : InsideTheDonut), jitter: 0f);
        ai.Move(23.37f, () => PairsOnTheirSide(1f, state.CircleFirst ? InsideTheDonut : FarOutsideTheCircle), jitter: 0f, sprint: true, reaction: BotReaction.Tight);
    }

    private static float Side(PartyRole role) => KetudukeStrewnBubblesState.NorthPair.Contains(role) ? -1f : 1f;

    private IAiMove PairsOnTheirSide(float firstColumnSign, float depth) => AiMove.ByRole([.. KetudukeStrewnBubblesState.NorthPair
        .Concat(KetudukeStrewnBubblesState.SouthPair).Select(r =>
        {
            var side = Side(r);
            var firstHitColumn = state.NorthFirstCentreColumn * -side;
            var x = firstColumnSign * firstHitColumn / 5f * BesideTheCentreLine;
            var partner = r is PartyRole.MainTank or PartyRole.RegenHealer ? -PartnerOffset : PartnerOffset;
            return (r, state.Orient(new Vector2(x + partner, side * depth)));
        })]);
}
