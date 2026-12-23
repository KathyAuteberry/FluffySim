using System.Globalization;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.FruNative.Apocalypse;

namespace AnoMech.Tests;

public class FruApocalypseLightTests
{
    private const string LightEObj = "2011391";
    private const string PlayBeat = "0x19D";

    private sealed record Beat(float Time, Vector2 At, uint Mask);

    [Test]
    public void TheGamesLightsShowThePattern([Values(0, 1, 2, 3)] int axis, [Values] bool clockwise)
    {
        FakeGame? fake = null;
        var run = ScenarioRun.Execute(typeof(FruApocalypseScenario), 0, 3, new()
        {
            ConfigureNative = f => fake = f,
            Overrides = o => { var x = (FruApocalypseStateOverrides)o; x.Advanced = true; x.InitialAxis = axis; x.Clockwise = clockwise; },
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Passed, run.ToString);

        var beats = Beats(fake!.Timeline);
        var steps = beats.GroupBy(b => b.Time).OrderBy(g => g.Key).ToArray();
        Assert.That(steps.Select(s => s.Key), Is.EqualTo(new[] { 22.1f, 24.11f, 26.12f, 28.12f, 30.13f }).Within(0.05f));
        Assert.That(steps.Select(s => s.Count(b => b.At == Vector2.Zero)), Is.EqualTo(new[] { 2, 2, 0, 0, 0 }));
        Assert.That(steps.Select(s => s.Count(b => b.At != Vector2.Zero)), Is.EqualTo(new[] { 2, 6, 8, 8, 8 }));
        for (var i = 0; i < steps.Length; i++)
        {
            var mask = (clockwise ? 0x10u : 0x40u) << (i == 4 ? 1 : 0);
            Assert.That(steps[i].Where(b => b.At != Vector2.Zero).Select(b => b.Mask), Is.All.EqualTo(mask));
        }

        foreach (var spoke in steps[0].Where(b => b.At != Vector2.Zero))
            Assert.That(MathF.Abs(Vector2.Dot(Vector2.Normalize(spoke.At), Compass(axis))), Is.EqualTo(1f).Within(0.001f));
        var next = Compass(axis + (clockwise ? 1 : -1));
        Assert.That(steps[1].Count(b => b.At != Vector2.Zero && MathF.Abs(Vector2.Dot(Vector2.Normalize(b.At), next)) > 0.999f), Is.EqualTo(2));
        Assert.That(fake.EventObjects.Live, Is.Zero);
    }

    [Test]
    public void LearnModePausesAndSlowDownKeepEveryBeat([Values] bool learn)
    {
        var expected = Beats(Play(new FruApocalypseScenario(), axis: 1, clockwise: true));
        var pausedFrames = 0;
        var changed = Beats(Play(new FruApocalypseScenario(), axis: 1, clockwise: true, learn, probe: p =>
        {
            p.Game.EventTimeScale = p.Time is > 25f and < 29f ? 0.5f : 1f;
            if (p.Time < 23f || pausedFrames > 60) return;
            p.Game.Paused = pausedFrames++ < 60;
        }));
        Assert.That(pausedFrames, Is.EqualTo(61));
        Assert.That(changed.Select(b => (b.At, b.Mask)), Is.EqualTo(expected.Select(b => (b.At, b.Mask))));
        Assert.That(changed.Select(b => b.Time), Is.EqualTo(expected.Select(b => b.Time)).Within(0.05f));
    }

    [Test]
    public void ARestartMidLightsShowsOnlyTheNewPattern()
    {
        var scenario = new FruApocalypseScenario();
        Play(scenario, axis: 0, clockwise: true, stopAt: 27f);
        var restarted = Beats(Play(scenario, axis: 1, clockwise: false));
        Assert.That(restarted, Is.EqualTo(Beats(Play(new FruApocalypseScenario(), axis: 1, clockwise: false))));
    }

    private static SimTimeline Play(FruApocalypseScenario scenario, int axis, bool clockwise, bool learn = false, float? stopAt = null,
        Action<ScenarioProbe>? probe = null)
    {
        FakeGame? fake = null;
        var run = ScenarioRun.Execute(typeof(FruApocalypseScenario), 0, 3, new()
        {
            ScenarioFactory = () => scenario,
            ConfigureNative = f => fake = f,
            Learn = learn,
            StopAt = stopAt,
            Probe = probe,
            Overrides = o => { var x = (FruApocalypseStateOverrides)o; x.Advanced = true; x.InitialAxis = axis; x.Clockwise = clockwise; },
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(fake!.EventObjects.Live, Is.Zero);
        return fake.Timeline;
    }

    [Test]
    public void PeersSeeTheHostsLights()
    {
        var clients = new Dictionary<string, TestClient>();
        var run = MultiplayerRun.Play(typeof(FruApocalypseScenario), 0, 1, new PlayerSeat(PartyRole.MeleeDpsA, BotControlled: false),
            [new PlayerSeat(PartyRole.MainTank, BotControlled: false), new PlayerSeat(PartyRole.CasterDps, BotControlled: false)],
            immortal: true, configure: client => clients[client.Name] = client);
        Assert.That(run.Failure, Is.Null);
        var host = Shown(clients[run.Host.Name]);
        Assert.That(host, Has.Length.EqualTo(36));
        foreach (var peer in run.Peers) Assert.That(Shown(clients[peer.Name]), Is.EqualTo(host), peer.Name);

        static string[] Shown(TestClient client) => Beats(client.Fake.Timeline)
            .Select(b => string.Create(CultureInfo.InvariantCulture, $"{b.At.X:F1},{b.At.Y:F1} {b.Mask:X}")).ToArray();
    }

    private static Vector2 Compass(int eighth) => new(MathF.Sin(eighth * MathF.PI / 4), -MathF.Cos(eighth * MathF.PI / 4));

    private static List<Beat> Beats(SimTimeline timeline)
    {
        var at = new Dictionary<string, Vector2>();
        var beats = new List<Beat>();
        foreach (var row in timeline.Rows)
            if (row["kind"] == "eobj_spawn" && row["id"] == LightEObj) at[row["actor"]] = new(Number(row["x"]), Number(row["z"]));
            else if (row["kind"] == "ac" && row["id"] == PlayBeat && at.TryGetValue(row["actor"], out var position))
                beats.Add(new(Number(row["t"]), position, Mask(row["p"])));
        var center = at.Values.Aggregate(Vector2.Zero, (sum, p) => sum + p) / at.Count;
        return beats.Select(b => b with { At = Vector2.Distance(b.At, center) < 1f ? Vector2.Zero : b.At - center }).ToList();
    }

    private static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);
    private static uint Mask(string parameters) => Convert.ToUInt32(parameters.Split(',')[1], 16);
}
