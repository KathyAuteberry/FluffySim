using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.UcobNative.Quickmarch.UcobQuickmarchScenario;

namespace AnoMech.Scenarios.UcobNative.Quickmarch;

public sealed class UcobQuickmarchAi : UcobTrioAi<UcobQuickmarchState>
{
    protected override void Play()
    {
        LineUpBesideTheDives();
        RunAlongTheRimFromTheTwisters();
        MarkedSouthUnmarkedNorthHealersOutside();
        TanksTakeTheTethers(UcobQuickmarchScenario.TethersAt + 0.4f, TempestWingHitsAt, TankSpot);
        LeaveTheEarthShakerPuddles();
    }

    private Vector2 North(Vector2 spot) => UcobNativeSpawn.RotateFromNorth(spot, State.Bearing);

    private Vector2 TankSpot(PartyRole role) => North(role == MainTank ? new(-7.5f, 0f) : new(7.5f, 0f));

    private void LineUpBesideTheDives()
    {
        Place(0f, r => r == MainTank ? new(0f, -5f) : new(0f, 5f), jitter: 1.5f);
        Place(UcobTrio.BossesAppearAt + 0.5f, r => North(r switch
        {
            MainTank => new(-15.3f, -12f), OffTank => new(15.3f, -12f), RegenHealer => new(-19f, -3f), ShieldHealer => new(19f, -3f),
            MeleeDpsA => new(-19f, 2f), MeleeDpsB => new(19f, 2f), PhysRangedDps => new(-15.3f, 12.5f), _ => new(15.3f, 12.5f),
        }), reaction: BotReaction.Tight);
    }

    private void RunAlongTheRimFromTheTwisters()
        => Place(DivesHitAt + UcobTrio.TwisterAfterDive + UcobHazards.TwisterSnapshotAfterHit + 0.1f, r => North(r switch
        {
            MainTank => new(-10f, -17f), OffTank => new(10f, -17f), RegenHealer => new(-17.5f, -8.5f), ShieldHealer => new(17.5f, -8.5f),
            MeleeDpsA => new(-17.5f, 7.5f), MeleeDpsB => new(17.5f, 7.5f), PhysRangedDps => new(-9.5f, 16.5f), _ => new(9.5f, 16.5f),
        }), reaction: BotReaction.Quick);

    private void MarkedSouthUnmarkedNorthHealersOutside() => Place(SpreadsAt + 0.2f, r => r switch
    {
        MainTank or OffTank => TankSpot(r),
        RegenHealer => North(new(-15.5f, 0f)),
        ShieldHealer => North(new(15.5f, 0f)),
        _ => North(State.Stack.Contains(r) ? new(0f, 10f) : new(0f, -9f)),
    }, reaction: BotReaction.Quick);

    private void LeaveTheEarthShakerPuddles() => Place(EarthShakersAt + 0.3f, r => r switch
    {
        RegenHealer => North(new(-8f, 8f)),
        ShieldHealer => North(new(8f, 8f)),
        MainTank or OffTank => null,
        _ => North(State.Stack.Contains(r) ? new(0f, 10f) : new(0f, -2f)),
    });
}
