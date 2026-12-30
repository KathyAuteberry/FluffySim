using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;
using Constants = AnoMech.Scenarios.Fru.FruConstants;

namespace AnoMech.Scenarios.FruNative.Pandora;

public sealed class FruPandorasBoxScenario : IScenario
{
    public bool SupportsMultiplayer => true;
    public string Name => "Pandora's Box";
    public IPhase Phase => FruZone.P5;
    public float BgmSecondsAtStart => 110.87f;
    public IReadOnlyList<IScenarioAi> AiStrats => [new FruPandorasBoxAi(), new FruPandorasBoxElementalAi()];
    public const float CastAt = 1f;
    public const float BotLimitBreakAt = 10f;
    public const uint ActionId = 40326;
    private SimEnemy? pandora;
    internal SimEnemy? SharedPandora { get; set; }

    private static readonly EnemyAction Box = new(ActionId)
    {
        Effects = [Resolve(ctx =>
        {
            foreach (var member in ctx.Hits)
            {
                if (!HasTankLimitBreakThree(member)) ctx.Kill(member, "Pandora's Box requires active tank LB3");
                ctx.ShowDamage(member, HasTankLimitBreakThree(member) ? 60000u : 999999u, DamageType.Magic);
            }
        })],
        Timing = new() { ImpactDelay = 0.3f },
    };

    internal static bool HasTankLimitBreakThree(SimCharacter member)
        => TankLimitBreak.HasLevelThree(member);

    public void Run(SimWorld world, int? selectedAi)
    {
        if (selectedAi is not null) new FruPandorasBoxAi().Run(world);
        world.Events.Add(0f, () =>
        {
            world.Party.LimitBreak.Set(3f);
            pandora = SharedPandora ?? world.SpawnEnemy(new EnemySpawnConfig(
                BNpcBaseId: Constants.BNpcBaseId.Pandora, NameId: Constants.BNpcNameId.Pandora,
                Level: 100, Targetable: true, EnemyList: EnemyListMode.Always,
                Placement: new Placement(Vector3.Zero, System.MathF.PI), LayoutId: Constants.LayoutId.PandoraP5));
        });
        world.Events.Add(CastAt, () => pandora?.Cast(Box));
        world.Events.Add(CastAt + 0.05f, () => pandora?.KeepFacing(world.Party.Get(PartyRole.MainTank)));
        world.Events.Add(CastAt + 0.94f, () => FruBattleTalk.Say(world, 0x22, Constants.BNpcNameId.Pandora, pandora));
        world.Events.Add(CastAt + 7.98f, () => FruBattleTalk.Say(world, 0x26, Constants.BNpcNameId.Pandora, pandora));
        world.Events.Add(CastAt + 13.99f, () => world.Map.AddEffect(0x00100008, FruConstants.MapEffect.PandoraArena));
        world.Events.Add(CastAt + 19.08f, () => world.Map.AddEffect(0x00200001, FruConstants.MapEffect.PandoraArena));
    }
}
