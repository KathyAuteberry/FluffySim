using System.Linq;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.FruNative.Apocalypse;

namespace AnoMech.Tests;

public class FruApocalypseLearnTests
{
    private static (ScenarioRun Run, PlayerGuidance? Guidance) Learn(int strat, int seed, PartyRole? seat = null, Takeover[]? takeovers = null)
    {
        PlayerGuidance? guidance = null;
        var run = ScenarioRun.Execute(typeof(FruApocalypseScenario), strat, seed, new()
        {
            Learn = true,
            PlayerRole = seat,
            Takeovers = takeovers ?? [],
            WriteArtifactsOnFailure = false,
            Probe = p => guidance ??= p.World.Guidance,
        });
        return (run, guidance);
    }

    private static string Describe(PlayerGuidance guidance)
        => string.Join("\n", guidance.Steps.Select(s => $"{s.Label} {s.Kind} issued {s.IssuedAt:F2} due {s.Deadline:F2} -> {s.Grade} at {s.GradedAt:F2} spot {s.Spot}"));

    [TestCaseSource(nameof(StratsSeatsAndSeeds))]
    public void AStudentWhoFollowsEveryInstructionIsOnTimeEverywhere(int strat, PartyRole seat, int seed)
    {
        var (run, guidance) = Learn(strat, seed, seat);

        Assert.That(run.Passed, run.ToString);
        Assert.That(guidance!.Cleared, Is.True);
        Assert.That(guidance.Steps.Count(s => s.Grade == StepGrade.OnTime), Is.GreaterThanOrEqualTo(6), Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Grade is not (StepGrade.OnTime or StepGrade.Skipped)), Is.Empty, Describe(guidance));
        Assert.That(guidance.Steps.Where(s => s.Deadline is null), Is.Empty, Describe(guidance));
    }

    [TestCase(0, PartyRole.MeleeDpsA, new[] { 12.8f })]
    [TestCase(1, PartyRole.MeleeDpsA, new[] { 12.8f })]
    [TestCase(0, PartyRole.OffTank, new[] { 12.8f })]
    [TestCase(1, PartyRole.OffTank, new[] { 12.8f })]
    public void OnlyTheDarkWaterDebuffsPauseTheRun(int strat, PartyRole seat, float[] expected)
    {
        var pauses = new System.Collections.Generic.List<float>();
        LearnSheet? sheet = null;
        var run = ScenarioRun.Execute(typeof(FruApocalypseScenario), strat, 4, new()
        {
            Learn = true,
            PlayerRole = seat,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                sheet ??= p.Game.ActiveScenario?.LearnSheet;
                if (p.Game.LearnAssist is not { AutoPaused: true } assist || pauses.Contains(p.Time)) return;
                pauses.Add(p.Time);
                Assert.That(assist.PausedForRows.Any(r => r.Cells[0] == "Dark Eruption"), Is.False);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(sheet!.Rows.Any(r => r.Cells[0] == "Dark Eruption"), Is.True);
        Assert.That(pauses, Is.EqualTo(expected.Select(t => t + LearnAssist.PauseDelay)).Within(0.05f));
    }

    private const string Bait = "TankBaitsDarkestDance", Turn = "BaitTankTurnsToTheBaitSideInsideTheStack", Sprint = "SprintForTheBait", Tuck = "TuckBehindTheBossForTheKnockback";
    private const byte Paladin = 19, Warrior = 21, DarkKnight = 32, Gunbreaker = 37;

    [Test]
    public void TheBaiterIsToldToSprintAndWhereToGoInEveryRotation([Values(0, 1)] int strat, [Values(0, 1, 2, 3)] int axis, [Values] bool clockwise,
        [Values(0, 37)] int water)
    {
        const float sprintSpeed = 7.8f;
        float? previewed = null, ordered = null, sprintShown = null, backShown = null;
        float? turned = null, invulnShown = null;
        System.Numerics.Vector3? shownAt = null, orderedAt = null, stood = null;
        var run = ScenarioRun.Execute(typeof(FruApocalypseScenario), strat, 5, new()
        {
            Learn = true,
            PlayerRole = PartyRole.OffTank,
            WriteArtifactsOnFailure = false,
            Overrides = o => { var x = (FruApocalypseStateOverrides)o; x.Advanced = true; x.InitialAxis = axis; x.Clockwise = clockwise; x.WaterPermutation = water; },
            Probe = p =>
            {
                if (p.World.Guidance is not { } guidance) return;
                if (guidance.Upcoming.FirstOrDefault(s => s.Label == Bait) is { } plan) { previewed ??= p.Time; shownAt ??= plan.Spot; }
                if (guidance.OpenActions.Any(s => s.Label == Sprint)) sprintShown ??= p.Time;
                if (guidance.CurrentMove is { Label: Turn }) turned ??= p.Time;
                if (guidance.OpenActions.Any(s => s.Label == "RemindTheBaiterToInvuln")) invulnShown ??= p.Time;
                if (guidance.CurrentMove is { Label: Bait } step) { ordered ??= p.Time; orderedAt ??= step.Spot; }
                if (guidance.Upcoming.Any(s => s.Label == Tuck)) backShown ??= p.Time;
                if (p.Crossed(41.86f)) stood = p.World.Party.Player!.Position;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(previewed, Is.EqualTo(38.7f).Within(0.05f));
        Assert.That(sprintShown, Is.EqualTo(37f).Within(0.05f));
        Assert.That(turned, Is.EqualTo(38.7f).Within(0.05f));
        Assert.That(invulnShown, Is.EqualTo(39.1f).Within(0.05f));
        Assert.That(ordered, Is.EqualTo(41.87f).Within(0.05f));
        Assert.That(backShown, Is.EqualTo(44.15f).Within(0.05f));
        Assert.That(orderedAt, Is.EqualTo(shownAt));
        Assert.That((shownAt!.Value - stood!.Value).Length(), Is.LessThan((44.1f - ordered!.Value) * sprintSpeed + PlayerGuidance.DefaultReachTolerance));
    }

    [Test]
    public void SprintPressedInTheStackCoversTheWholeRunToTheBait([Values(0, 1)] int strat, [Values(0f, 1f, 2f)] float pressedLate)
    {
        const float runsOut = 41.87f, jump = 44.1f, margin = 2f;
        float? shown = null, pressedAt = null, endsAt = null;
        var run = ScenarioRun.Execute(typeof(FruApocalypseScenario), strat, 5, new()
        {
            Learn = true,
            PlayerRole = PartyRole.OffTank,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                var player = p.World.Party.Player!;
                if (p.World.Guidance!.OpenActions.Any(s => s.Label == Sprint)) shown ??= p.Time;
                if (pressedAt is not null || shown is not { } from || p.Time < from + pressedLate) return;
                pressedAt = p.Time;
                player.RemoveStatus(JobActions.SprintStatus);
                player.UseAction(JobActions.Sprint);
                endsAt = p.Time + player.FindStatus(JobActions.SprintStatus)!.RemainingTime;
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(endsAt - pressedAt, Is.EqualTo(10f).Within(0.05f));
        Assert.That(pressedAt, Is.LessThan(runsOut));
        Assert.That(endsAt, Is.GreaterThan(jump + margin));
    }

    [Test]
    public void ABotBaiterSprintsInTheStackAndKeepsItUntilItIsBack([Values(0, 1)] int strat)
    {
        var sprinting = new System.Collections.Generic.List<float>();
        FruApocalypseScenario scenario = new();
        var run = ScenarioRun.Execute(typeof(FruApocalypseScenario), strat, 5, new()
        {
            PlayerRole = PartyRole.MeleeDpsA,
            ScenarioFactory = () => scenario,
            WriteArtifactsOnFailure = false,
            Probe = p =>
            {
                if (scenario.LastState is { } state && p.Member(state.BaitTank)!.HasStatus(JobActions.SprintStatus)) sprinting.Add(p.Time);
            },
        });
        Assert.That(run.Passed, run.ToString);
        Assert.That(sprinting.Min(), Is.EqualTo(39f).Within(0.05f));
        Assert.That(sprinting.Max(), Is.GreaterThan(46.8f));
    }

    private static readonly byte[] TankJobs = [Paladin, Warrior, DarkKnight, Gunbreaker];

    [Test]
    public void ThePaladinBaitsInEitherSeatAndOtherwiseTheOffTankDoes([Values(0, 1)] int strat,
        [ValueSource(nameof(TankJobs))] byte mainTank, [ValueSource(nameof(TankJobs))] byte offTank,
        [Values(PartyRole.MainTank, PartyRole.OffTank, PartyRole.MeleeDpsA)] PartyRole seat)
    {
        var baiter = mainTank == Paladin ? PartyRole.MainTank : PartyRole.OffTank;
        var baits = seat == baiter;
        var standard = (PartyMemberPreset[])PartyPresets.Standard.Clone();
        PlayerGuidance? guidance = null;
        var scenario = new FruApocalypseScenario();
        var previews = new System.Collections.Generic.HashSet<string>();
        ScenarioRun run;
        try
        {
            PartyPresets.Standard[0] = standard[0] with { ClassJob = mainTank };
            PartyPresets.Standard[1] = standard[1] with { ClassJob = offTank };
            run = ScenarioRun.Execute(typeof(FruApocalypseScenario), strat, 6, new()
            {
                Learn = true,
                PlayerRole = seat,
                ScenarioFactory = () => scenario,
                WriteArtifactsOnFailure = false,
                Probe = p =>
                {
                    guidance ??= p.World.Guidance;
                    foreach (var step in p.World.Guidance?.Upcoming ?? []) previews.Add(step.Label);
                    if (p.Crossed(40f))
                        Assert.That(new[] { PartyRole.MainTank, PartyRole.OffTank }.Select(r => p.Member(r)!.Proxy!.ClassJob), Is.EqualTo(new[] { mainTank, offTank }));
                },
            });
        }
        finally { standard.CopyTo(PartyPresets.Standard, 0); }
        Assert.That(run.Passed, run.ToString);
        Assert.That(scenario.LastState!.BaitTank, Is.EqualTo(baiter));
        Assert.That(scenario.DanceTarget, Is.EqualTo(baiter));
        Assert.That(guidance!.Steps.Count(s => s.Label == Bait), Is.EqualTo(baits ? 1 : 0), Describe(guidance));
        Assert.That(guidance.Steps.Count(s => s.Label == Sprint), Is.EqualTo(baits ? 1 : 0), Describe(guidance));
        Assert.That(guidance.Steps.Count(s => s.Label == Turn && s.Grade == StepGrade.OnTime), Is.EqualTo(baits ? 1 : 0), Describe(guidance));
        Assert.That(previews, Is.EquivalentTo(baits ? new[] { Bait, Tuck } : []));
        Assert.That(guidance.Steps.Where(s => s.Grade is not (StepGrade.OnTime or StepGrade.Skipped)), Is.Empty, Describe(guidance));
    }

    // Neither tank swaps, only the main tank, only the off tank, or both.
    private static readonly (bool MainTank, bool OffTank)[] TankSwaps = [(false, false), (true, false), (false, true), (true, true)];

    [Test]
    public void TheBaitIsBesideTheBaitersOwnGroupInEveryRotationAndSwap([Values(0, 1)] int strat, [Values(0, 1, 2, 3)] int axis,
        [Values] bool clockwise, [Values(0, 1, 2, 3)] int swaps, [Values(PartyRole.MainTank, PartyRole.OffTank)] PartyRole baiter,
        [Values] bool baiterIsPlayer)
    {
        var (mainSwaps, offSwaps) = TankSwaps[swaps];
        var water = System.Array.FindIndex(FruApocalypseState.Distributions, d => FruApocalypseState.Swappers(d) is var s && s[0] == mainSwaps && s[1] == offSwaps);
        Assert.That(water, Is.Not.Negative);
        var scenario = new FruApocalypseScenario();
        System.Numerics.Vector3? preview = null, arrow = null, turn = null;
        var party = new System.Collections.Generic.Dictionary<PartyRole, System.Numerics.Vector3>();
        System.Numerics.Vector3 stackSpot = default;
        System.Numerics.Vector3 stood = default, baited = default, spreadCenter = default, ownStack = default, otherStack = default;
        var standard = (PartyMemberPreset[])PartyPresets.Standard.Clone();
        ScenarioRun run;
        try
        {
            PartyPresets.Standard[0] = standard[0] with { ClassJob = baiter == PartyRole.MainTank ? Paladin : Warrior };
            PartyPresets.Standard[1] = standard[1] with { ClassJob = DarkKnight };
            run = ScenarioRun.Execute(typeof(FruApocalypseScenario), strat, 5, new()
            {
                Learn = baiterIsPlayer,
                PlayerRole = baiterIsPlayer ? baiter : PartyRole.CasterDps,
                ScenarioFactory = () => scenario,
                WriteArtifactsOnFailure = false,
                Overrides = o => { var x = (FruApocalypseStateOverrides)o; x.Advanced = true; x.InitialAxis = axis; x.Clockwise = clockwise; x.WaterPermutation = water; },
                Probe = p =>
                {
                    if (p.World.Guidance is { } guidance)
                    {
                        preview ??= guidance.Upcoming.FirstOrDefault(s => s.Label == Bait)?.Spot;
                        if (guidance.CurrentMove is { Label: Turn } inside) turn ??= inside.Spot;
                        if (guidance.CurrentMove is { Label: Bait } step) arrow ??= step.Spot;
                    }
                    var groups = new ApocalypseManaAssignments(scenario.LastState!);
                    System.Numerics.Vector3 Center(bool own) => Group(r => groups.Group(r) == groups.Group(baiter) == own);
                    System.Numerics.Vector3 Group(System.Func<PartyRole, bool> isIn)
                    {
                        var members = AllSeats.Where(isIn).Select(r => p.Member(r)!.Position).ToArray();
                        return members.Aggregate((a, b) => a + b) / members.Length;
                    }
                    if (p.Crossed(36f)) spreadCenter = Center(true);
                    if (p.Crossed(38.68f)) stackSpot = p.Member(baiter)!.Position;
                    if (p.Crossed(41.84f)) { foreach (var role in AllSeats) party[role] = p.Member(role)!.Position; ownStack = Group(role => groups.Group(role) == groups.Group(baiter) && role != baiter); otherStack = Center(false); stood = p.Member(baiter)!.Position; }
                    if (p.Crossed(44.08f)) baited = p.Member(baiter)!.Position;
                },
            });
        }
        finally { standard.CopyTo(PartyPresets.Standard, 0); }
        Assert.That(run.Passed, run.ToString);
        Assert.That(scenario.DanceTarget, Is.EqualTo(baiter));
        const float waterRadius = 6f, explosionRadius = 9f;
        var state = scenario.LastState!;
        var assigned = new ApocalypseManaAssignments(state);
        Assert.That(DegreesBetween(stood, baited), Is.LessThan(3f));
        foreach (var (role, position) in party)
            if (role != baiter)
                Assert.That((position - stood).Length(), assigned.Group(role) == assigned.Group(baiter) ? Is.LessThan(waterRadius - 1.5f) : Is.GreaterThan(waterRadius + 1.5f));
        Assert.That(ClosestExplosion(stackSpot, stood, state, 2, 3, 4), Is.GreaterThan(explosionRadius + .5f));
        Assert.That(ClosestExplosion(stood, baited, state, 5), Is.GreaterThan(explosionRadius + .5f));
        Assert.That(System.Numerics.Vector3.Dot(spreadCenter, ownStack), Is.Positive);
        Assert.That(System.Numerics.Vector3.Dot(spreadCenter, otherStack), Is.Negative);
        Assert.That(DegreesBetween(baited, ownStack), Is.EqualTo(45f).Within(12f));
        Assert.That((baited - ownStack).Length(), Is.LessThan((baited - otherStack).Length()));
        if (!baiterIsPlayer) return;
        Assert.That(DegreesBetween(preview!.Value, ownStack), Is.EqualTo(45f).Within(8f));
        Assert.That(arrow, Is.EqualTo(preview));
        Assert.That((turn!.Value - stood).Length(), Is.LessThan(.5f));
    }

    private static float ClosestExplosion(System.Numerics.Vector3 from, System.Numerics.Vector3 to, FruApocalypseState state, params int[] waves)
        => Enumerable.Range(0, 101).Select(i => System.Numerics.Vector3.Lerp(from, to, i / 100f))
            .Min(at => waves.SelectMany(state.Wave).Min(center => (at - center).Length()));

    [Test]
    public void ABaiterWhoIsSlowToLeaveIsStillSafeOnTheWayOut([Values(0, 1)] int strat, [Values(0, 1, 2, 3)] int axis, [Values] bool clockwise,
        [Values(4.3f, 8f, 13f)] float caughtAt)
    {
        var scenario = new FruApocalypseScenario();
        var run = ScenarioRun.Execute(typeof(FruApocalypseScenario), strat, 5, new()
        {
            PlayerRole = PartyRole.CasterDps,
            ScenarioFactory = () => scenario,
            WriteArtifactsOnFailure = false,
            Overrides = o => { var x = (FruApocalypseStateOverrides)o; x.Advanced = true; x.InitialAxis = axis; x.Clockwise = clockwise; },
            Probe = p =>
            {
                if (!p.Crossed(43.25f)) return;
                var baiter = p.Member(scenario.LastState!.BaitTank)!;
                baiter.SetPosition(System.Numerics.Vector3.Normalize(baiter.Position) * caughtAt);
            },
        });
        Assert.That(run.Deaths.Where(d => d.ActionId == 40297), Is.Empty, run.ToString);
    }

    private static float DegreesBetween(System.Numerics.Vector3 a, System.Numerics.Vector3 b)
        => System.MathF.Acos(System.Math.Clamp(System.Numerics.Vector3.Dot(a, b) / (a.Length() * b.Length()), -1f, 1f)) * 180f / System.MathF.PI;

    [Test]
    public void AStudentWhoNeverMovesIsGradedAndDoesNotClear()
    {
        var (_, guidance) = Learn(0, seed: 3, PartyRole.MeleeDpsA, [new Takeover(At: 0f, TeleportTo: null)]);
        Assert.That(guidance!.Cleared, Is.False);
        Assert.That(guidance.Steps.Any(s => s.Grade is StepGrade.WrongPlace or StepGrade.Failed), Describe(guidance));
    }

    private static PartyRole[] AllSeats => System.Enum.GetValues<PartyRole>();

    private static System.Collections.Generic.IEnumerable<object[]> StratsSeatsAndSeeds
        => new[] { 0, 1 }.SelectMany(strat => AllSeats.SelectMany(seat =>
            new[] { 1, 2 }.Select(seed => new object[] { strat, seat, seed + 10 * (int)seat + 100 * strat })));
}
