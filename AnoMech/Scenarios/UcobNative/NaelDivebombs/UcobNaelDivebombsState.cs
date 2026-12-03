using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UcobNative.NaelDivebombs;

public sealed class UcobNaelDivebombsStateOverrides
{
    public bool? MeteorFirst { get; set; }
    public PartyRole? FirstBait { get; set; }
    public PartyRole? SecondBait { get; set; }
    public PartyRole? ThirdBait { get; set; }
}

public sealed class UcobNaelDivebombsState
{
    // The Ravensbeak before this left Nael on the off tank.
    public PartyRole Tank => PartyRole.OffTank;

    // The five dragons, clockwise from north: two dive at the first bait, one at the second, two at the third.
    public IReadOnlyList<(UcobDragon Dragon, int Bearing)> Dragons { get; }
    public IReadOnlyList<PartyRole> Baits { get; }
    public bool MeteorFirst { get; }
    public IReadOnlyList<PartyRole> Meteors { get; }
    public PartyRole Beam { get; }

    public UcobNaelDivebombsState(Rng rng, UcobNaelDivebombsStateOverrides overrides)
    {
        var slots = rng.Shuffle(Enumerable.Range(0, 8)).Take(5).Order().ToArray();
        var dragons = rng.Shuffle(Enum.GetValues<UcobDragon>());
        Dragons = slots.Select((slot, i) => (dragons[i], slot * 45)).ToArray();
        PartyRole?[] forced = [overrides.FirstBait, overrides.SecondBait, overrides.ThirdBait];
        var baits = new PartyRole[3];
        var free = rng.Shuffle(PerRole.All.Where(r => r != Tank)).ToList();
        for (var i = 0; i < 3; i++)
        {
            var wanted = forced[i] is { } f && free.Contains(f) ? f : free.First(r => !forced.Skip(i + 1).Contains(r));
            baits[i] = wanted;
            free.Remove(wanted);
        }
        Baits = baits;
        MeteorFirst = overrides.MeteorFirst ?? rng.NextBool();
        Meteors = rng.Shuffle(PerRole.All).Take(4).ToArray();
        Beam = rng.NextObj(PerRole.All.Where(r => r != Tank).ToArray());
        DiagnosticLog.Info($"[UcobNaelDivebombs] dragons at {string.Join(", ", slots.Select(s => s * 45))}; baits {string.Join(", ", Baits)}; {(MeteorFirst ? "Meteor Stream then Dalamud Dive" : "Dalamud Dive then Beam")}.");
    }
}
