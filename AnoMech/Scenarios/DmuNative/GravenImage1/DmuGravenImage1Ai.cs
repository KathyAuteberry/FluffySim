using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Learn;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using static AnoMech.Core.Game.Party.PartyRole;

namespace AnoMech.Scenarios.DmuNative.GravenImage1;
public class DmuGravenImage1Ai : IScenarioAi<DmuGravenImage1State>, ILearnTexts
{
    public virtual string Name => "Mana – Yan Flash";
    public virtual string Group => "Mana";

    private static readonly Vector2 PulseWaveStatue = new(0f, -44f);
    private const float PulseWaveDistance = 13f;
    private const float ArenaReach = 18f;

    private DmuGravenImage1State state = null!;
    private SimWorld world = null!;

    public void Run(DmuGravenImage1State stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world, BotReaction.Read);
        ai.Move(0.2f, PullPositions, deadline: 14.7f);
        ai.UseAction(11.84f, OffTank, Enmity.ProvokeActionId, () => state.Objects.Kefka);
        ai.Move(19.0f, OffTankTakesNorth, deadline: 29.9f);
        ai.Move(30.0f, BeforeMysteryMagic, deadline: 32.45f);
        ai.Move(32.4f, MysteryMagicApproach, arrivalTime: 34.7f, deadline: 34.8f);
        ai.Move(35.5f, MysteryMagicSpots, sprint: true, deadline: 36.9f, previewAt: 32.6f);
        ai.Move(38.6f, WaveCannonLine, arrivalTime: 42.0f, deadline: 42.15f);
        ai.Move(42.5f, SoakYourTower, jitter: 0f, arrivalTime: 45.4f, deadline: 45.5f);
        ai.Move(42.5f, SoakYourTowerBesideAnother, jitter: 0f, arrivalTime: 45.4f, deadline: 45.5f);
        ai.Move(42.5f, ClearTheTowers, arrivalTime: 45.4f, deadline: 45.5f);
        ai.Move(46.2f, TrapStacks, arrivalTime: 49.2f, deadline: 49.4f);
        ai.Move(50.3f, MysteryMagic2Dodge, sprint: true, deadline: 53.1f, reaction: BotReaction.Prepared);
    }

    public IReadOnlyDictionary<string, string> LearnTexts { get; } = new Dictionary<string, string>
    {
        ["PullPositions"] = "Pull: take your opening spot ({where})",
        ["OffTankTakesNorth"] = "Tank swap: off tank takes Kefka north ({where})",
        ["BeforeMysteryMagic"] = "Group up for Mystery Magic: {where}",
        ["MysteryMagicApproach"] = "Set up for the Pulse Wave knockback: {where}",
        ["MysteryMagicSpots"] = "Dodge Blizzard and Fire: {where}",
        ["WaveCannonLine"] = "Line up for Wave Cannon: {where}",
        ["SoakYourTower"] = "Soak your tower, anywhere inside it: {where}",
        ["SoakYourTowerBesideAnother"] = "Soak your tower, clear of the one beside it: {where}",
        ["ClearTheTowers"] = "You were hit by Wave Cannon, stay out of the towers: {where}",
        ["TrapStacks"] = "Stack for Double-trouble Trap: {where}",
        ["MysteryMagic2Dodge"] = "Dodge the second Mystery Magic: {where}",
    };

    public float ReachFor(string label) => label switch
    {
        "MysteryMagic2Dodge" => 1.25f,
        "MysteryMagicSpots" or "WaveCannonLine" or "ClearTheTowers" or "SoakYourTowerBesideAnother" => 0.6f,
        "SoakYourTower" => 3f,
        _ => PlayerGuidance.DefaultReachTolerance,
    };

    private static IAiMove PullPositions() => AiMove.ByRole(
        (MainTank, new(0f, -6.5f)), (OffTank, new(-5f, 0.5f)),
        (RegenHealer, new(-3f, 6f)), (ShieldHealer, new(3f, 6f)),
        (MeleeDpsA, new(-2f, 3f)), (MeleeDpsB, new(2f, 3f)),
        (PhysRangedDps, new(-5f, 8f)), (CasterDps, new(5f, 8f)));

    private static IAiMove OffTankTakesNorth() => AiMove.ByRole((OffTank, new(0f, -6.5f)), (MainTank, new(-6f, -1f)));

    private bool Tethered(PartyRole role) => role.IsDps() == state.DpsTethered;
    private IAiMove BeforeMysteryMagic() => AiMove.ByRole(PerRole.All.Select(role =>
        (role, new Vector2(role.IsDps() ? 4f : -4f, Tethered(role) ? -10f : 0f))).ToArray());
    private Vector2 FinalSpot(PartyRole role) => FinalSpot(role, state.Ice1.RealSouthwestNortheast, state.Fire1.Stacks);

    internal static Vector2 FinalSpot(PartyRole role, bool safeNorthwest, bool stacks)
    {
        if (stacks)
            return role.IsDps()
                ? safeNorthwest ? new(7.5f, 6f) : new(6.5f, -5.5f)
                : safeNorthwest ? new(-4.5f, -5.5f) : new(-4f, 5.5f);
        return (role, safeNorthwest) switch
        {
            (MainTank, true) => new(-2f, -10f), (MainTank, false) => new(-1f, 9.5f),
            (OffTank, true) => new(-7.5f, -1.5f), (OffTank, false) => new(-8f, 1f),
            (RegenHealer, true) => new(-11.5f, -10f), (RegenHealer, false) => new(-10.5f, 11f),
            (ShieldHealer, true) => new(-18.5f, -1.5f), (ShieldHealer, false) => new(-18f, 2.5f),
            (MeleeDpsA, true) => new(2f, 8.5f), (MeleeDpsA, false) => new(1f, -9.5f),
            (MeleeDpsB, true) => new(8.5f, 1.5f), (MeleeDpsB, false) => new(10.5f, -1f),
            (PhysRangedDps, true) => new(11.5f, 11.5f), (PhysRangedDps, false) => new(10f, -10f),
            (CasterDps, true) => new(18.5f, 1.5f), _ => new(18f, -2f),
        };
    }
    private static Vector2 BeforeKnockback(Vector2 final)
    {
        var away = Vector2.Normalize(final - PulseWaveStatue);
        var start = final - away * PulseWaveDistance;
        return start.Length() > ArenaReach ? Vector2.Normalize(start) * ArenaReach : start;
    }

    private IAiMove MysteryMagicApproach() => AiMove.ByRole(PerRole.All.Select(role =>
        (role, Tethered(role) ? BeforeKnockback(FinalSpot(role)) : FinalSpot(role))).ToArray());

    private IAiMove MysteryMagicSpots() => AiMove.ByRole(PerRole.All.Select(role => (role, FinalSpot(role))).ToArray());

    internal static readonly (PartyRole Role, float X)[] Line =
    [
        (ShieldHealer, -19.5f), (RegenHealer, -14f), (OffTank, -9f), (MainTank, -4f),
        (MeleeDpsA, 3.5f), (MeleeDpsB, 8.5f), (PhysRangedDps, 13.5f), (CasterDps, 18.5f),
    ];

    private static IAiMove WaveCannonLine() => AiMove.ByRole(Line.Select(l => (l.Role, new Vector2(l.X, 0f))).ToArray());
    private const float LoneTowerGap = 7f;

    private IAiMove SoakYourTower() => TowerSoak(beside: false);
    private IAiMove SoakYourTowerBesideAnother() => TowerSoak(beside: true);

    private IAiMove TowerSoak(bool beside)
    {
        var soaks = Soakers().ToList();
        return AiMove.ByRole(soaks.Where(s => soaks.Any(o => o.X != s.X && MathF.Abs(o.X - s.X) < LoneTowerGap) == beside)
            .Select(s => (s.Role, new Vector2(s.X, 0f))).ToArray());
    }

    private IAiMove ClearTheTowers() => AiMove.ByRole(Line.Where(l => state.WaveCannonTargets.Contains(l.Role)).Select(l => (l.Role, new Vector2(l.X, 6f))).ToArray());

    private IEnumerable<(PartyRole Role, float X)> Soakers()
    {
        foreach (var dps in new[] { false, true })
        {
            var side = Line.Where(l => l.Role.IsDps() == dps).OrderBy(l => l.X).ToList();
            var free = side.Where(l => !state.WaveCannonTargets.Contains(l.Role));
            var towers = side.Where(l => state.WaveCannonTargets.Contains(l.Role));
            foreach (var (soaker, tower) in free.Zip(towers)) yield return (soaker.Role, tower.X);
        }
    }

    private IAiMove TrapStacks() => AiMove.ByRole(PerRole.All.Select(role =>
    {
        var east = role.IsDps() ? 1f : -1f;
        var holder = role == state.TrapSupport || role == state.TrapDps;
        return (role, new Vector2(east * (holder ? 7.5f : 5f), 0f));
    }).ToArray());

    private IAiMove MysteryMagic2Dodge()
    {
        bool Safe(Vector2 p) => DmuMysteryMagic.SafeFromIce(p, state.Ice2) && DmuMysteryMagic.SafeFromThunder(p, state.Thunder2, margin: 1.5f)
                                && Math.Abs(p.X) > 1.5f && Math.Abs(p.Y) > 1.5f;
        return AiMove.ByRole(PerRole.All.Select(role =>
        {
            var at = world.Party.Get(role) is { } m ? new Vector2(m.Position.X, m.Position.Z) : Vector2.Zero;
            return (role, DmuMysteryMagic.NearestSafe(at, Safe));
        }).ToArray());
    }
}
