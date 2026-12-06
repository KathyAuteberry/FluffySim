using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Scenarios.AloaloNative;

public static class AloaloConstants
{
    public const uint TerritoryId = 1179;
    public const byte Level = 90;

    // Lala and Statice are demihumans: their bodies and weapons are NpcEquip equipment (rows 2579
    // and 2575), which the spawn must carry or the model never loads.
    public static class Looks
    {
        public static readonly NpcAppearance Lala = new(BodyModel: 65538, MainhandWeaponModel: 4295434060);
        public static readonly NpcAppearance Statice = new(BodyModel: 65537, MainhandWeaponModel: 4295034848,
            Equipment: [65537, 65537, 65537, 0, 0, 0, 0, 0, 0, 0]);
    }

    public static class BNpcBaseId
    {
        public const uint Helper = 9020;
        public const uint Ketuduke = 16540;
        public const uint SpringCrystalSphere = 16541;
        public const uint SpringCrystalRect = 16542;
        public const uint AiryBubble = 16544;
        public const uint TyphoonBubble = 16543;
        public const uint Zaratan = 16545;
        public const uint GaleMarker = 16562;
        public const uint Lala = 16446;
        public const uint ArcaneGlobe = 16448;
        public const uint ArcaneFont = 16447;
        public const uint AloaloGolem = 16449;
        public const uint Statice = 16477;
        public const uint Bomb = 16481;
        public const uint ConeSlice = 16582;
        public const uint Needle = 16479;
        public const uint SurprisingMissile = 16482;
        public const uint SurprisingStaff = 16483;
        public const uint SurprisingClaw = 16484;
        public const uint HomingPattern = 16478;
        public const uint BallOfFire = 16480;
    }

    public static class BNpcNameId
    {
        public const uint Ketuduke = 12605;
        public const uint Lala = 12639;
        public const uint ArcaneGlobe = 12644;
        public const uint ArcaneFont = 12643;
        public const uint AloaloGolem = 12642;
        public const uint Statice = 12506;
        public const uint Bomb = 12520;
        public const uint ConeSlice = 108;
        public const uint Needle = 12508;
        public const uint SurprisingMissile = 12517;
        public const uint SurprisingStaff = 12518;
        public const uint SurprisingClaw = 12519;
        public const uint HomingPattern = 12507;
        public const uint BallOfFire = 12511;
        public const uint SpringCrystalSphere = 12606;
        public const uint SpringCrystalRect = 12607;
        public const uint AiryBubble = 12609;
        public const uint TyphoonBubble = 12608;
        public const uint Zaratan = 12539;
    }

    public static class ActionId
    {
        public const uint TidalRoar = 35540;
        public const uint TidalRoarHit = 35541;
        public const uint SpringCrystals = 35496;
        public const uint SpringCrystalSphereAppear = 35497;
        public const uint SpringCrystalRectAppear = 35498;
        public const uint SaturateSphere = 35499;
        public const uint FlukeTyphoon = 35503;
        public const uint FlukeTyphoonHit = 35504;
        public const uint Riptide = 35458;
        public const uint TyphoonFetters = 35459;
        public const uint Burst = 35522;
        public const uint BigBurst = 35523;
        public const uint SaturateRect = 35500;
        public const uint BubbleNet = 35501;
        public const uint BubbleNetHit = 35502;
        public const uint Hydrofall = 35508;
        public const uint HydrofallApply = 35510;
        public const uint HydrofallHit = 35511;
        public const uint Hydrobullet = 35512;
        public const uint HydrobulletApply = 35513;
        public const uint HydrobulletHit = 35514;
        public const uint FlukeGale = 35505;
        public const uint FlukeGaleFirst = 35506;
        public const uint FlukeGaleSecond = 35507;
        public const uint HydrofallSecond = 35509;
        public const uint BlowingBubbles = 35517;
        public const uint StrewnBubbles = 35515;
        public const uint AngrySeas = 35520;
        public const uint AngrySeasHit = 35521;
        public const uint Roar = 35524;
        public const uint BubbleNetSecond = 35525;
        public const uint BubbleNetSecondHit = 35526;
        public const uint Updraft = 35527;
        public const uint UpdraftHit = 35528;
        public const uint HundredLashings = 35529;
        public const uint HundredLashingsLifted = 35530;
        public const uint HundredLashingsLiftedHit = 35531;
        public const uint SphereShatter = 35516;
        public const uint RecedingTwintides = 35532;
        public const uint NearTide = 35533;
        public const uint EncroachingTwintides = 35534;
        public const uint FarTide = 35535;
        public const uint Hydrobomb = 35536;
        public const uint HydrobombPuddle = 35537;
    }

    public static class StaticeActionId
    {
        public const uint AeroIV = 35145;
        public const uint TrickReload = 35146;
        public const uint LockedAndLoaded = 35109;
        public const uint Misload = 35110;
        public const uint TrapshootingFirst = 36122;
        public const uint TrapshootingSecond = 35161;
        public const uint TrapshootingStack = 35162;
        public const uint TrapshootingSpread = 35163;
        public const uint TriggerHappy = 35147;
        public const uint TriggerHappyCone = 35148;
        public const uint TriggerHappyFake = 35207;
        public const uint RingARingOExplosions = 35164;
        public const uint Burst = 35165;
        public const uint DartboardOfDancingExplosives = 36029;
        public const uint UncommonGround = 35156;
        public const uint UncommonGroundFail = 36034;
        public const uint SurpriseBalloon = 35149;
        public const uint Pop = 35150;
        public const uint SurpriseNeedle = 35151;
        public const uint BeguilingGlitter = 35171;
        public const uint PresentBox = 35157;
        public const uint FaerieRing = 35158;
        public const uint MissileBurst = 35159;
        public const uint DeathByClaw = 35160;
        public const uint Fireworks = 35166;
        public const uint FireworksPair = 35167;
        public const uint FireworksSpread = 35168;
        public const uint BurningChainsFail = 36030;
        public const uint PinwheelingDartboard = 36028;
        public const uint FireSpread = 35202;
        public const uint FireSpreadFirst = 35154;
        public const uint FireSpreadRest = 35321;
    }

    public static class LalaActionId
    {
        public const uint InfernoTheorem = 34990;
        public const uint AngularAdditionThree = 34953;
        public const uint AngularAdditionFive = 36142;
        public const uint ArcaneBlightFront = 34955;
        public const uint ArcaneBlightCone = 34959;
        public const uint ArcaneArray = 34960;
        public const uint BrightPulseFirst = 34961;
        public const uint BrightPulse = 34962;
        public const uint Radiance = 34964;
        public const uint InfernoDivide = 34963;
        public const uint SpatialTactics = 34976;
        public const uint ArcaneArraySpatial = 34975;
        public const uint RadianceToAll = 36127;
        public const uint SymmetricSurge = 34977;
        public const uint ArcanePlot = 34978;
        public const uint ConstructiveFigure = 34979;
        public const uint AeroII = 34980;
        public const uint ArcanePoint = 34981;
        public const uint PowerfulLight = 34982;
        public const uint ExplosiveTheorem = 34983;
        public const uint ExplosiveTheoremHit = 34984;
        public const uint TelluricTheorem = 34985;
        public const uint Analysis = 34965;
        public const uint PlanarTactics = 34968;
        public const uint ArcaneMine = 34969;
        public const uint ArcaneMineTile = 34970;
        public const uint ArcaneCombustion = 34971;
        public const uint MassiveExplosion = 34972;
        public const uint LeftoverExplosion = 34973;
        public const uint SymmetricSurgePair = 34974;
        public const uint TargetedLight = 36062;
        public const uint TargetedLightHit = 36063;
    }

    public static class TetherId
    {
        public const ushort BombsLink = 54;
        public const ushort Follow = 17;
        public const ushort BurningChains = 9;
    }

    public static class StatusId
    {
        public const ushort LalaTimesThree = 3938;
        public const ushort LalaTimesFive = 3939;
        public const ushort TimesThree = 3721;
        public const ushort TimesFive = 3790;
        public const ushort FrontUnseen = 3726;
        public const ushort BackUnseen = 3727;
        public const ushort RightUnseen = 3728;
        public const ushort LeftUnseen = 3729;
        public const ushort DamageDown = 2911;
        public const ushort SurgeVector = 3723;
        public const ushort SubtractiveSuppressorAlpha = 3724;
        public const ushort SubtractiveSuppressorBeta = 3725;
        public const ushort BullsEye = 3742;
        public const ushort GlitterForwardMarch = 3538;
        public const ushort GlitterAboutFace = 3539;
        public const ushort GlitterLeftFace = 3540;
        public const ushort GlitterRightFace = 3541;
        public const ushort GlitterForcedMarch = 1257;
        public const ushort BurningChains = 769;
        public const ushort ForwardMarch = 3715;
        public const ushort ForcedMarch = 3719;
        public const ushort Dropsy = 2950;
        public const ushort MagicVulnerabilityUp = 2941;
        public const ushort BubbleWeave = 3743;
        public const ushort BubbleNet = 3744;
        public const ushort CrystalBubble = 3745;
        public const ushort HydrofallTarget = 3747;
        public const ushort HydrobulletTarget = 3748;
        public const ushort FoamyFetters = 3788;
        public const ushort Bind = 3789;
    }

    public static class EObjId
    {
        // UNVERIFIED: that this EObj shows the strewn bubbles where the scenario places it.
        public const uint BubbleStrewer = 0x1EB936;
    }

    public static class LockonId
    {
        public const uint GaleFirst = 336;
        public const uint GaleSecond = 337;
        public const uint LalaClockwise = 484;
        public const uint LalaCounterClockwise = 485;
        public const uint PlayerClockwise = 493;
        public const uint PlayerCounterClockwise = 494;
        public const uint PairStack = 62;
        public const uint ArcanePoint = 23;
        public const uint ExplosiveTheorem = 229;
        public const uint SliceOrderFirst = 390;
        public const uint FireworksSpread = 97;
        public const uint FireworksPair = 347;
        public const uint BurningChains = 220;
        public const uint FireClockwise = 156;
        public const uint FireCounterClockwise = 157;
    }

    public static class MapEffect
    {
        public const uint KetudukeArena = 0x00020001;
        public const uint KetudukeArenaAngrySeas = 0x00200010;
        public const byte KetudukeArenaSlot = 12;
        public const byte LalaArenaSlot = 38;
        public const byte StaticeArenaSlot = 42;
        public const byte DartboardSlot = 39;
        public const byte WestBalloonSlot = 40;
        public const byte EastBalloonSlot = 41;
    }
}
