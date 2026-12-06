using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.DmuNative.KefkaSays;

// What each of the player's Kefka Says debuffs means once the lie is applied. This is what the
// fight does, the same for every strat; where to stand for it is the strat's business.
public static class DmuKefkaSaysLearnSheet
{
    public const float Wave1GivenAt = 20.36f;
    public const float Wave2GivenAt = 35.28f;
    public const float Wave3GivenAt = 51.67f;
    public const float FirstChaosGivenAt = 27.28f;
    public const float SecondChaosGivenAt = 40.99f;

    public const float FloodOfNaught = 62.9f;
    public const float FirstElements = 71.37f;
    public const float SecondElements = 96.48f;
    public const float FirstShriek = 80.49f;
    public const float SecondShriek = 104.39f;
    public const float StrayFlames = 92.4f;
    public const float StraySpray = 115.1f;

    private static readonly string[] Columns = ["Mechanic", "Your debuff", "Kefka says", "So"];

    public static LearnSheet Build(DmuKefkaSaysState state, PartyRole role)
    {
        var rows = new List<LearnSheetRow>();

        if (state.AccelerationBomb(role) is { } bomb)
            rows.Add(Row(bomb.GivenAt, bomb.ResolvesAt, StatusId.AccelerationBomb, "Acceleration Bomb", "Acceleration Bomb", bomb.Real,
                bomb.Real ? "Stand still when it goes off" : "Keep moving when it goes off"));

        for (var k = 0; k < 2; k++)
            rows.Add(Elements(state, role, k));

        rows.Add(Shriek(state.Wave1, state.Wave1True, role, Wave1GivenAt, FirstShriek, "Death Shriek 1"));
        rows.Add(Shriek(state.Wave2, state.Wave2True, role, Wave2GivenAt, SecondShriek, "Death Shriek 2"));
        rows.Add(Flood(state, role));
        rows.Add(Chaos(state, state.InfernoMystery, StatusId.Entropy, "Stray Flames", StrayFlames));
        rows.Add(Chaos(state, state.TsunamiMystery, StatusId.DynamicFluid, "Stray Spray", StraySpray));

        return new LearnSheet(Columns, rows.OrderBy(r => r.ResolvesAt).ToList());
    }

    private static LearnSheetRow Elements(DmuKefkaSaysState state, PartyRole role, int k)
    {
        var wave = state.ElemRoles[k];
        var isTrue = state.ElemTrue[k];
        var givenAt = ReferenceEquals(wave, state.Wave1) ? Wave1GivenAt : Wave2GivenAt;
        var resolvesAt = k == 0 ? FirstElements : SecondElements;
        var mechanic = $"Death Bolt / Wave {k + 1}";
        switch (Array.IndexOf(wave.List, role) % 4)
        {
            case 2:
                return Row(givenAt, resolvesAt, StatusId.ForkedLightning, mechanic, "Forked Lightning", isTrue, isTrue ? "Spread" : "Stack");
            case 3:
                return Row(givenAt, resolvesAt, StatusId.CompressedWater, mechanic, "Compressed Water", isTrue, isTrue ? "Stack" : "Spread");
            default:
                return new LearnSheetRow(givenAt, resolvesAt, 0, [mechanic, "None", "", "Join a stack"]);
        }
    }

    private static LearnSheetRow Shriek(RoleList wave, bool isTrue, PartyRole role, float givenAt, float resolvesAt, string mechanic)
    {
        var index = Array.IndexOf(wave.List, role);
        var holder = index is 0 or 4;
        var look = isTrue ? "Look away from the shrieks" : "Look at the shrieks";
        return new LearnSheetRow(givenAt, resolvesAt, holder ? StatusId.CursedShriek : (ushort)0,
            [mechanic, holder ? "Cursed Shriek (a source)" : "None", Says(isTrue), look]);
    }

    // Beyond Death takes the antilight matching its wound, Allagan Field the other one, whether
    // or not the casts lie: the two lies cancel out.
    private static LearnSheetRow Flood(DmuKefkaSaysState state, PartyRole role)
    {
        var index = Array.IndexOf(state.Wave3.List, role);
        var beyondDeath = index % 2 == 0;
        var white = state.Wounds[index];
        var takeWhite = beyondDeath ? white : !white;
        var whiteOnLeft = state.Antilights[0].Antilight == Antilight.White;
        var local = new Vector3(takeWhite == whiteOnLeft ? -8f : 8f, 0f, 0f);
        var side = GuidanceText.Direction(state.NeoExdeathDirection.Apply(local));
        var debuff = $"{(beyondDeath ? "Beyond Death" : "Allagan Field")} + {(white ? "White" : "Black")} Wound";
        return new LearnSheetRow(Wave3GivenAt, FloodOfNaught, beyondDeath ? StatusId.BeyondDeath : StatusId.AllaganField,
            ["Flood of Naught", debuff, Says(state.Wave3True), $"Take the {(takeWhite ? "White" : "Black")} antilight ({side} side)"]);
    }

    private static LearnSheetRow Chaos(DmuKefkaSaysState state, ChaosMystery mystery, ushort status, string mechanic, float resolvesAt)
    {
        var givenAt = state.ChaosMysteries.Count > 0 && state.ChaosMysteries[0].Cast == mystery.Cast ? FirstChaosGivenAt : SecondChaosGivenAt;
        var debuff = mystery.Cast == ChaosCast.Inferno ? "Entropy" : "Dynamic Fluid";
        return Row(givenAt, resolvesAt, status, mechanic, debuff, mystery.IsTrue,
            mystery.SolutionIsChariot ? "Bait in the middle, then get out" : "Bait in the middle, then stay in");
    }

    private static LearnSheetRow Row(float givenAt, float resolvesAt, ushort status, string mechanic, string debuff, bool isTrue, string so)
        => new(givenAt, resolvesAt, status, [mechanic, debuff, Says(isTrue), so]);

    private static string Says(bool isTrue) => isTrue ? "Truth" : "Lie";
}
