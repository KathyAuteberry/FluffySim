using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.AloaloNative.KetudukeBlowingBubbles;

public sealed class KetudukeBlowingBubblesAi : IScenarioAi<KetudukeBlowingBubblesState>
{
    public string Name => "JP – game8";
    public string Group => "JP";

    private static readonly Vector2[] LeadingPath = [new(0f, -4f), new(-5f, -10f), new(0f, -15f)];
    private static readonly Vector2[] TrailingPath = [new(4f, 0f), new(10f, 5f), new(15f, 0f)];
    private static readonly Vector2 NorthEastCorner = new(15f, -15f);
    private static readonly Vector2 StackBesideTheCorner = new(12f, -15f);
    private static readonly Vector2 InsideTheStack = new(12f, -7f);
    private static readonly Vector2 TowardsTheCentre = new(5f, -7f);
    private const float PartnerOffset = 0.5f;
    private static readonly BotReaction BetweenTheBubbleAndTheBurst = new(.1f, .2f, .25f, .35f);

    private KetudukeBlowingBubblesState state = null!;

    public void Run(KetudukeBlowingBubblesState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.3f, () => OwnPathStep(0), jitter: 0f);
        ai.Move(24.7f, () => OwnPathStep(1), jitter: 0f, reaction: BotReaction.Tight);
        ai.Move(26.7f, () => OwnPathStep(2), jitter: 0f, reaction: BotReaction.Tight);
        ai.Move(28.5f, () => PairSpot(NorthEastCorner), jitter: 0f);
        ai.Move(31.0f, () => PairSpot(StackBesideTheCorner), jitter: 0f);
        ai.Move(34.5f, () => PairSpot(InsideTheStack), jitter: 0f, sprint: true, reaction: BetweenTheBubbleAndTheBurst);
        ai.Move(36.9f, () => PairSpot(TowardsTheCentre), jitter: 0f);
    }

    private static int Cardinal(PartyRole role) => role switch
    {
        MainTank => 0,
        PhysRangedDps => 1,
        RegenHealer => 2,
        _ => 3,
    };

    private static Vector2 Turn(Vector2 northEast, int quarterTurns)
    {
        var p = northEast;
        for (var i = 0; i < quarterTurns; i++) p = new Vector2(-p.Y, p.X);
        return p;
    }

    private static bool HasOneTarget(IReadOnlyList<PartyRole> targets, int corner) =>
        targets.Count(r => Cardinal(r) == corner || Cardinal(r) == (corner + 1) % 4) == 1;

    private IReadOnlyList<int> Corners() =>
        HasOneTarget(state.StackTargets, 0) && HasOneTarget(state.StackTargets, 2) ? [0, 2] : [1, 3];

    private int CornerOf(PartyRole role) => Corners().First(c => Cardinal(role) == c || Cardinal(role) == (c + 1) % 4);

    private bool Leads(PartyRole role) => Cardinal(role) == CornerOf(role);

    private IAiMove OwnPathStep(int step) => AiMove.ByRole([.. KetudukeBlowingBubblesState.Seats.Select(r =>
        (r, Turn((Leads(r) ? LeadingPath : TrailingPath)[step], CornerOf(r))))]);

    private IAiMove PairSpot(Vector2 northEast) => AiMove.ByRole([.. KetudukeBlowingBubblesState.Seats.Select(r =>
        (r, Turn(northEast + new Vector2(Leads(r) ? -PartnerOffset : PartnerOffset, 0f), CornerOf(r))))]);
}
