using System;
using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Core.Game.Party;

// Who sits in one party seat. SimParty respawns a seat only when its slot changes between runs, so
// equal slots must compare equal (records).
public abstract record PartySlot;

public sealed record PlayerSlot : PartySlot;

public sealed record BotSlot(PartyMemberPreset Preset) : PartySlot;

// A seat a real player holds over the network.
public sealed record PuppetSlot(PartyMemberPreset Preset) : PartySlot;

// The seats a duty has. A seat outside it stays empty for every provider, so a light party keeps
// the full party's role ids and an 8-seat roster with four nulls.
public sealed class PartyLayout
{
    public static readonly PartyLayout Full = new(Enum.GetValues<PartyRole>());

    // Criterion dungeons: one tank, one healer, a melee and a ranged DPS.
    public static readonly PartyLayout LightParty = new([PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.PhysRangedDps]);

    private PartyLayout(IReadOnlyList<PartyRole> seats) => Seats = seats;

    public IReadOnlyList<PartyRole> Seats { get; }

    public bool IsFull => Seats.Count == Enum.GetValues<PartyRole>().Length;

    public bool Has(PartyRole role) => Seats.Contains(role);

    // The seat a player who prefers `role` takes: that one, else this layout's seat of the same kind.
    public PartyRole SeatFor(PartyRole role)
    {
        if (Has(role)) return role;
        return Seats.FirstOrDefault(seat => Kind(seat) == Kind(role), Seats.FirstOrDefault(seat => seat.IsDps() == role.IsDps(), Seats[0]));
    }

    private static int Kind(PartyRole role) => role.IsTank() ? 0 : role.IsHealer() ? 1 : role.IsMelee() ? 2 : 3;
}

// The party one run plays with, asked when the run starts.
public interface IPartyProvider
{
    // Indexed by PartyRole; null leaves the seat empty. Seats outside `layout` are always null.
    IReadOnlyList<PartySlot?> Roster(uint playerJob, PartyLayout layout);

    // Why this party can't sit in `layout`, e.g. a player holding a seat the duty doesn't have.
    string? SeatingRefusal(PartyLayout layout) => null;
}

public sealed record LocalPartyProvider : IPartyProvider
{
    public PartyRole? RoleOverride { get; init; }
    public bool Solo { get; init; }
    public bool Spectator { get; init; }

    public IReadOnlyList<PartySlot?> Roster(uint playerJob, PartyLayout layout)
    {
        var playerRole = layout.SeatFor(RoleOverride ?? PartyPresets.SkipRoleForJob(playerJob));
        return Enum.GetValues<PartyRole>()
            .Select(role => !layout.Has(role) ? null
                : role == playerRole && !Spectator ? new PlayerSlot()
                : Solo ? null
                : (PartySlot?)new BotSlot(PartyPresets.Standard[(int)role]))
            .ToList();
    }
}
