using System;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Uwu.UwuConstants;
using AnoMech.Scenarios.Uwu;

namespace AnoMech.Scenarios.UwuNative;

// Thermal Low stacks and their cleanse: losing n stacks at once sets off a Super Cyclone that hits
// the whole party, lethal from three. The Spiny Plume's shield cleanses whoever stands in it.
public sealed class UwuThermalLow(SimWorld world, SimEnemy?[] helpers)
{
    public const float SpinyShieldRadius = 6f;

    private SimEventObject? shield;
    private int nextHelper;

    public Vector3? ShieldAt => shield?.Position;

    // Raised when someone loses stacks, with how many.
    public event Action<SimCharacter, int>? Cleansed;

    public static int Stacks(SimCharacter member) => member.FindStatus(StatusId.ThermalLow)?.Stacks ?? 0;

    public void AddStack(SimCharacter member)
    {
        member.AddStatus(StatusId.ThermalLow, stacks: 1);
        if (InShield(member)) Cleanse(member);
    }

    public void SetStacks(SimCharacter member, int stacks)
    {
        member.RemoveStatus(StatusId.ThermalLow);
        if (stacks > 0) member.AddStatus(StatusId.ThermalLow, stacks: stacks, overrideStacks: true);
    }

    public int Cleanse(SimCharacter member)
    {
        var stacks = Stacks(member);
        if (stacks == 0) return 0;
        member.RemoveStatus(StatusId.ThermalLow);
        var helper = helpers[nextHelper++ % helpers.Length];
        helper?.SetPosition(member.Position);
        helper?.Cast(UwuActions.SuperCyclone(stacks));
        DiagnosticLog.Info($"[UwuThermalLow] {(member as ISimPartyMember)?.Role} cleanses {stacks} stack(s).");
        Cleansed?.Invoke(member, stacks);
        return stacks;
    }

    public void RaiseShield(Vector3 at) => shield = UwuSpawn.Puddle(world, EObjId.SpinyShield, at);

    public void Tick()
    {
        if (shield == null) return;
        foreach (var member in world.Party.ActiveMembers().Where(m => m.IsAlive() && Stacks(m) > 0 && InShield(m)).ToList())
            Cleanse(member);
    }

    private bool InShield(SimCharacter member)
        => shield != null && Vector2.Distance(new(member.Position.X, member.Position.Z), new(shield.Position.X, shield.Position.Z)) <= SpinyShieldRadius;

    public void Despawn()
    {
        shield?.Despawn();
        shield = null;
    }
}
