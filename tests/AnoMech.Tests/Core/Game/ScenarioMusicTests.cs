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
}
