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

    // Learn Mode: asks a human tank in the seat for a mitigation; bots' mitigation is the damage model's.
    public static void ExpectRampart(SimWorld world, PartyRole role) => ExpectTankAction(world, role, _ => PracticeDefensiveActions.Rampart);
    public static void ExpectReprisal(SimWorld world, PartyRole role) => ExpectTankAction(world, role, _ => PracticeDefensiveActions.Reprisal);
    public static void ExpectShortMitigation(SimWorld world, PartyRole role) => ExpectTankAction(world, role, PracticeDefensiveActions.ShortTankMitigation);
    public static void ExpectSecondaryMitigation(SimWorld world, PartyRole role) => ExpectTankAction(world, role, PracticeDefensiveActions.SecondaryTankMitigation);
    public static void ExpectBigMitigation(SimWorld world, PartyRole role) => ExpectTankAction(world, role, PracticeDefensiveActions.BigTankMitigation);

    public static void ExpectLimitBreak(SimWorld world, PartyRole role, int level)
    {
        if (world.Party.Get(role) is SimPlayer player && UserActions.LimitBreakHandler.ActionId(player.ClassJob, level) is var id and > 0) player.Expect(id);
    }

    // Only when the short mitigation pressed for the previous hit is back by now.
    public static void ExpectShortMitigationAgainAfter(SimWorld world, PartyRole role, float secondsSinceLast)
        => ExpectTankAction(world, role, job => PracticeDefensiveActions.ShortTankMitigationRecast(job) <= secondsSinceLast ? PracticeDefensiveActions.ShortTankMitigation(job) : 0);

    private static void ExpectTankAction(SimWorld world, PartyRole role, System.Func<uint, uint> action)
    {
        if (world.Party.Get(role) is SimPlayer player && action(player.ClassJob) is var id and > 0) player.Expect(id);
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
