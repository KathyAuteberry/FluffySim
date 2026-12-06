using System.Collections.Generic;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.DsrNative.Eyes;
public sealed class DsrEyesStateOverrides
{
    public PartyRole? SoulMarked { get; set; }
    public IReadOnlyCollection<PartyRole>? FirstRed { get; set; }
    public IReadOnlyList<(int, int)>? DivePicks { get; set; }
}
