using System;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Uwu;
using static AnoMech.Scenarios.Uwu.UwuConstants;

namespace AnoMech.Scenarios.UwuNative;

// Titan turns to where he will land just before he leaves the ground: the only tell of his jump.
public static class UwuTitanJump
{
    public const float TurnsBefore = 2.75f;
    public const float LeavesBefore = 2.14f;

    // `at` is when his Geocrush starts at the landing spot.
    public static void Add(SimWorld world, SimEnemy? titan, float at, float landsAt, Vector3 landing, Action<SimWorld> shrinkArena, float shrunkRadius)
    {
        world.Events.Add(at - TurnsBefore, () =>
        {
            // Still following his tank, he would turn straight back.
            titan?.Follow(null, 0f, 0f);
            titan?.Face(landing);
        });
        world.Events.Add(at - 2.24f, () => titan?.SetTargetable(false));
        world.Events.Add(at - LeavesBefore, () => titan?.PlayActionTimeline(ActionTimelineId.WarpStart));
        world.Events.Add(at, () =>
        {
            shrinkArena(world);
            titan?.SetPosition(new Placement(landing, UwuSpawn.FacingCentre(landing)));
            titan?.Cast(UwuActions.Geocrush, landing);
        });
        world.Events.Add(landsAt - 0.4f, () => titan?.PlayActionTimeline(ActionTimelineId.WarpEnd));
        world.Events.Add(landsAt + 0.5f, () => world.EnforceArenaBoundary(shrunkRadius, "Stood outside the shrunken arena"));
        world.Events.Add(at + 5.36f, () => titan?.SetTargetable(true));
    }
}
