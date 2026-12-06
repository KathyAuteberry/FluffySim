using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.AloaloNative.LalaSymmetricSurge;

public sealed class LalaSymmetricSurgeAi : IScenarioAi<LalaSymmetricSurgeState>
{
    public string Name => "JP – game8";
    public string Group => "JP";

    private const float PartnerOffset = 0.5f;

    private LalaSymmetricSurgeState state = null!;

    public void Run(LalaSymmetricSurgeState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world);
        ai.Move(0.3f, () => Spots(new(-6f, 6f), new(2f, 6f), new(-6f, -6f), new(2f, -6f)), jitter: 0f);
        ai.Move(24f, () => Spots(new(-8f, 8f), new(0f, 8f), new(-8f, -8f), new(0f, -8f)), jitter: 0f);
        ai.Move(LalaSymmetricSurgeScenario.PowerfulLightAt + 0.2f, () => Spots(new(-11f, 3f), new(3f, 3f), new(-11f, -19f), new(3f, -19f)), jitter: 0f);
        ai.Move(LalaSymmetricSurgeScenario.ExplosiveLands + 0.2f, () => Spots(new(-4f - PartnerOffset, -3f), new(-4f + PartnerOffset, -3f), new(-4f - PartnerOffset, -12.5f), new(-4f + PartnerOffset, -12.5f)), jitter: 0f);
    }

    private PartyRole[] SouthThenNorthPairs()
    {
        var seats = LalaSymmetricSurgeState.Seats;
        var targets = seats.Where(state.SurgeTargets.Contains).ToArray();
        var others = seats.Where(r => !state.SurgeTargets.Contains(r)).ToArray();
        return [targets[0], others[0], targets[1], others[1]];
    }

    private IAiMove Spots(Vector2 southWest, Vector2 southEast, Vector2 northWest, Vector2 northEast)
    {
        var order = SouthThenNorthPairs();
        Vector2[] spots = [southWest, southEast, northWest, northEast];
        return AiMove.ByRole([.. order.Select((r, i) => (r, state.Oriented(spots[i])))]);
    }

}
