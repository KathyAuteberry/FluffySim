using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UcobNative.Fellruin.UcobFellruinScenario;

namespace AnoMech.Scenarios.UcobNative.Fellruin;

public sealed class UcobFellruinAi : UcobTrioAi<UcobFellruinState>
{
    private const float LinkRadius = 8.75f;

    protected override void Play()
    {
        GatherAroundNaelForTheFirstAttack();
        TanksTakeTheTethers(UcobFellruinScenario.TethersAt + 0.3f, SecondAt - 1.2f, SpotForTheSecond);
        ResolveTheSecondAttack();
        TanksReturnForTheSecondAttack();
        TanksTakeTheTethers(SecondAt + 0.35f, TempestWingHitsAt, LinkOf);
        EnterTheNeurolinks();
        SpreadForTheMeteors();
    }

    private Vector2 South(Vector2 spot) => UcobNativeSpawn.RotateFromNorth(spot, State.NaelBearing - 180f);

    private bool BahamutOnTheLeft => (State.BahamutBearing - State.NaelBearing + 360) % 360 == 120;

    private Vector2 Spread(PartyRole role) => South(role switch
    {
        MainTank => new(BahamutOnTheLeft ? -5f : 5f, 2.5f),
        OffTank => new(BahamutOnTheLeft ? 5f : -5f, 2.5f),
        ShieldHealer => new(0f, 2f), MeleeDpsA => new(-6.2f, 8f), RegenHealer => new(0f, 8.75f), MeleeDpsB => new(6.2f, 8f),
        PhysRangedDps => new(-3.7f, 14f), _ => new(3.7f, 14f),
    });

    private Vector2 InsideTheDynamoAtNael(PartyRole role) => South(role switch
    {
        MainTank => new(BahamutOnTheLeft ? -2f : 2f, 6f),
        OffTank => new(0f, 5.6f),
        _ => new(0f, 9f),
    });

    private Vector2 InsideTheDynamoAtTheDive(PartyRole role)
    {
        var nael = UcobRavenDive.Landing(UcobNativeSpawn.Polar2(State.NaelBearing, UcobFellruinScenario.BossDistance), Spread(State.RavenDive));
        var inward = nael.Length() < 0.5f ? Vector2.Zero : Vector2.Normalize(nael) * -2f;
        return nael + inward * (role is MainTank or OffTank ? 1.6f : 0.6f);
    }

    private void GatherAroundNaelForTheFirstAttack()
    {
        Place(0f, r => r == MainTank ? new(0f, -5f) : new(0f, 4f), jitter: 1.5f);
        Place(QuoteAt + 1f, r => State.RavenFirst ? Spread(r) : InsideTheDynamoAtNael(r));
    }

    private Vector2 SpotForTheSecond(PartyRole role) => State.RavenFirst ? InsideTheDynamoAtTheDive(role) : Spread(role);

    private void ResolveTheSecondAttack()
    {
        Place(FirstAt + 0.35f, r => State.RavenFirst ? SpotForTheSecond(r) : null);
        Place(FirstAt + 1.5f, r => !State.RavenFirst && r is not (MainTank or OffTank) ? SpotForTheSecond(r) : null, reaction: BotReaction.Tight);
    }

    private void TanksReturnForTheSecondAttack()
        => Place(SecondAt - 1.15f, r => r is MainTank or OffTank ? SpotForTheSecond(r) : null, jitter: 0f, reaction: BotReaction.Quick);

    private Vector2 LinkOf(PartyRole role) => UcobNativeSpawn.Polar2(role switch
    {
        MainTank => State.BahamutBearing,
        OffTank => State.TwintaniaBearing,
        _ => State.NaelBearing,
    }, LinkRadius);

    private void EnterTheNeurolinks() => Place(SecondAt + 0.3f, r => LinkOf(r), jitter: 0.3f, sprint: true);

    private void SpreadForTheMeteors() => Place(TempestWingHitsAt + 0.2f, r => r is MainTank or OffTank ? LinkOf(r) : Spread(r));
}
