using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.UwuNative.WakingTitan;

public sealed class UwuWakingTitanStateOverrides
{
    public int? Landing { get; set; }
    public int? HoleSide { get; set; }
    public PerRoleSetting<bool> Gaol { get; set; } = new();

    public SettingsConflicts Validate()
    {
        var conflicts = new SettingsConflicts();
        if (!PerRole.SeatsActive) return conflicts;
        var candidates = PerRole.All.Where(r => r != PartyRole.MainTank).ToList();
        conflicts.Forbidden(Gaol[PartyRole.MainTank] == true ? [PartyRole.MainTank] : [], "be gaoled");
        conflicts.AtMost(UwuWakingTitanState.Gaols, candidates.Where(r => Gaol[r] == true).ToList(), "a gaol");
        conflicts.AtLeast(UwuWakingTitanState.Gaols, candidates.Where(r => Gaol[r] == false).ToList(), candidates.Count, "a gaol");
        return conflicts;
    }
}

public sealed class UwuWakingTitanState
{
    public const int Gaols = 3;

    public UwuTitanFrame Frame { get; }
    public IReadOnlyList<PartyRole> FirstWeights { get; }
    public IReadOnlyList<PartyRole> SecondWeights { get; }
    // Never the main tank.
    public IReadOnlyList<PartyRole> GaolTargets { get; }

    public UwuWakingTitanState(Rng rng, PartyRole playerRole, UwuWakingTitanStateOverrides overrides)
    {
        Frame = new UwuTitanFrame(overrides.Landing ?? rng.NextObj(0, 90, 180, 270), overrides.HoleSide ?? rng.NextObj(1, -1));
        var order = rng.Shuffle(PerRole.All).ToArray();
        FirstWeights = order[..4];
        SecondWeights = order[4..];
        var asked = overrides.Gaol.Resolve(playerRole).ToDictionary(g => g.Role, g => g.Value);
        if (asked.GetValueOrDefault(PartyRole.MainTank)) DiagnosticLog.Warn("[UwuWakingTitan] The main tank can't be gaoled; leaving the gaols to the roll.");
        GaolTargets = rng.Shuffle(PerRole.All.Where(r => r != PartyRole.MainTank))
            .OrderBy(r => asked.TryGetValue(r, out var wanted) ? wanted ? 0 : 2 : 1)
            .Take(Gaols).OrderBy(r => r).ToArray();
        DiagnosticLog.Info($"[UwuWakingTitan] Titan lands at {Frame.Cardinal}, hole on side {Frame.Side}; gaols on {string.Join(", ", GaolTargets)}.");
    }
}
