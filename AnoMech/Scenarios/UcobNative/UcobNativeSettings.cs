using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UcobNative;

public static class UcobNativeSettings
{
    private static readonly string[] Names = ["MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4"];

    public static (PartyRole, string)[] Named(IEnumerable<PartyRole> roles) => roles.Select(r => (r, Names[(int)r])).ToArray();

    public static readonly (int, string)[] Cardinals = [(0, "N"), (90, "E"), (180, "S"), (270, "W")];

    public static readonly (int, string)[] Bearings =
        [(0, "N"), (45, "NE"), (90, "E"), (135, "SE"), (180, "S"), (225, "SW"), (270, "W"), (315, "NW")];
}
