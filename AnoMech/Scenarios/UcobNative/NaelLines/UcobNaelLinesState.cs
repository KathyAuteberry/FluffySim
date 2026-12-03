using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UcobNative.NaelLines;

public sealed class UcobNaelLinesStateOverrides
{
    public bool? FirstLineChariot { get; set; }
    public bool? SecondLineChariot { get; set; }
    public bool? ThirdLineChariot { get; set; }
    public PartyRole? FirstFire { get; set; }
    public PartyRole? SecondFire { get; set; }
    public PartyRole? RavenDive { get; set; }
}

public sealed class UcobNaelLinesState
{
    // First line: Dynamo, then Chariot or Beam. Second: Beam, then Chariot or Dynamo. Third: Raven
    // Dive, then Chariot or Dynamo.
    public bool FirstLineChariot { get; }
    public bool SecondLineChariot { get; }
    public bool ThirdLineChariot { get; }
    public IReadOnlyList<PartyRole> Fires { get; }
    public IReadOnlyList<IReadOnlyList<PartyRole>> Lightnings { get; }
    // Each set in the order its Dooms run out.
    public IReadOnlyList<IReadOnlyList<PartyRole>> Dooms { get; }
    public IReadOnlyList<PartyRole> Wings { get; }
    public IReadOnlyList<PartyRole> Beams { get; }
    public PartyRole RavenDive { get; }
    public IReadOnlyList<int> DragonBearings { get; }

    // Where each Wings of Salvation was aimed, in cast order: known only once it has been cast.
    public List<Vector2> WingSpots { get; } = [];

    public UcobNaelLinesState(Rng rng, UcobNaelLinesStateOverrides overrides)
    {
        FirstLineChariot = overrides.FirstLineChariot ?? rng.NextBool();
        SecondLineChariot = overrides.SecondLineChariot ?? rng.NextBool();
        ThirdLineChariot = overrides.ThirdLineChariot ?? rng.NextBool();
        var second = overrides.SecondFire ?? rng.NextObj(PerRole.All);
        // The second Fire's player keeps out of the third one, so it cannot be theirs.
        Fires = [overrides.FirstFire ?? rng.NextObj(PerRole.All), second,
            rng.NextObj(PerRole.All.Where(r => r != second).ToArray()), rng.NextObj(PerRole.All)];
        Lightnings = Enumerable.Range(0, 4).Select(_ => (IReadOnlyList<PartyRole>)rng.Shuffle(PerRole.All).Take(2).ToArray()).ToArray();
        Dooms = new[] { 2, 3, 3 }.Select(n => (IReadOnlyList<PartyRole>)rng.Shuffle(PerRole.All).Take(n).ToArray()).ToArray();
        Wings = Enumerable.Range(0, 8).Select(_ => rng.NextObj(PerRole.All)).ToArray();
        Beams = Enumerable.Range(0, 2).Select(_ => rng.NextObj(PerRole.All)).ToArray();
        RavenDive = overrides.RavenDive ?? rng.NextObj(PerRole.All);
        DragonBearings = rng.Shuffle(Enumerable.Range(0, 8).Select(i => i * 45)).Take(5).ToArray();
        DiagnosticLog.Info($"[UcobNaelLines] chariots {FirstLineChariot}/{SecondLineChariot}/{ThirdLineChariot}; Fires {string.Join(", ", Fires)}; Dooms {string.Join(" | ", Dooms.Select(d => string.Join(", ", d)))}; Lightnings {string.Join(" | ", Lightnings.Select(d => string.Join("+", d)))}; Raven Dive on {RavenDive}.");
    }
}
