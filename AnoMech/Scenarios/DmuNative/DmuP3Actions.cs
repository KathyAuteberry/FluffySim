using AnoMech.Core.EnemyActions;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad;
using AnoMech.Scenarios.Umad.P3BlackHole;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;

namespace AnoMech.Scenarios.DmuNative;

public static class DmuP3Actions
{
    // ISSIS: a Thunder III set the plan gives one tank must be invulned, mitigation setting or not.
    public static readonly Severity InvulnRequired = Severity.TankBuster.MinMit(1f) with { ForceMitigation = true };

    public static readonly EnemyAction InvulnedThunderIII = UmadActions.ThunderIII with
    {
        Effects =
        [
            Damage(InvulnRequired),
            ApplyStatus(UmadConstants.StatusId.LightningResistanceDownII, 3.96f),
        ],
        DeathExplanation = "Thunder III without a tank invulnerability",
    };

    // Every shared set after Limit Cut is the same hit and takes the same 40%, below the 48% that Rampart, the
    // secondary and the short mitigation give the weakest tank. The exact threshold is UNVERIFIED: party
    // shields and healer mitigation aren't simulated.
    private static Severity SharedThunder(SimCharacter? exdeath) => Severity.TankBuster.MinMit(0.40f) with { Attacker = exdeath };

    // The second hit of the set on the same tank, through Lightning Resistance Down II, takes Rampart and a 40% cooldown.
    private static EnemyAction LimitCutThunderIII(SimCharacter? exdeath) => UmadActions.ThunderIII with
    {
        Effects =
        [
            Damage(DmuActions.MagicVulns.VulnerableTo(UmadConstants.StatusId.LightningResistanceDownII, 0.52f), SharedThunder(exdeath)),
            ApplyStatus(UmadConstants.StatusId.LightningResistanceDownII, 3.96f),
        ],
    };

    private static EnemyAction BlackHoleThunderIII(SimCharacter? exdeath) => UmadActions.ThunderIII with
    {
        Effects =
        [
            Damage(DmuActions.MagicVulns.VulnerableTo(UmadConstants.StatusId.LightningResistanceDownII, 1f), SharedThunder(exdeath)),
            ApplyStatus(UmadConstants.StatusId.LightningResistanceDownII, 3.96f, amplitude: -1),
        ],
    };

    // Every Cyclone lands on the one stack at once, so only a tank LB3 carries the party through the repeats.
    public static readonly EnemyAction LimitCutCyclone = UmadActions.Cyclone with
    {
        Effects =
        [
            Damage(VulnerableTo(UmadConstants.StatusId.WindResistanceDownII).ProtectedByLevelThree(), split: Distribution.Stack(2, understacked: Severity.Lethal)),
            ApplyStatus(UmadConstants.StatusId.WindResistanceDownII, 0.96f),
        ],
        DeathExplanation = "Cyclones without a tank LB3, or outside the stack",
    };

    public static bool IsInvulnPlan(ThunderIIIAssignment plan)
        => plan is ThunderIIIAssignment.MtInvulnsBoth or ThunderIIIAssignment.OtInvulnsBoth;

    // The invulning tank goes with its boss when the tanks swap bosses.
    public static ThunderIIIAssignment SwapInvulnTank(ThunderIIIAssignment plan) => plan switch
    {
        ThunderIIIAssignment.MtInvulnsBoth => ThunderIIIAssignment.OtInvulnsBoth,
        ThunderIIIAssignment.OtInvulnsBoth => ThunderIIIAssignment.MtInvulnsBoth,
        _ => plan,
    };

    public static EnemyAction BlackHoleThunderIIIFor(ThunderIIIAssignment plan, SimCharacter? exdeath) => IsInvulnPlan(plan) ? InvulnedThunderIII : BlackHoleThunderIII(exdeath);

    public static EnemyAction LimitCutThunderIIIFor(ThunderIIIAssignment plan, SimCharacter? exdeath) => IsInvulnPlan(plan) ? InvulnedThunderIII : LimitCutThunderIII(exdeath);
}
