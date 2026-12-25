using AnoMech.Core.EnemyActions;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using static AnoMech.Scenarios.DsrNative.Eyes.DsrEyesConstants;

namespace AnoMech.Scenarios.DsrNative.Eyes;

public static class DsrEyesActions
{
    public static readonly EnemyAction SoulOfFriendship = Soul(ActionId.SoulOfFriendship, StatusId.SoulOfFriendship);
    public static readonly EnemyAction SoulOfDevotion = Soul(ActionId.SoulOfDevotion, StatusId.SoulOfDevotion);

    // The ground circle is the action's target effect, so it needs a character to aim at. UNVERIFIED
    // in game: that the client draws none when aimed at a ground point.
    private static EnemyAction Soul(uint id, ushort statusId) => new(id)
    {
        Cast = new() { AnimationLock = 3.1f },
        Effects = [ApplyStatus(statusId, 89.96f), OnNpcs(BNpcBaseId.Alphinaud, ApplyStatus(statusId, 89.96f))],
        Timing = new() { ImpactDelay = .85f },
    };
}
