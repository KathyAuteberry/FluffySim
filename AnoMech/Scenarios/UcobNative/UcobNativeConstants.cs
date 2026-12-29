using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;

namespace AnoMech.Scenarios.UcobNative;

public static class UcobNativeConstants
{
    public const byte Level = 70;

    public static class Geometry
    {
        // UNVERIFIED: players stood alive as far out as 22.7, and a knocked corpse came to rest at 24.45.
        public const float ArenaRadius = 23f;
        public const float NpcKnockbackStopRadius = 24.5f;
        public const float NeurolinkRadius = 2f;
        public static readonly Vector3[] NeurolinkTriangle = [new(-7.57f, 0f, -4.38f), new(7.57f, 0f, -4.38f), new(0f, 0f, 8.75f)];
    }

    public static IReadOnlyList<Waymark> ElementalWaymarks =>
    [
        new(WaymarkSlot.A, new Vector3(-11.472f, 0f, -16.383f)),
        new(WaymarkSlot.B, new Vector3(11.47153f, 0f, -16.383f)),
        new(WaymarkSlot.C, new Vector3(19.31852f, 0f, 5.176381f)),
        new(WaymarkSlot.D, new Vector3(-19.319f, 0f, 5.176f)),
        new(WaymarkSlot.One, new Vector3(-7.57f, 0f, -4.38f)),
        new(WaymarkSlot.Two, new Vector3(7.57f, 0f, -4.38f)),
        new(WaymarkSlot.Three, new Vector3(0f, 0f, 8.75f)),
        new(WaymarkSlot.Four, new Vector3(0f, 0f, 0f)),
    ];

    public static class BNpcBaseId
    {
        public const uint Twintania = 8159;
        public const uint Oviform = 8160;
        public const uint Nael = 8161;
        public const uint NaelGeminus = 8162;
        public const uint Firehorn = 8163;
        public const uint Iceclaw = 8164;
        public const uint Thunderwing = 8165;
        public const uint TailOfDarkness = 8166;
        public const uint FangOfLight = 8167;
        public const uint BahamutPrime = 8168;
        public const uint Helper = 6358;
    }

    // Nael's lines, each naming the attacks that follow.
    public static class NpcYellId
    {
        public const ushort DynamoThenChariot = 6492;
        public const ushort DynamoThenBeam = 6493;
        public const ushort BeamThenChariot = 6494;
        public const ushort BeamThenDynamo = 6495;
        public const ushort RavenThenChariot = 6496;
        public const ushort RavenThenDynamo = 6497;
        public const ushort MeteorThenDalamud = 6500;
        public const ushort DalamudThenBeam = 6501;
        public const ushort RavenThenDynamoThenMeteor = 6502;
        public const ushort DynamoThenRavenThenMeteor = 6503;
        public const ushort ChariotThenBeamThenRaven = 6504;
        public const ushort ChariotThenRavenThenBeam = 6505;
        public const ushort DynamoThenRavenThenBeam = 6506;
        public const ushort DynamoThenChariotThenRaven = 6507;
    }

    public static class BNpcNameId
    {
        public const uint Twintania = 1482;
        public const uint Oviform = 2210;
        public const uint Nael = 2612;
        public const uint NaelGeminus = 2628;
        public const uint Firehorn = 2630;
        public const uint Iceclaw = 2631;
        public const uint Thunderwing = 2632;
        public const uint TailOfDarkness = 6958;
        public const uint FangOfLight = 6957;
        public const uint BahamutPrime = 3210;
    }

    public static class BNpcLayoutId
    {
        public const uint Twintania = 7068721;
        public const uint Oviform = 7077725;
        public const uint Nael = 7068720;
        public const uint NaelGeminus = 7078960;
        public const uint Firehorn = 7077728;
        public const uint Iceclaw = 7077729;
        public const uint Thunderwing = 7077730;
        public const uint TailOfDarkness = 7077955;
        public const uint FangOfLight = 7077959;
        public const uint BahamutPrime = 7068722;
        public const uint TwintaniaHelper = 7075991;
        public const uint BahamutHelper = 7075992;
    }

    public static class EObjId
    {
        public const uint Arena = 2007457;
        public const uint LiquidHell = 2001150;
        public const uint Neurolink = 2001151;
        public const uint Twister = 2001168;
        public const uint Hypernova = 2003393;
        public const uint Salvation = 2003412;
        public const uint Earthshaker = 2004579;
        public const uint SeventhUmbralEra = 2009061;
    }

    public static class ActionId
    {
        public const uint TwintaniaAttack = 9895;
        public const uint Plummet = 9896;
        public const uint DeathSentence = 9897;
        public const uint Twister = 9898;
        public const uint TwisterExplosion = 9899;
        public const uint TwintaniaFireball = 9900;
        public const uint LiquidHell = 9901;
        public const uint Generate = 9902;
        public const uint Hatch = 9903;
        public const uint DeepHatch = 9904;
        public const uint AethericProfusion = 9905;
        public const uint TwistingDive = 9906;
        public const uint NaelAttack = 9908;
        public const uint BahamutsClaw = 9909;
        public const uint Ravensbeak = 9910;
        public const uint HeavensfallCast = 9911;
        public const uint Heavensfall = 9912;
        public const uint ThermionicBurst = 9913;
        public const uint MegaflareRaidwide = 9914;
        public const uint IronChariot = 9915;
        public const uint LunarDynamo = 9916;
        public const uint ThermionicBeam = 9917;
        public const uint RavenDive = 9918;
        public const uint Hypernova = 9919;
        public const uint MeteorStream = 9920;
        public const uint DalamudDive = 9921;
        public const uint BahamutsFavor = 9922;
        public const uint LunarDive = 9923;
        public const uint FirehornFireball = 9925;
        public const uint Iceball = 9926;
        public const uint ChainLightning = 9927;
        public const uint ChainLightningExplosion = 9928;
        public const uint Deathstorm = 9929;
        public const uint WingsOfSalvation = 9930;
        public const uint CauterizeFirehorn = 9931;
        public const uint CauterizeIceclaw = 9932;
        public const uint CauterizeThunderwing = 9933;
        public const uint CauterizeTail = 9934;
        public const uint CauterizeFang = 9935;
        public const uint BahamutAttack = 9936;
        public const uint SeventhUmbralEra = 9937;
        public const uint CalamitousFlame = 9938;
        public const uint CalamitousBlaze = 9939;
        public const uint FlareBreath = 9940;
        public const uint Flatten = 9941;
        public const uint Gigaflare = 9942;
        public const uint TempestWing = 9943;
        public const uint TempestWingExplosion = 9944;
        public const uint EarthShakerCast = 9945;
        public const uint EarthShaker = 9946;
        public const uint MegaflareSpread = 9948;
        public const uint MegaflarePuddle = 9949;
        public const uint MegaflareStack = 9950;
        public const uint MegaflareTower = 9951;
        public const uint MegaflareStrike = 9952;
        public const uint MegaflareDive = 9953;
        public const uint QuickmarchTrio = 9954;
        public const uint BlackfireTrio = 9955;
        public const uint FellruinTrio = 9956;
        public const uint HeavensfallTrio = 9957;
        public const uint TenstrikeTrio = 9958;
        public const uint GrandOctet = 9959;
        public const uint AkhMorn = 9962;
        public const uint AkhMornFollowUp = 9963;
        public const uint MornAfah = 9964;
        public const uint MornAfahEnrage = 9965;
        public const uint Exaflare = 9967;
        public const uint ExaflareFirst = 9968;
        public const uint ExaflareRest = 9969;
        public const uint BecomeGolden = 9991;
    }

    public static class StatusId
    {
        public const ushort Doom = 210;
        public const ushort Paralysis = 216;
        public const ushort Neurolink = 344;
        public const ushort Firescorched = 464;
        public const ushort Icebitten = 465;
        public const ushort Thunderstruck = 466;
        public const ushort SlashingResistanceDownII = 1272;
        public const ushort ManaHypersensitivity = 1434;
        public const ushort LohsDaih = 1437;
    }

    // Lohs Daih's Transformation row: Golden Bahamut.
    public const ushort GoldenForm = 73;

    public static class BattleTalkId
    {
        public const uint AddsAppear = 18100;
        public const uint NaelFalls = 18101;
    }

    public static class LockonId
    {
        public const uint Cauterize = 20;
        public const uint MegaflareStack = 39;
        public const uint Earthshaker = 40;
        public const uint MegaflareDive = 41;
        public const uint TwistingDive = 42;
        public const uint Fireball = 117;
        public const uint Generate = 118;
        public const uint LunarDive = 119;
    }

    public static class TetherId
    {
        public const ushort TempestWing = 4;
        public const ushort Fireball = 5;
    }

    public static class TimelineId
    {
        // Bahamut's "show" animation, the counterpart of the "hide" one Become Golden ends on.
        public const ushort GoldenBahamutAppears = 4562;
        public const ushort NeurolinkDrop = 0x94;
        public const ushort Vanish = 0x1E39;
        public const ushort TwintaniaVanish = 0x1E3A;
        public const ushort BahamutLands = 0x11D1;
        public const ushort Appear = 0x1E43;
        public const ushort TwintaniaAppear = 0x1E44;
    }
}
