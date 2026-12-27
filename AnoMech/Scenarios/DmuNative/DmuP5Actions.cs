using AnoMech.Core.EnemyActions;
using AnoMech.Scenarios.Umad;
using static AnoMech.Core.EnemyActions.EnemyActionEffects;

namespace AnoMech.Scenarios.DmuNative;

// P5 actions upstream has no scenario for. Shapes come from the Action sheet; how hard each hit is
// was never measured, so the damage rules below are UNVERIFIED beyond "a second hit inside the
// Magic Vulnerability Up window kills".
public static class DmuP5Actions
{
    public static class Id
    {
        public const uint UltimaRepeater = 0xBB40;
        public const uint UltimaRepeaterHit = 0xBB41;
        public const uint MaddeningOrchestra = 0xBB50;
        public const uint MaddeningOrchestraSecond = 0xBB51;
        public const uint Flare = 0xBB52;
        public const uint ChaoticFlare = 0xBB53;
        public const uint Holy = 0xBB54;
        public const uint FlareDiffusion = 0xBB55;
        public const uint ChaoticHoly = 0xBB56;
        public const uint FellForcesTell = 0xC652;
        public const uint FellForcesTank = 0xC653;
        public const uint FellForcesHealer = 0xC654;
        public const uint FellForcesDps = 0xC655;
        public const uint Forsaken = 0xBB35;
        public const uint ForsakenRaidwide = 0xBB36;
        public const uint ForsakenGround = 0xBB37;
        public const uint ForsakenSpot = 0xBB38;
        public const uint ForsakenBonds = 0xBB39;
        public const uint ForsakenNull = 0xBB3A;
        public const uint BlackHoleTouch = 0xC61A;
    }

    public static class Status
    {
        public const ushort FlareDiffusionNext = 0x14E6;
        public const ushort ChaoticHolyNext = 0x14E7;
        public const ushort DirectionalDisregard = 0xEE0;
    }

    private const float ShortVuln = 0.96f;
    private const float HolyVuln = 3.96f;

    public static readonly EnemyAction UltimaRepeater = new(Id.UltimaRepeater) { Cast = new() { AnimationLock = 3.1f } };

    public static readonly EnemyAction UltimaRepeaterHit = new(Id.UltimaRepeaterHit)
    {
        Cast = new() { AnimationLock = 0.6f, FaceTarget = false },
        Effects = [Damage()],
    };

    public static readonly EnemyAction FellForcesTell = new(Id.FellForcesTell) { Cast = new() { AnimationLock = 0.6f } };

    // One role stack each: the tanks, the healers and the DPS stand apart, so a second stack
    // landing on anyone through the vulnerability kills them.
    public static readonly EnemyAction FellForcesTank = FellForces(Id.FellForcesTank, stack: 2);
    public static readonly EnemyAction FellForcesHealer = FellForces(Id.FellForcesHealer, stack: 2);
    public static readonly EnemyAction FellForcesDps = FellForces(Id.FellForcesDps, stack: 4);

    private static EnemyAction FellForces(uint id, int stack) => new(id)
    {
        Cast = new() { AnimationLock = 0.6f, FaceTarget = false },
        Effects =
        [
            Damage(DmuActions.MagicVulns, split: Distribution.Stack(stack)),
            ApplyStatus(UmadConstants.StatusId.MagicVulnerabilityUp, ShortVuln),
        ],
        DeathExplanation = "Fell Forces: role stacks overlapped, or too few in one",
    };

    public static readonly EnemyAction MaddeningOrchestra = new(Id.MaddeningOrchestra) { Cast = new() { AnimationLock = 3.1f } };
    public static readonly EnemyAction MaddeningOrchestraSecond = new(Id.MaddeningOrchestraSecond) { Cast = new() { AnimationLock = 1.1f } };

    // One on each tank, who stand apart for it.
    public static readonly EnemyAction Flare = new(Id.Flare)
    {
        Cast = new() { AnimationLock = 0.6f, FaceTarget = false },
        Effects =
        [
            Damage(DmuActions.MagicVulns, Severity.TankBuster),
            ApplyStatus(UmadConstants.StatusId.MagicVulnerabilityUp, ShortVuln),
        ],
        DeathExplanation = "Flare: one on each tank, and they overlapped",
    };

    // Shared by both tanks.
    public static readonly EnemyAction ChaoticFlare = new(Id.ChaoticFlare)
    {
        Cast = new() { AnimationLock = 0.6f, FaceTarget = false },
        Effects =
        [
            Damage(DmuActions.MagicVulns, Severity.TankBuster, Distribution.Stack(2)),
            ApplyStatus(UmadConstants.StatusId.MagicVulnerabilityUp, ShortVuln),
        ],
        DeathExplanation = "Chaotic Flare: both tanks share it",
    };

    public static readonly EnemyAction Holy = new(Id.Holy)
    {
        Cast = new() { AnimationLock = 0.6f, FaceTarget = false },
        Effects =
        [
            Damage(DmuActions.MagicVulns),
            ApplyStatus(UmadConstants.StatusId.MagicVulnerabilityUp, HolyVuln),
        ],
        DeathExplanation = "Holy: two landed on the same player",
    };

    public static readonly EnemyAction ChaoticHoly = new(Id.ChaoticHoly)
    {
        Cast = new() { AnimationLock = 0.6f, FaceTarget = false },
        Effects =
        [
            Damage(DmuP3Actions.InvulnRequired),
            ApplyStatus(UmadConstants.StatusId.MagicVulnerabilityUp, ShortVuln),
        ],
        DeathExplanation = "Chaotic Holy without a tank invulnerability",
    };

    // Its target carries it to the edge; anyone else in its 25y needs an invulnerability.
    public static readonly EnemyAction FlareDiffusion = new(Id.FlareDiffusion)
    {
        Cast = new() { AnimationLock = 0.6f, FaceTarget = false },
        Effects =
        [
            OnTarget(Damage(Severity.TankBuster)),
            OnOthers(Damage(DmuP3Actions.InvulnRequired)),
            ApplyStatus(UmadConstants.StatusId.MagicVulnerabilityUp, ShortVuln),
        ],
        DeathExplanation = "Flare Diffusion: within 25y of its target without an invulnerability",
    };

    public static readonly EnemyAction Forsaken = new(Id.Forsaken)
    {
        Cast = new() { AnimationLock = 0.6f },
        Effects = [Damage()],
    };

    public static readonly EnemyAction ForsakenRaidwide = new(Id.ForsakenRaidwide)
    {
        Cast = new() { AnimationLock = 0.6f },
        Effects = [Damage()],
    };

    // Leaves a black hole where it lands.
    public static readonly EnemyAction ForsakenGround = new(Id.ForsakenGround)
    {
        Cast = new() { AnimationLock = 0.6f, FaceTarget = false },
        Effects = [Damage(Severity.Lethal)],
        DeathExplanation = "Forsaken Ground",
    };

    public static readonly EnemyAction ForsakenSpot = new(Id.ForsakenSpot)
    {
        Cast = new() { AnimationLock = 0.6f, FaceTarget = false },
        Effects = [Damage(Severity.Lethal)],
        DeathExplanation = "Forsaken: it lands where its stack target stood",
    };

    // Retail has all eight sharing it; UNVERIFIED: how many it takes to survive.
    public static readonly EnemyAction ForsakenBonds = new(Id.ForsakenBonds)
    {
        Cast = new() { AnimationLock = 0.6f, FaceTarget = false },
        Effects = [Damage(DmuActions.MagicVulns, split: Distribution.Stack(6))],
        DeathExplanation = "Forsaken Bonds: too few in the stack",
    };

    public static readonly EnemyAction ForsakenNull = new(Id.ForsakenNull) { Cast = new() { AnimationLock = 0.6f } };

    public static readonly EnemyAction BlackHoleTouch = new(Id.BlackHoleTouch) { Cast = new() { AnimationLock = 0.6f, FaceTarget = false } };
}
