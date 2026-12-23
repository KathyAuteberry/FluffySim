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
        public const uint Dummy = 9020;
    }

    public partial class BNpcLayoutId
    {
        public const uint Dummy = 0x704D3F;
        public const uint SatinPlume = 0x701FC4;
        public const uint SpinyPlume = 0x701FC6;
        public const uint InfernalNail = 0x701FCA;
        public const uint AnnihilationAetheroplasm = 0x7020D8;
        public const uint RouletteUltimaplasm = 0x701FD9;
    }


    public partial class BNpcNameId
    {
        public const uint Dummy = 108;
    }

    public partial class ActionId
    {
        public const uint SummonNails = 461;
        public const uint MistralSongGaruda = 11074;
        public const uint Geocrush = 11110;
        public const uint GraniteImpact = 11448;
        public const uint LandslideBoss = 11119;
        public const uint AetheroplasmBurst = 11137;
    }

    public static partial class TimelineId
    {
        public const ushort SummonSisters = 1411;
        public const ushort GarudaSistersArrive = 1413;
    }

    public partial class StatusId
    {
        public const ushort DamageUp = 1544;
        public const ushort VulnerabilityDown = 1545;
    }

    public class AwakeningLineId
    {
        public const uint GarudaWakes = 19304;
        public const uint IfritWakes = 19309;
        public const uint TitanWakes = 19314;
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
