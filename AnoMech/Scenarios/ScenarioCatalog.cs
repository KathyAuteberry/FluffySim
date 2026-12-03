using System.Collections.Generic;
using System.Linq;
using AnoMech.Scenarios.Aloalo.KetudukeAngrySeas;
using AnoMech.Scenarios.Aloalo.KetudukeBlowingBubbles;
using AnoMech.Scenarios.Aloalo.KetudukeFlukeGale;
using AnoMech.Scenarios.Aloalo.KetudukeFlukeTyphoon;
using AnoMech.Scenarios.Aloalo.KetudukeRoar;
using AnoMech.Scenarios.Aloalo.KetudukeStrewnBubbles;
using AnoMech.Scenarios.Aloalo.LalaAnalysis;
using AnoMech.Scenarios.Aloalo.LalaArcaneBlight;
using AnoMech.Scenarios.Aloalo.LalaPlanarTactics;
using AnoMech.Scenarios.Aloalo.LalaSpatialTactics;
using AnoMech.Scenarios.Aloalo.LalaSymmetricSurge;
using AnoMech.Scenarios.Aloalo.StaticeDartboard;
using AnoMech.Scenarios.Aloalo.StaticePinwheel;
using AnoMech.Scenarios.Aloalo.StaticePresentBox;
using AnoMech.Scenarios.Aloalo.StaticeTrickReload;
using AnoMech.Scenarios.Fru.Upstream.P2LightRampant;
using AnoMech.Scenarios.Fru.Upstream.P3Apocalypse;
using AnoMech.Scenarios.Fru.Upstream.P3UltimateRelativity;
using AnoMech.Scenarios.Fru.CrystallizeTime;
using AnoMech.Scenarios.Fru.Upstream.P4DarklitDragonsong;
using AnoMech.Scenarios.Fru.FulgentBlade;
using AnoMech.Scenarios.Fru.ParadiseRegained;
using AnoMech.Scenarios.Top.P2PartySynergy;
using AnoMech.Scenarios.Top.P5Delta;
using AnoMech.Scenarios.Top.P5Omega;
using AnoMech.Scenarios.Top.P5Sigma;
using AnoMech.Scenarios.Tea.P1LivingLiquid;
using AnoMech.Scenarios.Tea.I1LimitCut;
using AnoMech.Scenarios.Tea.I2TemporalStasis;
using AnoMech.Scenarios.Tea.P2BjCc;
using AnoMech.Scenarios.Tea.P3AlexanderPrime;
using AnoMech.Scenarios.Tea.P4PerfectAlexander;
using AnoMech.Scenarios.Top.P6WaveCannon2;
using AnoMech.Scenarios.Ucob.P5Exaflares;
using AnoMech.Scenarios.UcobNative.Blackfire;
using AnoMech.Scenarios.UcobNative.Fellruin;
using AnoMech.Scenarios.UcobNative.HeavensfallIntermission;
using AnoMech.Scenarios.UcobNative.HeavensfallTrio;
using AnoMech.Scenarios.UcobNative.NaelDivebombs;
using AnoMech.Scenarios.UcobNative.NaelLines;
using AnoMech.Scenarios.UcobNative.Quickmarch;
using AnoMech.Scenarios.UcobNative.Twintania;
using AnoMech.Scenarios.Umad;
using AnoMech.Scenarios.Umad.P1TeleTrouncing;
using AnoMech.Scenarios.Umad.P2Forsaken;
using AnoMech.Scenarios.Umad.P3BlackHole;
using AnoMech.Scenarios.Umad.P3LimitCut;
using AnoMech.Scenarios.Umad.P4KefkaSays;
using AnoMech.Scenarios.Umad.P5Celestriad;
using AnoMech.Scenarios.Umad.P5Exaflares;
using AnoMech.Scenarios.Umad.P5Flood;
using AnoMech.Scenarios.Uwu.UltimatePredation;
using AnoMech.Scenarios.Uwu.UltimateSuppression;

namespace AnoMech.Scenarios;

// Every runnable scenario, in menu order, plus the zone -> phase -> scenario tree derived from it in
// first-appearance order. Fresh instances per Create: a scenario holds its run state.
public sealed class ScenarioCatalog
{
    public IReadOnlyList<IScenario> Scenarios { get; }
    public IReadOnlyList<IZone> Zones { get; }
    public IReadOnlyList<ScenarioSidebarSection> SidebarSections { get; }
    private readonly Dictionary<IZone, IReadOnlyList<IPhase>> phasesByZone;
    private readonly Dictionary<IPhase, IReadOnlyList<IScenario>> scenariosByPhase;

    private ScenarioCatalog(IReadOnlyList<IScenario> scenarios)
    {
        Scenarios = scenarios;
        var zones = new List<IZone>();
        var phases = new Dictionary<IZone, List<IPhase>>();
        var byPhase = new Dictionary<IPhase, List<IScenario>>();
        foreach (var scenario in scenarios)
        {
            var phase = scenario.Phase;
            var zone = phase.Zone;
            if (!phases.TryGetValue(zone, out var zonePhases))
            {
                zonePhases = [];
                phases[zone] = zonePhases;
                zones.Add(zone);
            }
            if (!zonePhases.Contains(phase)) zonePhases.Add(phase);
            if (!byPhase.TryGetValue(phase, out var phaseScenarios))
            {
                phaseScenarios = [];
                byPhase[phase] = phaseScenarios;
            }
            phaseScenarios.Add(scenario);
        }
        Zones = zones;
        SidebarSections = ScenarioSidebarSection.Build(Zones);
        phasesByZone = phases.ToDictionary(kv => kv.Key, IReadOnlyList<IPhase> (kv) => kv.Value);
        scenariosByPhase = byPhase.ToDictionary(kv => kv.Key, IReadOnlyList<IScenario> (kv) => kv.Value);
    }

    public IReadOnlyList<IPhase> PhasesOf(IZone zone) => phasesByZone[zone];
    public IReadOnlyList<IScenario> ScenariosOf(IPhase phase) => scenariosByPhase[phase];

    public static ScenarioCatalog Create() => new(
    [
        new Fru.FallOfFaith.FruFallOfFaithScenario(),
        new Fru.DiamondDust.FruDiamondDustScenario(),
        new Fru.MirrorMirror.FruMirrorMirrorScenario(),
        new Fru.LightRampant.FruLightRampantScenario(),
        new Fru.UltimateRelativity.FruUltimateRelativityScenario(),
        new Fru.Apocalypse.FruApocalypseScenario(),
        new Fru.Darklit.FruDarklitScenario(),
        new Dsr.P1Knights.DsrP1KnightsScenario(),
        new Dsr.Strength.DsrStrengthScenario(),
        new Dsr.Strength2.DsrStrength2Scenario(),
        new Dsr.Sanctity1.DsrSanctity1Scenario(),
        new Dsr.Sanctity2.DsrSanctity2Scenario(),
        new Dsr.P3Nidhogg.DsrP3NidhoggScenario(),
        new Dsr.P4Eyes.DsrP4EyesScenario(),
        new Dsr.P5Wrath.DsrP5WrathScenario(),
        new Dsr.P5Death.DsrP5DeathScenario(),
        new Dsr.P6DoubleDragons.DsrP6DoubleDragonsScenario(),
        new Dsr.P6DoubleDragons.DsrP6CauterizeScenario(),
        new Dsr.P7DragonKing.DsrP7DragonKingScenario(),
        new Dsr.P7DragonKing.DsrP7DragonKingScenario(Dsr.P7DragonKing.DsrP7Practice.ExaflaresEdge),
        new Dsr.P7DragonKing.DsrP7DragonKingScenario(Dsr.P7DragonKing.DsrP7Practice.AkhMornsEdge),
        new Dsr.P7DragonKing.DsrP7DragonKingScenario(Dsr.P7DragonKing.DsrP7Practice.GigaflaresEdge),
        new Dsr.P7DragonKing.DsrP7DragonKingScenario(Dsr.P7DragonKing.DsrP7Practice.MornAfahsEdge),
        new Dmu.GravenImage1.DmuGravenImage1Scenario(),
        new Dmu.GravenImage2.DmuGravenImage2Scenario(),
        new Dmu.GravenImage3.DmuGravenImage3Scenario(),
        new Dmu.Forsaken.DmuForsakenScenario(),
        new Dmu.Trine.DmuTrineScenario(),
        new Dmu.Elements.DmuElementsScenario(),
        new Dmu.LimitCut.DmuLimitCutScenario(),
        new Dmu.BlackHole.DmuBlackHoleScenario(),
        new Dmu.KefkaSays.DmuKefkaSaysScenario(),
        new Dmu.P5.DmuP5Scenario(),
        new Dmu.UltimaRepeater.DmuUltimaRepeaterScenario(),
        new Dmu.Flood.DmuFloodScenario(),
        new Dmu.Orchestra.DmuOrchestraScenario(),
        new Dmu.Celestriad.DmuCelestriadScenario(),
        new Dmu.Exaflares.DmuExaflaresScenario(),
        new Dmu.ForsakenNull.DmuForsakenNullScenario(),
        new TopNative.ProgramLoop.TopProgramLoopScenario(),
        new TopNative.Pantokrator.TopPantokratorScenario(),
        new TopNative.PartySynergy.TopPartySynergyScenario(),
        new TopNative.LimitlessSynergy.TopLimitlessSynergyScenario(),
        new TopNative.Transition.TopTransitionScenario(),
        new TopNative.HelloWorld.TopHelloWorldScenario(),
        new TopNative.OversampledWaveCannon.TopOversampledWaveCannonScenario(),
        new TopNative.BlueScreen.TopBlueScreenScenario(),
        new TopNative.Delta.TopDeltaScenario(),
        new TopNative.Sigma.TopSigmaScenario(),
        new TopNative.Omega.TopOmegaScenario(),
        new TopNative.WaveCannon2.TopWaveCannon2Scenario(),
        new UmadP1TeleTrouncingScenario(),
        new UmadP2ForsakenScenario(),
        new UmadP3LimitCutScenario(),
        new UmadP3BlackHoleScenario(),
        new UmadP4KefkaSaysScenario(),
        new UmadP5FloodScenario(),
        new UmadP5CelestriadScenario(),
        new UmadP5ExaflaresScenario(),
        new UmadP5ForsakenNull(),
        new FruP2LightRampantScenario(),
        new FruP3UltimateRelativityScenario(),
        new FruP3ApocalypseScenario(),
        new FruP4DarklitDragonsongScenario(),
        new Fru.Upstream.P4CrystallizeTime.FruP4CrystallizeTimeScenario(),
        new Fru.Upstream.P5FulgentBlade.FruP5FulgentBladeScenario(),
        new Fru.Upstream.P5ParadiseRegained.FruP5ParadiseRegainedScenario(),
        new FruCrystallizeTimeScenario(),
        new Fru.Pandora.FruPandoraSequenceScenario(),
        new FruFulgentBladeScenario(),
        new FruParadiseRegainedScenario(),
        new Fru.Pandora.FruPolarizingStrikesScenario(),
        new Fru.Pandora.FruPandorasBoxScenario(),
        new TopP2PartySynergyScenario(),
        new TopP5DeltaScenario(),
        new TopP5SigmaScenario(),
        new TopP5OmegaScenario(),
        new TopP6WaveCannon2Scenario(),
        new TeaP1LivingLiquidScenario(),
        new TeaI1LimitCutScenario(),
        new TeaP2BjCcScenario(),
        new TeaI2TemporalStasisScenario(),
        new TeaP3AlexanderPrimeScenario(P3Practice.Inception),
        new TeaP3AlexanderPrimeScenario(P3Practice.Wormhole),
        new TeaP4PerfectAlexanderScenario(),
        new TeaP4PerfectAlexanderScenario(P4Practice.FateCalibrationAlpha),
        new TeaP4PerfectAlexanderScenario(P4Practice.FateCalibrationBeta),
        new TeaP4PerfectAlexanderScenario(P4Practice.Exatrines),
        new Uwu.Friction.UwuFrictionScenario(),
        new Uwu.Midruda.UwuMidrudaScenario(),
        new Uwu.WakingGaruda.UwuWakingGarudaScenario(),
        new Uwu.IfritDash.UwuIfritDashScenario(),
        new Uwu.InfernalNails.UwuInfernalNailsScenario(),
        new Uwu.WakingTitan.UwuWakingTitanScenario(),
        new Uwu.WokenTitan.UwuWokenTitanScenario(),
        new Uwu.Ultima.UwuUltimaScenario(),
        new Uwu.Predation.UwuPredationScenario(),
        new Uwu.Annihilation.UwuAnnihilationScenario(),
        new Uwu.Suppression.UwuSuppressionScenario(),
        new UltimatePredationScenario(),
        new UltimateSuppressionScenario(),
        new UcobTwintaniaScenario(),
        new UcobHeavensfallScenario(),
        new UcobNaelLinesScenario(),
        new UcobNaelDivebombsScenario(),
        new UcobQuickmarchScenario(),
        new UcobBlackfireScenario(),
        new UcobFellruinScenario(),
        new UcobHeavensfallTrioScenario(),
        new UcobP5ExaflaresScenario(),
        new KetudukeFlukeGaleScenario(),
        new KetudukeBlowingBubblesScenario(),
        new KetudukeStrewnBubblesScenario(),
        new KetudukeRoarScenario(),
        new KetudukeAngrySeasScenario(),
        new KetudukeFlukeTyphoonScenario(),
        new LalaArcaneBlightScenario(),
        new LalaAnalysisScenario(),
        new LalaPlanarTacticsScenario(),
        new LalaSpatialTacticsScenario(),
        new LalaSymmetricSurgeScenario(),
        new StaticeTrickReloadScenario(),
        new StaticeDartboardScenario(),
        new StaticePresentBoxScenario(),
        new StaticePinwheelScenario(),
    ]);
}
