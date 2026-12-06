using AnoMech.Core.EnemyActions;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;

namespace AnoMech.Core.Game.Party;

public static class BotActions
{
    // Learn Mode: tells a human in the seat their invuln is coming, ahead of the press.
    public static void ExpectInvulnerability(SimWorld world, PartyRole role)
    {
        if (world.Party.Get(role) is SimPlayer player) player.Expect(PracticeDefensiveActions.TankAction(player.ClassJob));
    }

    public static bool UseInvulnerability(SimWorld world, PartyRole role)
    {
        if (world.Party.Get(role) is SimPlayer player)
        {
            player.Expect(PracticeDefensiveActions.TankAction(player.ClassJob));
            return false;
        }
        if (world.Party.Get(role) is not SimPartyNpc { Dead: false, ActionsLocked: false } bot) return false;
        var action = PracticeDefensiveActions.TankAction(bot.ClassJob);
        if (action == 0) return false;
        world.Party.Act(bot, new EnemyAction(action) { Cast = new() { CastSecondsOverride = 0, FaceTarget = false } }, bot);
        return PracticeDefensiveActions.Apply(bot, action);
    }
}
