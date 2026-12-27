using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios;
using AnoMech.Scenarios.AloaloNative;
using AnoMech.Scenarios.AloaloNative.KetudukeFlukeGale;

namespace AnoMech.Tests;

public class KetudukeFlukeGaleTests
{
    private const float GalesStart = 51.05f;
    private const float LinesLand = 57.0f;

    private static KetudukeFlukeGaleState State(int layout, bool turn, bool spreadFirst) =>
        new(new Rng(1), new KetudukeFlukeGaleStateOverrides { Layout = layout, TurnLayout = turn, SpreadFirst = spreadFirst });

    // The first retail run: crystals spawned here and fired from these tiles after the gales.
    [Test]
    public void TheGalesCarryTheRetailCrystalsToWhereRetailFiredThem()
    {
        var state = State(0, false, true);
        Assert.That(state.FinalCrystals.Select(c => (c.Tile, c.FiresAlongRow)), Is.EquivalentTo(new[]
        {
            (new Vector2(5f, 15f), false), (new Vector2(-5f, -15f), true),
            (new Vector2(5f, 5f), true), (new Vector2(-5f, -5f), false),
        }));
        Assert.That(state.SafeTiles, Is.EquivalentTo(new[] { new Vector2(-15f, -5f), new Vector2(-15f, 15f), new Vector2(15f, -5f), new Vector2(15f, 15f) }));
    }

    [Test]
    public void EveryLayoutLeavesFourSafeTiles(
        [Values(0, 1, 2)] int layout, [Values(false, true)] bool turn)
    {
        Assert.That(State(layout, turn, true).SafeTiles, Has.Count.EqualTo(4));
    }

    [Test]
    public void TheBotsClearEveryRoll([Values(0, 1, 2)] int layout, [Values(false, true)] bool turn, [Values(false, true)] bool spreadFirst)
    {
        var run = ScenarioRun.Execute(typeof(KetudukeFlukeGaleScenario), 0, 7, new()
        {
            Overrides = o =>
            {
                var overrides = (KetudukeFlukeGaleStateOverrides)o;
                overrides.Layout = layout;
                overrides.TurnLayout = turn;
                overrides.SpreadFirst = spreadFirst;
            },
        });
        Assert.That(run.Passed, run.ToString);
    }

    [Test]
    public void TheGalesCarryTheBubbledPlayersTwentyYalms([Values(1, 2, 3)] int seed)
    {
        KetudukeFlukeGaleScenario? scenario = null;
        var before = new Dictionary<PartyRole, Vector3>();
        var after = new Dictionary<PartyRole, Vector3>();
        var run = ScenarioRun.Execute(typeof(KetudukeFlukeGaleScenario), 0, seed, new()
        {
            ScenarioFactory = () => scenario = new KetudukeFlukeGaleScenario(),
            Probe = p =>
            {
                if (p.Crossed(GalesStart)) foreach (var role in scenario!.LastState!.Bubbles) before[role] = p.Member(role)!.Position;
                if (p.Crossed(LinesLand - 0.5f)) foreach (var role in scenario!.LastState!.Bubbles) after[role] = p.Member(role)!.Position;
            },
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Passed, run.ToString);
        foreach (var role in before.Keys)
            Assert.That(Vector3.Distance(before[role], after[role]), Is.GreaterThanOrEqualTo(Gale.Push - 0.5f), role.ToString);
    }

    // Safe against the crystals where they spawned, in a line once the gales have moved them.
    [Test]
    public void StandingStillOnASpawnSafeTileDiesToTheMovedCrystals()
    {
        var run = ScenarioRun.Execute(typeof(KetudukeFlukeGaleScenario), 0, 7, new()
        {
            PlayerRole = PartyRole.MainTank,
            Overrides = o =>
            {
                var overrides = (KetudukeFlukeGaleStateOverrides)o;
                overrides.Layout = 0;
                overrides.TurnLayout = false;
                overrides.SpreadFirst = false;
                overrides.NorthBubble = PartyRole.PhysRangedDps;
            },
            Takeovers = [new Takeover(30f, new Vector2(-5f, -5f))],
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Deaths.Any(d => d.Role == PartyRole.MainTank && d.ActionId == AloaloConstants.ActionId.SaturateRect), run.ToString);
    }

    // The two layouts whose lying crystals sit in the first-gale quadrants: each bubble starts in its own
    // half's quadrant, and in stacks lands on the other pair's fetter.
    [Test]
    public void BubblesStartInTheirOwnFirstGaleQuadrant([Values(0, 1)] int layout, [Values(false, true)] bool turn, [Values(false, true)] bool spreadFirst)
    {
        KetudukeFlukeGaleScenario? scenario = null;
        var tiles = new Dictionary<PartyRole, Vector2>();
        var run = ScenarioRun.Execute(typeof(KetudukeFlukeGaleScenario), 0, 7, new()
        {
            ScenarioFactory = () => scenario = new KetudukeFlukeGaleScenario(),
            Overrides = o =>
            {
                var overrides = (KetudukeFlukeGaleStateOverrides)o;
                overrides.Layout = layout;
                overrides.TurnLayout = turn;
                overrides.SpreadFirst = spreadFirst;
            },
            Probe = p =>
            {
                if (!p.Crossed(48f)) return;
                foreach (var role in KetudukeFlukeGaleState.NorthPair.Concat(KetudukeFlukeGaleState.SouthPair))
                {
                    var at = p.Member(role)!.Position;
                    tiles[role] = new Vector2(MathF.Floor(at.X / 10f) * 10f + 5f, MathF.Floor(at.Z / 10f) * 10f + 5f);
                }
            },
            WriteArtifactsOnFailure = false,
        });
        Assert.That(run.Passed, run.ToString);
        var state = scenario!.LastState!;
        var (north, south) = (tiles[state.Bubbles[0]], tiles[state.Bubbles[1]]);
        Assert.That(north.X < 0f && north.Y < 0f, $"north bubble at {north}");
        Assert.That(south.X > 0f && south.Y > 0f, $"south bubble at {south}");
        if (spreadFirst) return;
        Assert.That(KetudukeArena.AfterGales(north), Is.EqualTo(tiles[state.Fetters.Single(KetudukeFlukeGaleState.SouthPair.Contains)]));
        Assert.That(KetudukeArena.AfterGales(south), Is.EqualTo(tiles[state.Fetters.Single(KetudukeFlukeGaleState.NorthPair.Contains)]));
    }

    [Test]
    public void TheDebuffsLiftAndBindAtEveryFrameRate([Values(30, 45, 60, 75, 90, 120, 144, 240)] int framesPerSecond)
    {
        KetudukeFlukeGaleScenario? scenario = null;
        var held = false;
        ScenarioRun.Execute(typeof(KetudukeFlukeGaleScenario), 0, 1, new()
        {
            FrameSeconds = 1f / framesPerSecond,
            GodMode = true,
            ScenarioFactory = () => scenario = new KetudukeFlukeGaleScenario(),
            Probe = p =>
            {
                if (!p.Crossed(51.3f)) return;
                held = true;
                foreach (var role in scenario!.LastState!.Bubbles)
                    Assert.That(p.Member(role)!.HasStatus(AloaloConstants.StatusId.BubbleNet), $"{role} is not lifted");
                foreach (var role in scenario.LastState.Fetters)
                    Assert.That(p.Member(role)!.HasStatus(AloaloConstants.StatusId.Bind), $"{role} is not bound");
            },
            StopAt = 51.3f + 0.5f,
            WriteArtifactsOnFailure = false,
        });
        Assert.That(held, "The run ended before the debuffs ran out");
    }
}
