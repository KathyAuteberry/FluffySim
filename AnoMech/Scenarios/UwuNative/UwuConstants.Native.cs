using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Uwu;

// FluffySim Native additions to the upstream type, kept here so the upstream file stays as upstream ships it.
public partial class UwuConstants
{
    public static IReadOnlyList<Waymark> ElementalWaymarks =>
    [
        new(WaymarkSlot.A, new Vector3(0, 0, -6.7f)),
        new(WaymarkSlot.B, new Vector3(6.7f, 0, 0)),
        new(WaymarkSlot.C, new Vector3(0, 0, 6.7f)),
        new(WaymarkSlot.D, new Vector3(-6.7f, 0, 0)),
        new(WaymarkSlot.One, new Vector3(0, 0, 0)),
        new(WaymarkSlot.Two, new Vector3(7.3f, 0, 7.3f)),
        new(WaymarkSlot.Three, new Vector3(0, 0, -19)),
        new(WaymarkSlot.Four, new Vector3(-13, 0, -13)),
    ];

    public partial class BNpcBaseId
    {
        public const uint SatinPlume = 8725;
        public const uint SpinyPlume = 8726;
        public const uint InfernalNail = 8731;
        public const uint Aetheroplasm = 8735;
    }

    public partial class BNpcLayoutId
    {
        public const uint SatinPlume = 0x701FC4;
        public const uint SpinyPlume = 0x701FC6;
        public const uint InfernalNail = 0x701FCA;
        public const uint Aetheroplasm = 0x7020D8;
    }

    public partial class BNpcNameId
    {
        public const uint InfernalNail = 1186;
        public const uint SatinPlume = 1648;
        public const uint SpinyPlume = 2091;
        public const uint Aetheroplasm = 2138;
    }

    public partial class ActionId
    {
        public const uint SummonNails = 461;
        public const uint MistralSongGaruda = 11074;
        public const uint Cyclone = 11077;
        public const uint Gigastorm = 11078;
        public const uint Friction = 11080;
        public const uint Downburst = 11088;
        public const uint EyeOfTheStorm = 11090;
        public const uint Slipstream = 11091;
        public const uint AerialBlast = 11093;
        public const uint Incinerate = 11094;
        public const uint VulcanBurst = 11095;
        public const uint InfernalSurge = 11096;
        public const uint InfernoHowl = 11099;
        public const uint SearingWind = 11100;
        public const uint Hellfire = 11102;
        public const uint RockBuster = 11106;
        public const uint MountainBuster = 11107;
        public const uint WeightOfTheLandTitan = 11108;
        public const uint WeightOfTheLand = 11109;
        public const uint Geocrush = 11110;
        public const uint Upheaval = 11111;
        public const uint RockThrowHelper = 11116;
        public const uint GraniteImpactLong = 11117;
        public const uint Freefire = 11118;
        public const uint LandslideBoss = 11119;
        public const uint EarthenFury = 11152;
        public const uint GeocrushLanding = 11517;
        public const uint AetheroplasmBurst = 11137;
    }

    public static partial class TimelineId
    {
        public const ushort SummonSisters = 1411;
        public const ushort SistersArrive = 1413;
    }

    public partial class StatusId
    {
        public const ushort Stun = 149;
        public const ushort FireResistanceDownII = 1255;
        public const ushort AetheriallyCharged = 1528;
        public const ushort ThermalHigh = 1526;
        public const ushort DamageUp = 1544;
        public const ushort VulnerabilityDown = 1545;
        public const ushort SearingWind = 1578;
    }

    public partial class TetherId
    {
        public const ushort SpinyPlume = 17;
    }

    public partial class EObjId
    {
        public const uint SpinyShield = 2002792;
        public const uint GaolSludge = 2009480;
        public const uint BeyondLimits = 2009481;
    }

    public partial class Geometry
    {
        // Every UWU boss follows its tank, stopping this far past touching hitboxes.
        public const float BossFollowSpeed = 6f;
        public const float BossFollowReach = 0.5f;
        // Garuda's hitbox (1.7), a player's (0.5) and the follow reach.
        public const float GarudaTankDistance = 2.7f;
    }
}
