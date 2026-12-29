using System.Collections.Generic;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game;

internal static class NativeActorReadiness
{
    public static bool Check(IEnumerable<SimEnemy?> actors, string stage)
    {
        var ready = true;
        foreach (var actor in actors)
        {
            var reason = actor is null ? "spawn returned null"
                : actor.PacketSpawnFailed ? "packet registration failed"
                : actor.PacketSpawnPending ? "packet registration pending"
                : actor.Proxy is not { Exists: true } ? "actor not registered"
                : actor.SpawnConfig.Visibility != SpawnVisibility.InvisibleHelper && (!actor.Proxy.HasDrawObject || !actor.Proxy.HasLoadedModel) ? "visible model not loaded"
                : null;
            if (reason is null)
            {
                // The client itself hides the model of a large boss for a while and shows it again
                // on its own; the actor is complete, so this never stops a run.
                if (actor is { SpawnConfig.Visibility: SpawnVisibility.Visible, ModelHidden: false, DrawObjectHidden: false, Proxy.IsDrawObjectVisible: false })
                    DiagnosticLog.Info($"[{stage}] the client is not drawing a loaded model: entity=0x{actor.EntityId:X} base={actor.SpawnConfig.BNpcBaseId}.");
                continue;
            }
            ready = false;
            DiagnosticLog.Warn($"[{stage}] {reason}: entity=0x{actor?.EntityId:X} base={actor?.SpawnConfig.BNpcBaseId} name={actor?.SpawnConfig.NameId} visibility={actor?.SpawnConfig.Visibility} layout=0x{actor?.SpawnConfig.LayoutId:X}.");
        }
        return ready;
    }
}
