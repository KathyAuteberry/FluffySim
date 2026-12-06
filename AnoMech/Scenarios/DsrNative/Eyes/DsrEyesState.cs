using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.DsrNative.Eyes;

public sealed class DsrEyesState
{
    public const int Dives = 4;
    public PartyRole SoulMarked { get; }
    public IReadOnlyCollection<PartyRole> FirstRed { get; }
    public IReadOnlyList<(int, int)> DivePicks { get; }
    public Dictionary<Vector3, PartyRole[]> OrbSoakers { get; } = [];
    public HashSet<PartyRole> Red { get; } = [];
    public List<PartyRole>[] DiveTargets { get; } = [[], [], [], []];

    public DsrEyesState(Rng rng, DsrEyesStateOverrides? overrides = null)
    {
        overrides ??= new DsrEyesStateOverrides();
        var roles = Enum.GetValues<PartyRole>();
        SoulMarked = overrides.SoulMarked ?? roles[rng.Next(roles.Length)];
        var firstRed = rng.Shuffle(roles).Take(4).ToList();
        FirstRed = overrides.FirstRed ?? firstRed;
        var picks = new List<(int, int)>();
        for (var i = 0; i < Dives; i++)
        {
            var pair = rng.Shuffle(new[] { 0, 1, 2, 3 }).Take(2).ToList();
            picks.Add((pair[0], pair[1]));
        }
        DivePicks = overrides.DivePicks ?? picks;
    }

    public bool HoldsRed(PartyRole role) => Red.Contains(role);
}
