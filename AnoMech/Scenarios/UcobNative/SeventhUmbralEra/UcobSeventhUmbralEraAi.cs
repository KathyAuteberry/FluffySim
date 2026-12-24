using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UcobNative.SeventhUmbralEra.UcobSeventhUmbralEraScenario;

namespace AnoMech.Scenarios.UcobNative.SeventhUmbralEra;

public sealed class UcobSeventhUmbralEraAi : IScenarioAi
{
    public string Name => "Elemental – Tuufless";
    public string Group => "Elemental";

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["TankLimitBreakAtTheKnockback"] = "Knockback: tank LB3 ({action}) now, so it still covers Calamitous Blaze",
    };

    private static readonly Vector2 SouthNeurolink = new(0f, 8.75f);
    private static readonly Vector2 UnderBahamut = new(0f, 7f);

    private SimWorld world = null!;

    public void Run(SimWorld worldParam)
    {
        world = worldParam;
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(1f, StackAtTheSouthNeurolink, jitter: 0.3f, deadline: HitAt);
        ai.Order(HitAt - 0.5f, BlazeAt - 1.5f, TankLimitBreakAtTheKnockback);
        world.Events.Add(HitAt + 0.3f, BotTankLimitBreak);
        ai.Move(BlazeAt + 0.8f, ReturnToBahamut);
    }

    private static IAiMove StackAtTheSouthNeurolink() => AiMove.All(SouthNeurolink);
    private static IAiMove ReturnToBahamut() => AiMove.All(UnderBahamut);

    private void TankLimitBreakAtTheKnockback()
    {
        if (world.Party.PlayerRole == MainTank) BotActions.ExpectLimitBreak(world, MainTank, 3);
    }

    private void BotTankLimitBreak()
    {
        if (world.Party.Get(MainTank) is { } tank && world.Party.IsBotDriven(tank)) world.Party.UseLimitBreak(MainTank);
    }
}
