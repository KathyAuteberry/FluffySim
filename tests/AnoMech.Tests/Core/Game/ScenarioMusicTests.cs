using AnoMech.Core.Native.Interfaces;
using AnoMech.Scenarios;
using AnoMech.Scenarios.DsrNative;
using AnoMech.Scenarios.DsrNative.Strength1;
using AnoMech.Scenarios.DsrNative.Strength2;
using AnoMech.Scenarios.FruNative.LightRampant;
using AnoMech.Scenarios.FruNative.UltimateRelativity;
using AnoMech.Core.SimObjects;
using AnoMech.Core.Game.Ai;

namespace AnoMech.Tests;

public class ScenarioMusicTests
{
    [TestCase(typeof(AnoMech.Scenarios.FruNative.FallOfFaith.FruFallOfFaithScenario), (ushort)20134, 0f)]
    [TestCase(typeof(FruLightRampantScenario), (ushort)20135, 124.82f)]
    [TestCase(typeof(FruUltimateRelativityScenario), (ushort)20105, 32.85f)]
    [TestCase(typeof(DsrStrength1Scenario), (ushort)921, 0f)]
    [TestCase(typeof(DsrStrength2Scenario), (ushort)921, 0f)]
    public void PlayableScenarioStartsPhaseMusicAndCompletionReleasesIt(Type scenario, ushort track, float secondsIn)
    {
        var music = new FakeBgm();
        var releasedAtEnd = false;
        var run = ScenarioRun.Execute(scenario, 0, 42, new()
        {
            ConfigureNative = _ => Natives.Bgm = music,
            Probe = p =>
            {
                if (p.Game.HasScenarioSucceeded) releasedAtEnd = music.CurrentTrack == 0;
            },
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(music.Plays, Is.EqualTo(new[] { (track, secondsIn) }));
        Assert.That(music.CurrentTrack, Is.Zero);
        Assert.That(music.Releases, Is.EqualTo(1));
        Assert.That(releasedAtEnd, Is.True);
    }

    [Test]
    public void PauseHoldsTheMusicAndResumeCarriesOn()
    {
        var music = new FakeBgm();
        (int Pauses, int Resumes)? whilePaused = null;
        var run = ScenarioRun.Execute(typeof(DsrStrength1Scenario), 0, 42, new()
        {
            ConfigureNative = _ => Natives.Bgm = music,
            Probe = p =>
            {
                if (!p.Crossed(10f)) return;
                p.Game.Paused = true;
                whilePaused = (music.Pauses, music.Resumes);
                p.Game.Paused = false;
            },
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(whilePaused, Is.EqualTo((1, 0)));
        Assert.That(music.Resumes, Is.EqualTo(1));
    }

    [Test]
    public void DisabledOptionDoesNotStartMusic()
    {
        var music = new FakeBgm();
        var run = ScenarioRun.Execute(typeof(DsrStrength2Scenario), 0, 42, new()
        {
            ConfigureNative = _ => Natives.Bgm = music,
            ScenarioFactory = () => { Plugin.Config.SuppressBgm = true; return new DsrStrength2Scenario(); },
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(music.Plays, Is.Empty);
        Assert.That(music.Releases, Is.Zero);
    }

    [Test]
    public void MidMechanicCancellationAndDisposalReleaseMusic()
    {
        foreach (var cancel in new[] { false, true })
        {
            var music = new FakeBgm();
            ScenarioRun.Execute(typeof(DsrStrength2Scenario), 0, 42, new()
            {
                ConfigureNative = _ => Natives.Bgm = music,
                StopAt = 5f,
                Probe = p => { if (cancel && p.Crossed(4f)) p.Game.Reset(); },
                WriteArtifactsOnFailure = false,
            });
            Assert.That(music.Plays, Has.Count.EqualTo(1));
            Assert.That(music.Releases, Is.EqualTo(1));
            Assert.That(music.CurrentTrack, Is.Zero);
        }
    }

    [Test]
    public void FailedInitializationReleasesPreviousOverride()
    {
        var music = new FakeBgm();
        ScenarioRun.Execute(typeof(FailingScenario), 0, 42, new()
        {
            ConfigureNative = _ => { Natives.Bgm = music; music.Play(230); },
            ScenarioFactory = () => new FailingScenario(),
            WriteArtifactsOnFailure = false,
        });
        Assert.That(music.Releases, Is.EqualTo(1));
        Assert.That(music.CurrentTrack, Is.Zero);
        Assert.That(music.Plays, Has.Count.EqualTo(1));
    }

    private sealed class FailingScenario : IScenario
    {
        public string Name => "Failed initialization";
        public IPhase Phase => DsrZone.P2;
        public IReadOnlyList<IScenarioAi> AiStrats => [];
        public void Run(SimWorld world, int? selectedAi) => throw new InvalidOperationException("Initialization failed");
    }

    [TestCase(typeof(AnoMech.Scenarios.UcobNative.Heavensfall.UcobHeavensfallScenario), (ushort)173, 0f, (ushort)199)]
    [TestCase(typeof(AnoMech.Scenarios.UcobNative.SeventhUmbralEra.UcobSeventhUmbralEraScenario), (ushort)199, 128.3f, (ushort)238)]
    [TestCase(typeof(AnoMech.Scenarios.UcobNative.GoldenBahamut.UcobGoldenBahamutScenario), (ushort)517, 22f, (ushort)499)]
    [TestCase(typeof(AnoMech.Scenarios.UcobNative.Adds.UcobAddsScenario), (ushort)238, 354f, null)]
    public void UcobMusicStartsWhereTheFightHasReachedAndSwitchesWithIt(Type scenario, ushort track, float secondsIn, ushort? next)
    {
        var music = new FakeBgm();
        ushort playing = 0;
        var run = ScenarioRun.Execute(scenario, 0, 42, new()
        {
            ConfigureNative = _ => Natives.Bgm = music,
            Probe = p => { if (p.Crossed(14f)) playing = music.CurrentTrack; },
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(music.Plays[0], Is.EqualTo((track, secondsIn)));
        Assert.That(playing, Is.EqualTo(next ?? track));
    }

    [TestCase(typeof(AnoMech.Scenarios.DsrNative.Nidhogg.DsrNidhoggScenario), (ushort)1, 0f, new[] { 3f, 4f }, new ushort[] { 1, 922 })]
    [TestCase(typeof(AnoMech.Scenarios.DsrNative.WrathOfTheHeavens.DsrWrathOfTheHeavensScenario), (ushort)1, 0f, new[] { 3f, 4f }, new ushort[] { 1, 925 })]
    [TestCase(typeof(AnoMech.Scenarios.DsrNative.DoubleDragons.DsrDoubleDragonsScenario), (ushort)1, 0f, new[] { 3f, 4f }, new ushort[] { 1, 926 })]
    [TestCase(typeof(AnoMech.Scenarios.DsrNative.DoubleDragons.DsrCauterizeScenario), (ushort)926, 95.92f, new[] { 4f }, new ushort[] { 926 })]
    [TestCase(typeof(AnoMech.Scenarios.DsrNative.Eyes.DsrEyesScenario), (ushort)1, 0f, new[] { 5.8f, 7f, 93f, 112f }, new ushort[] { 1, 923, 1, 924 })]
    [TestCase(typeof(AnoMech.Scenarios.DsrNative.DragonKing.DsrDragonKingScenario), (ushort)926, 208.4f, new[] { 1f, 3f, 14f, 16f }, new ushort[] { 926, 1, 1, 907 })]
    [TestCase(typeof(AnoMech.Scenarios.TopNative.Transition.TopTransitionScenario), (ushort)963, 147.3f, new[] { 10f, 12f }, new ushort[] { 963, 950 })]
    [TestCase(typeof(AnoMech.Scenarios.TopNative.BlueScreen.TopBlueScreenScenario), (ushort)950, 176.7f, new[] { 56f, 56.99f }, new ushort[] { 950, 1 })]
    [TestCase(typeof(AnoMech.Scenarios.UwuNative.InfernalNails.UwuInfernalNailsScenario), (ushort)544, 0f, new[] { 8f, 9f }, new ushort[] { 544, 545 })]
    [TestCase(typeof(AnoMech.Scenarios.TopNative.Delta.TopDeltaScenario), (ushort)964, 17.74f, new[] { 5f }, new ushort[] { 964 })]
    [TestCase(typeof(AnoMech.Scenarios.UwuNative.Predation.UwuPredationScenario), (ushort)547, 67.97f, new[] { 5f }, new ushort[] { 547 })]
    [TestCase(typeof(AnoMech.Scenarios.DmuNative.BlackHole.DmuBlackHoleScenario), (ushort)20293, 163.35f, new[] { 5f }, new ushort[] { 20293 })]
    [TestCase(typeof(AnoMech.Scenarios.DmuNative.KefkaSays.DmuKefkaSaysScenario), (ushort)20293, 343.95f, new[] { 5f }, new ushort[] { 20293 })]
    [TestCase(typeof(AnoMech.Scenarios.FruNative.CrystallizeTime.FruCrystallizeTimeScenario), (ushort)20137, 80.77f, new[] { 5f }, new ushort[] { 20137 })]
    public void NativeMusicFollowsTheFightsOwn(Type scenario, ushort track, float secondsIn, float[] at, ushort[] playing)
    {
        var music = new FakeBgm();
        var heard = new ushort[at.Length];
        var run = ScenarioRun.Execute(scenario, 0, 42, new()
        {
            ConfigureNative = _ => Natives.Bgm = music,
            Probe = p => { for (var i = 0; i < at.Length; i++) if (p.Crossed(at[i])) heard[i] = music.CurrentTrack; },
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(music.Plays, Is.EqualTo(new[] { (track, secondsIn) }));
        Assert.That(heard, Is.EqualTo(playing));
    }

    // A part of P7 that starts past the opening has the phase's own track from where the fight has reached.
    [Test]
    public void APracticedEdgeStartsDragonsongPartWay()
    {
        IScenario edge = new AnoMech.Scenarios.DsrNative.DragonKing.DsrDragonKingScenario(AnoMech.Scenarios.DsrNative.DragonKing.DsrP7Practice.AkhMornsEdge);
        Assert.That(PhaseMusic.TrackFor(edge), Is.EqualTo(907));
        Assert.That(edge.BgmSecondsAtStart, Is.EqualTo(21.9f).Within(0.01f));
    }
}
