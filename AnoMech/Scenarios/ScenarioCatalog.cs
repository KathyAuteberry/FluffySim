using System.Collections.Generic;
using System.Linq;
using AnoMech.Scenarios.AloaloNative.KetudukeAngrySeas;
using AnoMech.Scenarios.AloaloNative.KetudukeBlowingBubbles;
using AnoMech.Scenarios.AloaloNative.KetudukeFlukeGale;
using AnoMech.Scenarios.AloaloNative.KetudukeFlukeTyphoon;
using AnoMech.Scenarios.AloaloNative.KetudukeRoar;
using AnoMech.Scenarios.AloaloNative.KetudukeStrewnBubbles;
using AnoMech.Scenarios.AloaloNative.LalaAnalysis;
using AnoMech.Scenarios.AloaloNative.LalaArcaneBlight;
using AnoMech.Scenarios.AloaloNative.LalaPlanarTactics;
using AnoMech.Scenarios.AloaloNative.LalaSpatialTactics;
using AnoMech.Scenarios.AloaloNative.LalaSymmetricSurge;
using AnoMech.Scenarios.AloaloNative.StaticeDartboard;
using AnoMech.Scenarios.AloaloNative.StaticePinwheel;
using AnoMech.Scenarios.AloaloNative.StaticePresentBox;
using AnoMech.Scenarios.AloaloNative.StaticeTrickReload;
using AnoMech.Scenarios.Dsr.P3Nidhogg;
using AnoMech.Scenarios.Dsr.P5DeathOfTheHeavens;
using AnoMech.Scenarios.Dsr.P5WrathOfTheHeavens;
using AnoMech.Scenarios.Dsr.P6WrothFlames;
using AnoMech.Scenarios.Dsr.P7ExaflaresEdge;
using AnoMech.Scenarios.Fru.P2DiamondDust;
using AnoMech.Scenarios.Fru.P2LightRampant;
using AnoMech.Scenarios.Fru.P3Apocalypse;
using AnoMech.Scenarios.Fru.P3UltimateRelativity;
using AnoMech.Scenarios.FruNative.CrystallizeTime;
using AnoMech.Scenarios.Fru.P4DarklitDragonsong;
using AnoMech.Scenarios.FruNative.FulgentBlade;
using AnoMech.Scenarios.FruNative.ParadiseRegained;
using AnoMech.Scenarios.Top.P2PartySynergy;
using AnoMech.Scenarios.Top.P5Delta;
using AnoMech.Scenarios.Top.P5Omega;
using AnoMech.Scenarios.Top.P5Sigma;
using AnoMech.Scenarios.TeaNative.LivingLiquid;
using AnoMech.Scenarios.TeaNative.LimitCut;
using AnoMech.Scenarios.TeaNative.TemporalStasis;
using AnoMech.Scenarios.TeaNative.BjCc;
using AnoMech.Scenarios.TeaNative.AlexanderPrime;
using AnoMech.Scenarios.TeaNative.PerfectAlexander;
using AnoMech.Scenarios.Tea.I1LimitCut;
using AnoMech.Scenarios.Tea.P3Wormhole;
using AnoMech.Scenarios.Top.P6WaveCannon2;
using AnoMech.Scenarios.Ucob.P5Exaflares;
using AnoMech.Scenarios.UcobNative.Adds;
using AnoMech.Scenarios.UcobNative.Blackfire;
using AnoMech.Scenarios.UcobNative.Exaflares;
using AnoMech.Scenarios.UcobNative.Fellruin;
using AnoMech.Scenarios.UcobNative.GoldenBahamut;
using AnoMech.Scenarios.UcobNative.GrandOctet;
using AnoMech.Scenarios.UcobNative.Heavensfall;
using AnoMech.Scenarios.UcobNative.HeavensfallTrio;
using AnoMech.Scenarios.UcobNative.NaelDivebombs;
using AnoMech.Scenarios.UcobNative.NaelLines;
using AnoMech.Scenarios.UcobNative.Quickmarch;
using AnoMech.Scenarios.UcobNative.SeventhUmbralEra;
using AnoMech.Scenarios.UcobNative.Tenstrike;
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
using AnoMech.Scenarios.Uwu.P3TitanGaols;
using AnoMech.Scenarios.Uwu.UltimateAnnihilation;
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
        new FruNative.FallOfFaith.FruFallOfFaithScenario(),
        new FruNative.DiamondDust.FruDiamondDustScenario(),
        new FruNative.MirrorMirror.FruMirrorMirrorScenario(),
        new FruNative.LightRampant.FruLightRampantScenario(),
        new FruNative.UltimateRelativity.FruUltimateRelativityScenario(),
        new FruNative.Apocalypse.FruApocalypseScenario(),
        new FruNative.Darklit.FruDarklitScenario(),
        new DsrNative.HolySee.DsrHolySeeScenario(),
        new DsrNative.Strength1.DsrStrength1Scenario(),
        new DsrNative.Strength2.DsrStrength2Scenario(),
        new DsrNative.Sanctity1.DsrSanctity1Scenario(),
        new DsrNative.Sanctity2.DsrSanctity2Scenario(),
        new DsrNative.Nidhogg.DsrNidhoggScenario(),
        new DsrNative.Eyes.DsrEyesScenario(),
        new DsrNative.WrathOfTheHeavens.DsrWrathOfTheHeavensScenario(),
        new DsrNative.DeathOfTheHeavens.DsrDeathOfTheHeavensScenario(),
        new DsrNative.DoubleDragons.DsrDoubleDragonsScenario(),
        new DsrNative.DoubleDragons.DsrCauterizeScenario(),
        new DsrNative.DragonKing.DsrDragonKingScenario(),
        new DsrNative.DragonKing.DsrDragonKingScenario(DsrNative.DragonKing.DsrP7Practice.ExaflaresEdge),
        new DsrNative.DragonKing.DsrDragonKingScenario(DsrNative.DragonKing.DsrP7Practice.AkhMornsEdge),
        new DsrNative.DragonKing.DsrDragonKingScenario(DsrNative.DragonKing.DsrP7Practice.GigaflaresEdge),
        new DsrNative.DragonKing.DsrDragonKingScenario(DsrNative.DragonKing.DsrP7Practice.MornAfahsEdge),
        new DmuNative.GravenImage1.DmuGravenImage1Scenario(),
        new DmuNative.GravenImage2.DmuGravenImage2Scenario(),
        new DmuNative.GravenImage3.DmuGravenImage3Scenario(),
        new DmuNative.Forsaken.DmuForsakenScenario(),
        new DmuNative.Trine.DmuTrineScenario(),
        new DmuNative.Elements.DmuElementsScenario(),
        new DmuNative.LimitCut.DmuLimitCutScenario(),
        new DmuNative.BlackHole.DmuBlackHoleScenario(),
        new DmuNative.KefkaSays.DmuKefkaSaysScenario(),
        new DmuNative.GodKefka.DmuGodKefkaScenario(),
        new DmuNative.UltimaRepeater.DmuUltimaRepeaterScenario(),
        new DmuNative.Flood.DmuFloodScenario(),
        new DmuNative.Orchestra.DmuOrchestraScenario(),
        new DmuNative.Celestriad.DmuCelestriadScenario(),
        new DmuNative.Exaflares.DmuExaflaresScenario(),
        new DmuNative.ForsakenNull.DmuForsakenNullScenario(),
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
        new Fru.P4CrystallizeTime.FruP4CrystallizeTimeScenario(),
        new Fru.P5FulgentBlade.FruP5FulgentBladeScenario(),
        new Fru.P5ParadiseRegained.FruP5ParadiseRegainedScenario(),
        new FruCrystallizeTimeScenario(),
        new FruNative.Pandora.FruPandoraSequenceScenario(),
        new FruFulgentBladeScenario(),
        new FruParadiseRegainedScenario(),
        new FruNative.Pandora.FruPolarizingStrikesScenario(),
        new FruNative.Pandora.FruPandorasBoxScenario(),
        new TopP2PartySynergyScenario(),
        new TopP5DeltaScenario(),
        new TopP5SigmaScenario(),
        new TopP5OmegaScenario(),
        new TopP6WaveCannon2Scenario(),
        new TeaLivingLiquidScenario(),
        new TeaLimitCutScenario(),
        new TeaBjCcScenario(),
        new TeaTemporalStasisScenario(),
        new TeaAlexanderPrimeScenario(P3Practice.Inception),
        new TeaAlexanderPrimeScenario(P3Practice.Wormhole),
        new TeaPerfectAlexanderScenario(),
        new TeaPerfectAlexanderScenario(P4Practice.FateCalibrationAlpha),
        new TeaPerfectAlexanderScenario(P4Practice.FateCalibrationBeta),
        new TeaPerfectAlexanderScenario(P4Practice.Exatrines),
        new UwuNative.Friction.UwuFrictionScenario(),
        new UwuNative.Midruda.UwuMidrudaScenario(),
        new UwuNative.WakingGaruda.UwuWakingGarudaScenario(),
        new UwuNative.IfritDash.UwuIfritDashScenario(),
        new UwuNative.InfernalNails.UwuInfernalNailsScenario(),
        new UwuNative.WakingTitan.UwuWakingTitanScenario(),
        new UwuNative.WokenTitan.UwuWokenTitanScenario(),
        new UwuNative.Ultima.UwuUltimaScenario(),
        new UwuNative.Predation.UwuPredationScenario(),
        new UwuNative.Annihilation.UwuAnnihilationScenario(),
        new UwuNative.Suppression.UwuSuppressionScenario(),
        new UwuNative.PrimalRoulette.UwuPrimalRouletteScenario(),
        new DsrP3NidhoggScenario(),
        new DsrP5WrathOfTheHeavensScenario(),
        new DsrP5DeathOfTheHeavensScenario(),
        new DsrP6WrothFlamesScenario(),
        new DsrP7ExaflaresEdgeScenario(),
        new TeaI1LimitCutScenario(),
        new TeaP3WormholeScenario(),
        new UwuP3TitanGaolsScenario(),
        new UltimatePredationScenario(),
        new UltimateAnnihilationScenario(),
        new UltimateSuppressionScenario(),
        new UcobTwintaniaScenario(),
        new UcobHeavensfallScenario(),
        new UcobNaelLinesScenario(),
        new UcobNaelDivebombsScenario(),
        new UcobSeventhUmbralEraScenario(),
        new UcobQuickmarchScenario(),
        new UcobBlackfireScenario(),
        new UcobFellruinScenario(),
        new UcobHeavensfallTrioScenario(),
        new UcobTenstrikeScenario(),
        new UcobGrandOctetScenario(),
        new UcobAddsScenario(),
        new UcobGoldenBahamutScenario(),
        new UcobExaflaresScenario(),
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
