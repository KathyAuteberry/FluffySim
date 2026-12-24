using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Scenarios.DmuNative.Forsaken;
using static AnoMech.Scenarios.DmuNative.DmuConstants;

namespace AnoMech.Postmortem.Checks.Dmu;

public enum ForsakenShape { None, Stack, Circle, Cone }

// What Mana asks of a player in one set of towers.
public enum ForsakenJob { StackSoak, ConeSoak, CircleSoak, ConeBait, StackHelp, EndBait }

public sealed record ForsakenTower(Vector2 At, IReadOnlyList<uint> Soakers)
{
    public const float Radius = 4f;
}

// One set of towers with everything that lands around it. Jobs and the spots are empty when the
// party's seats are unknown or it doesn't play Mana.
public sealed record ForsakenWave(int Index, double T, double SpellT, Vector2 North, IReadOnlyList<ForsakenTower> Towers,
    IReadOnlyDictionary<uint, ForsakenShape> Shapes)
{
    public Dictionary<uint, ForsakenJob> Jobs { get; } = [];
    // Two holders of one shape are free to trade towers, so Spots seats them as they stood and BySeat as the strategy says.
    public Dictionary<uint, Vector2> Spots { get; } = [];
    public Dictionary<uint, Vector2> BySeat { get; } = [];

    public bool Soaks(uint member) => Jobs.TryGetValue(member, out var job) && job is ForsakenJob.StackSoak or ForsakenJob.ConeSoak or ForsakenJob.CircleSoak;
    public IEnumerable<uint> Soakers => Towers.SelectMany(t => t.Soakers);

    // The strategy's coordinates have the gap between the two towers at north.
    public Vector2 ToArena(Vector2 local) => local.X * new Vector2(-North.Y, North.X) - local.Y * North;

    // Seen from outside the arena, looking past the towers at its centre.
    public string Side(Vector2 tower) => Vector2.Dot(tower, new(-North.Y, North.X)) > 0 ? "left" : "right";
}

public static class ForsakenWaves
{
    private static readonly ForsakenJob[] OddJobs =
        [ForsakenJob.StackSoak, ForsakenJob.ConeSoak, ForsakenJob.StackSoak, ForsakenJob.CircleSoak, ForsakenJob.ConeBait, ForsakenJob.StackHelp, ForsakenJob.StackHelp, ForsakenJob.StackHelp];
    private static readonly ForsakenJob[] EvenJobs =
        [ForsakenJob.ConeSoak, ForsakenJob.CircleSoak, ForsakenJob.ConeSoak, ForsakenJob.CircleSoak, ForsakenJob.ConeBait, ForsakenJob.EndBait, ForsakenJob.EndBait, ForsakenJob.ConeBait];

    public static ForsakenShape ShapeAt(Pull pull, uint member, double t)
        => pull.Has(member, StatusId.ForsakenStackShape, t) ? ForsakenShape.Stack
            : pull.Has(member, StatusId.ForsakenChariotShape, t) ? ForsakenShape.Circle
            : pull.Has(member, StatusId.ForsakenConeShape, t) ? ForsakenShape.Cone : ForsakenShape.None;

    public static List<ForsakenWave> Read(Pull pull, bool mana = false)
    {
        var waves = new List<ForsakenWave>();
        foreach (var cast in pull.Casts.Where(c => c.Action == ActionId.Forsaken))
        {
            var resolves = pull.Resolves(ActionId.ThePathOfLight, cast.T, cast.T + 110).OrderBy(g => g.First().T).ToList();
            var index = 0;
            while (resolves.Count > 0)
            {
                var t = resolves[0].First().T;
                var set = resolves.TakeWhile(g => g.First().T < t + 3).ToList();
                resolves.RemoveRange(0, set.Count);
                var towers = set.Where(g => g.First().SourceAt != null)
                    .Select(g => new ForsakenTower(g.First().SourceAt!.Value, g.Select(h => h.Target).Where(Pull.IsPlayer).ToList())).ToList();
                if (towers.Count != 2) break;
                var spells = pull.Hits.Where(h => h.T >= t && h.T < t + 1.5 && h.Action is ActionId.Spelldriver or ActionId.Spellscatter or ActionId.Spellwave).ToList();
                var wave = new ForsakenWave(index++, t, spells.Count > 0 ? spells[0].T : t + 0.62, Vector2.Normalize(towers[0].At + towers[1].At), towers,
                    pull.Party.ToDictionary(m => m.Id, m => ShapeAt(pull, m.Id, t)));
                waves.Add(wave);
            }
            if (mana) Assign(pull, waves);
        }
        return waves;
    }

    private static void Assign(Pull pull, List<ForsakenWave> waves)
    {
        if (waves.Count == 0 || pull.Party.Count != 8 || pull.Party.Any(m => m.Role == null)) return;
        var stacks = pull.Party.Where(m => waves[0].Shapes[m.Id] == ForsakenShape.Stack).Select(m => m.Role!.Value).ToList();
        if (stacks.Count != 2 || stacks.Count(r => r.IsDps()) != 1) return;
        var (towerGroup, helperGroup) = DmuForsakenAi.GroupsFromStacks(stacks);
        foreach (var wave in waves)
        {
            var towerGroupSoaks = DmuForsakenAi.TowerGroupSoaks(wave.Index);
            var soakers = (towerGroupSoaks ? towerGroup : helperGroup).Select(r => pull.Get(r)!.Id).ToList();
            var helpers = (towerGroupSoaks ? helperGroup : towerGroup).Select(r => pull.Get(r)!.Id).ToList();
            var odd = wave.Index % 2 == 0;
            var table = odd ? DmuForsakenAi.OddTowerSpots : DmuForsakenAi.EvenTowerSpots;
            var jobs = odd ? OddJobs : EvenJobs;
            foreach (var (shape, job) in new[] { (ForsakenShape.Stack, ForsakenJob.StackSoak), (ForsakenShape.Cone, ForsakenJob.ConeSoak), (ForsakenShape.Circle, ForsakenJob.CircleSoak) })
                Seat(pull, wave, soakers.Where(id => wave.Shapes[id] == shape).ToList(), Spots(wave, table, jobs, job), job);
            for (var i = 0; i < helpers.Count; i++) Seat(pull, wave, [helpers[i]], [wave.ToArena(table[4 + i]!.Value)], jobs[4 + i]);
        }
    }

    private static List<Vector2> Spots(ForsakenWave wave, Vector2?[] table, ForsakenJob[] jobs, ForsakenJob job)
        => Enumerable.Range(0, 8).Where(i => jobs[i] == job).Select(i => wave.ToArena(table[i]!.Value)).ToList();

    private static void Seat(Pull pull, ForsakenWave wave, List<uint> holders, List<Vector2> spots, ForsakenJob job)
    {
        foreach (var id in holders) wave.Jobs[id] = job;
        if (holders.Count == 0 || holders.Count > spots.Count) return;
        // The last set goes by the marks players give themselves, not by seat.
        if (holders.Count == spots.Count && wave.Index != 7)
            foreach (var (id, spot) in holders.Zip(spots)) wave.BySeat[id] = spot;
        float Off(uint id, Vector2 spot) => pull.At(id, wave.T) is { } s ? Vector2.Distance(s.At, spot) : 0;
        if (holders.Count == 1) wave.Spots[holders[0]] = spots.MinBy(s => Off(holders[0], s));
        else
        {
            if (Off(holders[0], spots[0]) + Off(holders[1], spots[1]) > Off(holders[0], spots[1]) + Off(holders[1], spots[0])) spots.Reverse();
            (wave.Spots[holders[0]], wave.Spots[holders[1]]) = (spots[0], spots[1]);
        }
    }
}
