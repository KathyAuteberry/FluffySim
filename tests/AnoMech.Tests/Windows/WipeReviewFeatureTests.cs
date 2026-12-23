using System.Reflection;
using AnoMech.Postmortem.Stats;
using AnoMech.Windows;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Newtonsoft.Json;

namespace AnoMech.Tests.Windows;

public class WipeReviewFeatureTests
{
    [Test]
    public void WhileLockedNothingExistsAndNoCommandIsItsOwn()
    {
        var before = Plugin.Config;
        DalamudServices.Install(nameof(Plugin.Config), new Configuration());
        try
        {
            var windows = new WindowSystem("locked");
            using var feature = new WipeReviewFeature(windows, () => { });
            foreach (var command in new[] { "stats", "stats Alex Example@Tonberry", "unlock", "unlock kupo", "unlock  stats", "", "wipe", "wipe C:/some.log", "WIPE" })
                Assert.That(feature.Handles(command), Is.False, command);
            Assert.That(windows.Windows, Is.Empty);
            Assert.That(Plugin.Config.WipeReviewUnlocked, Is.False);
        }
        finally { DalamudServices.Install(nameof(Plugin.Config), before); }
    }

    [Test]
    public void TheCodeStartsEverythingAtOnceAndLockingStopsItAll()
    {
        using var client = new ListeningClient();
        var windows = new WindowSystem("gate");
        using var feature = new WipeReviewFeature(windows, () => { });
        Assert.That(client.Listeners, Is.Empty);
        Assert.That(client.Files, Is.Empty);

        Assert.That(feature.Handles("unlock made-up", _ => true), Is.True);
        Assert.That(Plugin.Config.WipeReviewUnlocked, Is.True);
        Assert.That(feature.Service, Is.Not.Null);
        Assert.That(windows.Windows.Select(w => w.GetType()), Is.EquivalentTo(new[] { typeof(PostmortemWindow), typeof(RaidRecordWindow), typeof(PartyFinderRecordWindow) }));
        Assert.That(client.Listeners, Does.Contain("IFramework.Update").And.Contain("IDutyState.DutyWiped"));
        Assert.That(client.Links, Is.Not.Empty);
        Assert.That(feature.Handles("wipe"), Is.True);
        Assert.That(feature.Handles("stats"), Is.True);

        feature.Lock();
        client.RunTicks();
        Assert.That(Plugin.Config.WipeReviewUnlocked, Is.False);
        Assert.That(feature.Service, Is.Null);
        Assert.That(windows.Windows, Is.Empty);
        Assert.That(client.Listeners, Is.Empty);
        Assert.That(client.Links, Is.Empty);
        Assert.That(feature.Handles("wipe"), Is.False);
        Assert.That(feature.Handles("stats"), Is.False);

        Assert.That(feature.Handles("unlock made-up", _ => true), Is.True);
        Assert.That(feature.Service, Is.Not.Null);
    }

    [Test]
    public void AnInstallationUnlockedBeforeTheReviewWasLockedStaysUnlockedWithItsSettings()
    {
        using var client = new ListeningClient();
        var saved = JsonConvert.DeserializeObject<Configuration>("""{"RaidRecordUnlocked":true,"PostmortemEcho":false,"PostmortemLogFolder":"C:/logs"}""")!;
        DalamudServices.Install(nameof(Plugin.Config), saved);
        var windows = new WindowSystem("before");
        using var feature = new WipeReviewFeature(windows, () => { });
        Assert.That(feature.Service, Is.Not.Null);
        Assert.That(windows.Windows, Has.Count.EqualTo(3));
        Assert.That((saved.PostmortemEcho, saved.PostmortemLogFolder), Is.EqualTo((false, "C:/logs")));
        Assert.That(JsonConvert.SerializeObject(saved), Does.Contain("\"RaidRecordUnlocked\":true"));
    }

    [Test]
    public void ADashedCodeIsCheckedWhole()
    {
        const string code = "abcde-fghij-klmno-pqrst-uvwxy";
        Assert.That(code, Has.Length.EqualTo(29));
        var before = Plugin.Config;
        DalamudServices.Install(nameof(Plugin.Config), new Configuration());
        try
        {
            var typed = new List<string>();
            using var feature = new WipeReviewFeature(new WindowSystem("dashed"), () => { });
            feature.Handles($"unlock {code}", t => { typed.Add(t); return false; });
            Assert.That(typed, Is.EqualTo(new[] { code }));
            Assert.That(UnlockCode.Matches(typed[0], UnlockCode.HashOf(code)), Is.True);
        }
        finally { DalamudServices.Install(nameof(Plugin.Config), before); }
    }

    [Test]
    public void ASavedConfigurationSaysNothingUntilUnlocked()
    {
        Assert.That(JsonConvert.SerializeObject(new Configuration()), Does.Not.Contain("RaidRecord").And.Not.Contain("Postmortem").And.Not.Contain("WipeReview"));

        var changed = JsonConvert.DeserializeObject<Configuration>(JsonConvert.SerializeObject(new Configuration { WipeReviewUnlocked = true, RaidRecordEnabled = false }))!;
        Assert.That((changed.WipeReviewUnlocked, changed.RaidRecordEnabled, changed.RaidRecordInPartyFinder), Is.EqualTo((true, false, true)));
    }

    [Test]
    public void ACodeIsComparedByItsHashAndForgivesCaseAndSpaces()
    {
        var hash = UnlockCode.HashOf("made-up-for-this-test");
        Assert.That(UnlockCode.Matches(" Made-Up-For-This-Test ", hash), Is.True);
        Assert.That(UnlockCode.Matches("made-up-for-this-tes", hash), Is.False);
        Assert.That(UnlockCode.Matches("made-up-for-this-test"), Is.False);
    }

    // Dalamud's services, noting every event followed and chat link registered, with folders of their own.
    private sealed class ListeningClient : IDisposable
    {
        private static readonly string[] Replaced = [nameof(Plugin.Config), nameof(Plugin.Game), nameof(Plugin.PluginInterface), nameof(Plugin.Framework), nameof(Plugin.ClientState), nameof(Plugin.ChatGui), nameof(Plugin.DutyState)];
        private readonly Dictionary<string, object?> before = Replaced.ToDictionary(n => n, n => Property(n).GetValue(null));
        private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("fluffysim-gate");
        private readonly Queue<Action> ticks = new();

        public List<string> Listeners { get; } = [];
        public HashSet<uint> Links { get; } = [];
        public FileInfo[] Files => folder.GetFiles("*", SearchOption.AllDirectories);

        public ListeningClient()
        {
            FakeGame.Install();
            DalamudServices.Install(nameof(Plugin.Config), new Configuration());
            DalamudServices.Install(nameof(Plugin.Game), new AnoMech.Core.Game.Game());
            Install<IDalamudPluginInterface>(nameof(Plugin.PluginInterface));
            Install<IFramework>(nameof(Plugin.Framework));
            Install<IClientState>(nameof(Plugin.ClientState));
            Install<IChatGui>(nameof(Plugin.ChatGui));
            Install<IDutyState>(nameof(Plugin.DutyState));
        }

        public void RunTicks()
        {
            while (ticks.TryDequeue(out var tick)) tick();
        }

        public void Dispose()
        {
            Plugin.Game.Dispose();
            foreach (var (name, service) in before) Property(name).SetValue(null, service);
            folder.Delete(true);
        }

        private static PropertyInfo Property(string name) => typeof(Plugin).GetProperty(name, BindingFlags.NonPublic | BindingFlags.Static)!;

        private void Install<T>(string property) where T : class
        {
            var service = DispatchProxy.Create<T, Service>();
            ((Service)(object)service).Answer = (method, args) => Answer(typeof(T).Name, method, args);
            DalamudServices.Install(property, service);
        }

        private object? Answer(string service, MethodInfo method, object?[] args)
        {
            if (method.Name.StartsWith("add_")) Listeners.Add($"{service}.{method.Name[4..]}");
            else if (method.Name.StartsWith("remove_")) Listeners.Remove($"{service}.{method.Name[7..]}");
            else if (method.Name == nameof(IChatGui.AddChatLinkHandler)) Links.Add((uint)args[0]!);
            else if (method.Name == nameof(IChatGui.RemoveChatLinkHandler) && args.Length == 0) Links.Clear();
            else if (method.Name == nameof(IFramework.RunOnTick) && args[0] is Action tick) ticks.Enqueue(tick);
            else if (method.Name == "get_ConfigFile") return new FileInfo(Path.Combine(folder.FullName, "FluffySim.json"));
            else if (method.Name == "get_ConfigDirectory") return folder;
            return method.ReturnType is { IsValueType: true } type && type != typeof(void) ? Activator.CreateInstance(type)
                : method.ReturnType == typeof(Task) ? Task.CompletedTask : null;
        }

        public class Service : DispatchProxy
        {
            internal Func<MethodInfo, object?[], object?> Answer = null!;
            protected override object? Invoke(MethodInfo? method, object?[]? args) => Answer(method!, args ?? []);
        }
    }
}
