using System.Numerics;
using AnoMech.Core.Game.Party;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.DmuNative.GravenImage3;

public sealed class DmuGravenImage3ElementalUptimeAi : DmuGravenImage3ElementalAi
{
    public override string Name => "Elemental – Megabin (Filipino box, uptime)";

    public override float ReachFor(string label) => label == "FinalMysteryMagic" ? 0.6f : base.ReachFor(label);

    protected override Vector2 LastMysteryMagicSpot(PartyRole role, ThunderRoll thunder, bool stacks) => UptimeSpot(role, thunder, stacks);

    internal static Vector2 UptimeSpot(PartyRole role, ThunderRoll thunder, bool stacks)
    {
        var anchor = stacks ? StackBesideKefka(role, thunder) : SpreadAroundKefka(role, thunder);
        return DmuMysteryMagic.NearestSafe(anchor, p => DmuMysteryMagic.SafeFromThunder(p, thunder, margin: 1.5f), reach: 19f);
    }

    private static Vector2 StackBesideKefka(PartyRole role, ThunderRoll thunder)
    {
        var north = role.IsDps();
        var west = north == thunder.RunsSoutheast;
        return new(west ? -5.5f : 5.5f, north ? -5.5f : 5.5f);
    }

    private static Vector2 SpreadAroundKefka(PartyRole role, ThunderRoll thunder)
    {
        if (MeleeSpot(role) is not { } spot) return SpreadAnchor(role);
        return AcrossTheLane(spot, thunder) && !DmuMysteryMagic.SafeFromThunder(spot, thunder) ? Vector2.Zero : spot;
    }

    private static Vector2? MeleeSpot(PartyRole role) => role switch
    {
        MainTank => new(-6f, 6f), OffTank => new(6f, 6f),
        MeleeDpsA => new(-6f, -6f), MeleeDpsB => new(6f, -6f),
        _ => null,
    };

    private static bool AcrossTheLane(Vector2 spot, ThunderRoll thunder) => spot.X * spot.Y < 0f == thunder.RunsSoutheast;
}
