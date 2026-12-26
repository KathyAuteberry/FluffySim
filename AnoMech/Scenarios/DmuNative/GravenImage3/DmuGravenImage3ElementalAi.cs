using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.DmuNative.GravenImage3;

public class DmuGravenImage3ElementalAi : DmuGravenImage3Ai
{
    public override string Name => "Elemental – Megabin (Filipino box)";
    public override string Group => "Elemental";

    private const float OnIntercardinalWaymark = 6f;
    private const float LevelWithCardinalWaymark = 12f;

    protected override (Vector2 Early, Vector2 Late) BoxSpots(ArrowPair pair) => FilipinoBoxSpots(pair);

    internal static (Vector2 Early, Vector2 Late) FilipinoBoxSpots(ArrowPair pair)
    {
        const float near = OnIntercardinalWaymark, far = LevelWithCardinalWaymark;
        if (pair.Identical)
        {
            var corner = pair.First switch
            {
                Arrow.South => new Vector2(-far, -far), Arrow.West => new Vector2(far, -far),
                Arrow.North => new Vector2(far, far), _ => new Vector2(-far, far),
            };
            return (corner, corner + DmuGravenImage3State.Direction(pair.First) * (far - near));
        }
        var waymark = near * (DmuGravenImage3State.Direction(pair.First) + DmuGravenImage3State.Direction(pair.Second));
        var beside = waymark + DmuGravenImage3State.Direction(pair.Second) * (far - near);
        return pair.FirstExpiresFirst ? (beside, waymark) : (waymark, beside);
    }

    protected override bool SprintsToTheWills => true;

    protected override Vector2 WillsSpot(PartyRole role) => role switch
    {
        MainTank => new(-4.2f, -4.2f), OffTank => new(4.2f, -4.2f),
        MeleeDpsA => new(-4.2f, 4.2f), MeleeDpsB => new(4.2f, 4.2f),
        _ => SpreadSpot(role),
    };
}
