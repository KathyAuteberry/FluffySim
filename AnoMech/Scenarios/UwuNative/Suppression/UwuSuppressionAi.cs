using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UwuNative.Suppression;

public sealed class UwuSuppressionAi : IScenarioAi<UwuSuppressionState>
{
    public string Name => "Elemental – Standard";
    public string Group => "Elemental";

    private static readonly Placement WestEdge = new(new(-18.5f, 0, 0), Geometry.LookAtCenterRotation[DirectionEnum.W]);
    private static readonly Vector2 BehindTheSouthWestTanks = new(-8, 10);
    private static readonly Vector2 BehindTheSouthEastSister = new(8, 8);
    private static readonly Vector2 EastOfTheCentre = new(6.7f, 0);
    private UwuSuppressionState state = null!;

    public void Run(UwuSuppressionState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(5f, TanksSouthWestOthersFanAlongTheNorthWestEdge, jitter: 0);
        ai.Move(15f, () => NonTanks(Vector2.Zero, Vector2.Zero, Vector2.Zero, Vector2.Zero), reaction: BotReaction.Tight);
        ai.Move(18.3f, () => NonTanks(new(2, 2), new(2, 2), new(2, 2), new(2, 2)), reaction: BotReaction.Quick);
        ai.Move(18.8f, () => NonTanks(BehindTheSouthWestTanks, BehindTheSouthWestTanks, BehindTheSouthEastSister, BehindTheSouthEastSister), reaction: BotReaction.None);
        ai.Move(21f, EruptionBaitsLeaveTheirFourthPuddle, reaction: BotReaction.Tight);
        ai.Move(23.25f, LightPillarClockwiseOthersAnticlockwise, reaction: BotReaction.Tight);
        ai.Move(23.6f, MainTankJoinsTheGaol, reaction: BotReaction.Tight);
        ai.Move(25.25f, EveryoneBaitsTheSecondFeathersInTheSongPuddles, reaction: BotReaction.Tight);
        ai.Move(27.05f, () => AiMove.Single(Role(state.PlayerLightPillar), new(6, -5)));
        ai.Move(29.3f, () => AiMove.Single(Role(state.PlayerLightPillar), new(6.25f, 0)), reaction: BotReaction.None);
        ai.Move(31f, () => AiMove.All(EastOfTheCentre), reaction: BotReaction.Tight);
        ai.Move(33f, () => AiMove.Single(PartyRole.MainTank, new(-5, -7.5f)), sprint: true, reaction: BotReaction.Quick);
        ai.Move(33.25f, () => AllButTheMainTank(new(7, 5)), reaction: BotReaction.Quick);
        ai.Move(35.75f, () => AllButTheMainTank(EastOfTheCentre));
        ai.Move(42f, () => AiMove.All(new(7, 5)), reaction: BotReaction.Quick);
    }

    private static PartyRole Role(SimCharacter? member) => ((ISimPartyMember)member!).Role;

    private PartyRole[] Assignment() =>
    [
        PartyRole.MainTank,
        PartyRole.OffTank,
        Role(state.PlayerLightPillar),
        Role(state.PlayerMistralSongs[0]),
        Role(state.PlayerMistralSongs[1]),
        Role(state.PlayerEruptions[0]),
        Role(state.PlayerEruptions[1]),
        Role(state.PlayerGaol),
    ];

    private IAiMove TanksSouthWestOthersFanAlongTheNorthWestEdge()
    {
        var step = 90f / (UwuSuppressionState.SuppressionSpots - 1);
        var spots = state.SuppressionSpotOrder.Select(i => WestEdge.RotateAroundOrigin(float.DegreesToRadians(step * i)).Position2).ToArray();
        return AiMove.Create(new(-5.2f, 8.1f), new(-5.8f, 7.6f), spots[0], spots[1], spots[2], spots[3], spots[4], spots[5]).NaturalOrder();
    }

    private IAiMove NonTanks(Vector2 lightPillar, Vector2 mistralSongs, Vector2 eruptions, Vector2 gaol) =>
        AiMove.Create(null, null, lightPillar, mistralSongs, mistralSongs, eruptions, eruptions, gaol).Assignments(Assignment());

    private IAiMove EruptionBaitsLeaveTheirFourthPuddle() =>
        AiMove.Create(null, null, null, null, null, new(12, -2), new(12, -2), null).Assignments(Assignment());

    private IAiMove LightPillarClockwiseOthersAnticlockwise()
    {
        var gaol = new Vector2(state.PlayerGaol!.Position.X, state.PlayerGaol.Position.Z);
        return AiMove.Create(null, gaol, new(-12, -2), gaol, gaol, new(6, -5), new(6, -5), null).Assignments(Assignment());
    }

    private IAiMove MainTankJoinsTheGaol() =>
        AiMove.Single(PartyRole.MainTank, new(state.PlayerGaol!.Position.X, state.PlayerGaol.Position.Z));

    private IAiMove EveryoneBaitsTheSecondFeathersInTheSongPuddles() =>
        AiMove.Create(new(6, 4), new(6, 4), new(-4, -7), new(6, 4), new(6, 4), new(6, 4), new(6, 4), null).Assignments(Assignment());

    private static IAiMove AllButTheMainTank(Vector2 spot) =>
        AiMove.Create(null, spot, spot, spot, spot, spot, spot, spot).NaturalOrder();
}
