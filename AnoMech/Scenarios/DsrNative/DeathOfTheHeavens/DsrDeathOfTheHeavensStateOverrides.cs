using System.Collections.Generic;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.DsrNative.DeathOfTheHeavens;
public sealed class DsrDeathOfTheHeavensStateOverrides
{
    public bool? PlayerDoom { get; set; }
    public float? WarriorBearing { get; set; }
    public IReadOnlyCollection<PartyRole>? Dooms { get; set; }
    public float? ThordanBearing { get; set; }
    public float? EyeBearing { get; set; }
    public bool? FirstDoomSquare { get; set; }
    public int? PlayerCongaSlot { get; set; }
}
