using AnoMech.Core.Native.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.UwuNative;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Scenarios.Uwu;

// FluffySim Native copy of the upstream helper as it was before upstream moved to pooled helpers.
public sealed class UwuNativeUtils(SimWorld world)
{
    private readonly SimWorld world = world;

    public void UpdateArena(byte value)
    {
        byte[] unionData = [value];
        Natives.Director.SetDirectorData(1, 0, unionData);
    }

    // How long after a Super Cyclone or an Infernal Surge its charge lands.
    public const float ChargeLandsAfter = 0.53f;

    // Players can't target a boss from the moment it jumps away until two seconds after it lands.
    public void JumpTo(SimEnemy? boss, float leavesAt, Placement landing)
    {
        world.Events.Add(leavesAt, () => boss?.SetTargetable(false));
        world.Events.Add(leavesAt + 0.10f, () => boss?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(leavesAt + 2.15f, () => boss?.SetPosition(landing));
        world.Events.Add(leavesAt + 2.20f, () => boss?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(leavesAt + 4.24f, () => boss?.SetTargetable(true));
    }

    // Each dummy drops its rain where its target stood at `targetOffset`.
    public void FeatherRain(Func<SimEnemy?>[] getDummies, float targetOffset, float castOffset,
        IReadOnlyList<PartyRole>? targets = null, Func<SimCharacter?>? getExcluded = null)
    {
        var positions = new List<Vector3>();

        world.Events.Add(targetOffset, () =>
        {
            PartyRole[] excluded = getExcluded?.Invoke() is ISimPartyMember { Role: var role } ? [role] : [];
            positions.AddRange(
                (targets ?? RoleList.AllExcept(world.Rng, world.Party, excluded).List.Take(getDummies.Length))
                .Select(x => world.Party.Get(x)!.Position));
        });

        world.Events.Add(castOffset, () =>
        {
            for (var i = 0; i < getDummies.Length; i++)
            {
                var dummy = getDummies[i]();
                dummy?.SetPosition(new Placement(positions[i], 0));
                dummy?.Cast(UwuActions.FeatherRain, positions[i]);
            }
        });
    }

    public void EruptionPuddle(Func<SimEnemy?> getDummy, Func<SimCharacter?> getBait, float castOffset)
        => world.Events.Add(castOffset, () => getDummy()?.Cast(UwuActions.EruptionPuddle, getBait()!.Position));

    public void LandslideLines(Func<SimEnemy?> getEnemy, Func<SimEnemy?>[] getDummies, float castOffset, LandslideType type)
    {
        var (rotationOffsets, action) = type switch
        {
            LandslideType.Normal => (Geometry.TitanLandslideOffsets.ToArray(), UwuActions.LandslideLine),
            LandslideType.Awaken => (Geometry.TitanLandslideAwakenOffsets.ToArray(), UwuActions.LandslideAwaken),
            LandslideType.Ultima => (Geometry.UltimaLandslideOffsets.ToArray(), UwuActions.LandslideLineUltima),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
        };

        world.Events.Add(castOffset, () =>
        {
            var enemy = getEnemy()!;
            for (var i = 0; i < getDummies.Length; i++)
            {
                var dummy = getDummies[i]();
                dummy?.SetPosition(new Placement(enemy.Position, enemy.Rotation + rotationOffsets[i]));
                dummy?.Cast(action);
            }
        });
    }

    // Adds a stack of Aetherially Charged; the fourth swaps them all for Woken.
    public void Charge(SimEnemy? enemy)
    {
        if (enemy == null || enemy.HasStatus(StatusId.Woken)) return;
        var charged = (enemy.FindStatus(StatusId.AetheriallyCharged)?.Stacks ?? 0) + 1;
        if (charged < 4)
        {
            enemy.SetStatusStacks(StatusId.AetheriallyCharged, charged);
            return;
        }
        enemy.RemoveStatus(StatusId.AetheriallyCharged);
        enemy.AddStatus(StatusId.Woken, statusParam: 0);
        enemy.SetAnimationState(0, UwuSpawn.WokenAnimationState);
        uint? line = enemy.BNpcBaseId switch
        {
            BNpcBaseId.Garuda => AwakeningLineId.GarudaWakes,
            BNpcBaseId.Ifrit => AwakeningLineId.IfritWakes,
            BNpcBaseId.Titan => AwakeningLineId.TitanWakes,
            _ => null,
        };
        if (line is { } textId) enemy.BattleTalk(textId, 4000);
    }

    public void ChargeAfterHit(SimEnemy? enemy) => world.Events.Add(ChargeLandsAfter, () => Charge(enemy));
}
