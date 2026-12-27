using AnoMech.Core.SimObjects;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace AnoMech.Core.UserActions;

// The player's Sprint resolves through JobActions; this gives bots a sprint lasting
// as long as their walk needs.
internal sealed class SprintHandler : IUserActionHandler
{
    public const ushort SprintStatusId = JobActions.SprintStatus;
    private const ushort SprintStatusParam = 30; // speed magnitude, carried in Status.Param

    public bool RunsWhenDisabled => true;

    public void OnAction(ActionType actionType, uint actionId) { }

    public static void Apply(SimCharacter character, float duration)
        => character.AddStatus(SprintStatusId, duration, SprintStatusParam);
}
