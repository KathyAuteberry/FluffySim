using System;
using System.Collections.Generic;
using System.Linq;
using AnoMech.Postmortem.Live;
using AnoMech.Scenarios.DmuNative.BlackHole;
using AnoMech.Scenarios.DmuNative.Elements;
using AnoMech.Scenarios.DmuNative.Forsaken;
using AnoMech.Scenarios.DmuNative.GravenImage1;
using AnoMech.Scenarios.DmuNative.GravenImage2;
using AnoMech.Scenarios.DmuNative.GravenImage3;
using AnoMech.Scenarios.DmuNative.LimitCut;
using AnoMech.Scenarios.DmuNative.Trine;
using AnoMech.Scenarios.FruNative.Apocalypse;
using AnoMech.Scenarios.FruNative.CrystallizeTime;
using AnoMech.Scenarios.FruNative.Darklit;
using AnoMech.Scenarios.FruNative.DiamondDust;
using AnoMech.Scenarios.FruNative.FallOfFaith;
using AnoMech.Scenarios.FruNative.FulgentBlade;
using AnoMech.Scenarios.FruNative.LightRampant;
using AnoMech.Scenarios.FruNative.MirrorMirror;
using AnoMech.Scenarios.FruNative.Pandora;
using AnoMech.Scenarios.FruNative.ParadiseRegained;
using AnoMech.Scenarios.FruNative.UltimateRelativity;

namespace AnoMech.Postmortem.Stats;

// Which native scenario practises what the wipe review blames a wipe on. A mechanic that comes more than
// once in a fight belongs to a scenario only until `Before`, in seconds from the pull, or in one phase.
public static class PracticeMap
{
    private const uint Dmu = ReviewDuties.DancingMad, Fru = ReviewDuties.FuturesRewritten;

    public sealed record Row(uint Duty, Type Scenario, string Mechanic, double Before = double.PositiveInfinity, string? Phase = null);

    // The first row that fits counts.
    public static readonly IReadOnlyList<Row> Rows =
    [
        .. Each(Dmu, typeof(DmuGravenImage1Scenario), 60, "Revolting Ruin III", "Mystery Magic", "Mystery Magic 2", "Blizzard III Blowout", "Flagrant Fire III", "Wave Cannon", "Wave Cannon tower", "Wave Cannon towers", "Double-trouble Trap"),
        .. Each(Dmu, typeof(DmuGravenImage2Scenario), 130, "Revolting Ruin III", "Mystery Magic", "Blizzard III Blowout", "Flagrant Fire III", "Vitrophyre", "Gravitas", "Gravitas puddles", "Gravity III", "Double-trouble Trap"),
        .. Each(Dmu, typeof(DmuGravenImage3Scenario), 200, "Tele-trouncing", "Double-trouble Trap", "Flagrant Fire III", "Last Mystery Magic"),
        .. Each(Dmu, typeof(DmuForsakenScenario), null, "Forsaken", "Spelldriver"),
        .. Each(Dmu, typeof(DmuTrineScenario), null, "Trine", "Wings of Destruction"),
        .. Each(Dmu, typeof(DmuElementsScenario), 510, "Bowels of Agony", "Implosion", "Inferno", "Tsunami", "Stray Flames", "Stray Spray", "Cyclone", "Thunder III"),
        .. Each(Dmu, typeof(DmuLimitCutScenario), 565, "Umbra Smash", "Vacuum Wave", "Limit Cut", "Cyclone", "Thunder III"),
        .. Each(Dmu, typeof(DmuBlackHoleScenario), null, "Black Hole", "Black Hole tethers", "Accretion", "Primordial Crust", "Slap Happy", "Stomp-a-Mole", "Implosion", "Thunder III"),

        .. Each(Fru, typeof(FruFallOfFaithScenario), null, "Fall of Faith"),
        .. Each(Fru, typeof(FruDiamondDustScenario), 250, "Diamond Dust", "Scythe Kick", "House of Light cones", "House of Light", "Sinbound Holy"),
        .. Each(Fru, typeof(FruMirrorMirrorScenario), 305, "Mirror, Mirror", "House of Light", "Banish III"),
        .. Each(Fru, typeof(FruLightRampantScenario), null, "Light Rampant", "Banish III"),
        .. Each(Fru, typeof(FruUltimateRelativityScenario), null, "Ultimate Relativity"),
        .. Each(Fru, typeof(FruApocalypseScenario), null, "Apocalypse", "Dark Water III"),
        new(Fru, typeof(FruApocalypseScenario), "Spirit Taker", Phase: "Phase 3"),
        .. Each(Fru, typeof(FruDarklitScenario), null, "Darklit Dragonsong"),
        .. Each(Fru, typeof(FruCrystallizeTimeScenario), null, "Crystallize Time"),
        .. Each(Fru, typeof(FruFulgentBladeScenario), null, "Fulgent Blade"),
        new(Fru, typeof(FruFulgentBladeScenario), "Akh Morn", Phase: "Phase 5"),
        .. Each(Fru, typeof(FruParadiseRegainedScenario), null, "Wings Dark and Light"),
        .. Each(Fru, typeof(FruPolarizingStrikesScenario), null, "Polarizing Strikes"),
    ];

    public static Type? ScenarioFor(SavedPull pull)
    {
        var step = pull.Detail?.Chain.FirstOrDefault();
        // An older pull has no details to tell a mechanic's first time from its second.
        return Rows.FirstOrDefault(r => r.Duty == pull.Territory && r.Mechanic == pull.Mechanic
            && (step == null ? Rows.Where(o => (o.Duty, o.Mechanic) == (r.Duty, r.Mechanic)).All(o => o == r) && r.Phase == null
                : step.T < r.Before && (r.Phase == null || r.Phase == pull.Detail!.Phase)))?.Scenario;
    }

    private static IEnumerable<Row> Each(uint duty, Type scenario, double? before, params string[] mechanics)
        => mechanics.Select(m => new Row(duty, scenario, m, before ?? double.PositiveInfinity));
}
