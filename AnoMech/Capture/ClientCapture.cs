using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Numerics;
using System.Text;
using System.Text.Json;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Hooking;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.System.Resource;
using FFXIVClientStructs.FFXIV.Client.System.Resource.Handle;
using InteropGenerator.Runtime;
using AnoMech.Core.Native.Implementations;
using CSFramework = FFXIVClientStructs.FFXIV.Client.System.Framework.Framework;

namespace AnoMech.Capture;

// Records what the game client shows into a gzipped JSON-lines file, for building FluffySimWeb:
// every object it draws (spawn, model, movement, casts, statuses, tethers, visibility), every
// action effect it resolves, and every game file it loads (models, VFX, timelines, textures,
// sounds). It reads the client and changes nothing; it sends nothing to the server. Players are
// written by entity id only, never by name.
//
// Lines: {"k":"header",...} first, then {"t":<seconds since start>,"k":<kind>,...}. Kinds:
// file, spawn, despawn, move, cast, castEnd, status (on true/false), tether (on true/false),
// visible, hp, effect, weather, arena (a full arena snapshot, as /fluffysim snapshot writes it:
// at the start, whenever a map-effect slot or festival changes, and at the end), scenario
// (FluffySim's clock, during a dump run), note.
internal sealed unsafe class ClientCapture : IDisposable
{
    private const double MoveIntervalSeconds = 0.1;
    private const float MoveEpsilon = 0.05f;
    private const float TurnEpsilon = 0.02f;

    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly GZipStream stream;
    private readonly ConcurrentQueue<(double Time, string Path)> loads = new();
    private readonly ConcurrentQueue<(double Time, string Line)> effects = new();
    private readonly HashSet<string> seenFiles = new(StringComparer.Ordinal);
    private readonly Dictionary<uint, Actor> actors = new();
    private readonly Hook<ResourceManager.Delegates.GetResourceSync>? syncHook;
    private readonly Hook<ResourceManager.Delegates.GetResourceAsync>? asyncHook;
    private readonly Hook<ActionEffectHandler.Delegates.Receive>? effectHook;
    private byte weather;
    private bool disposed;
    private string? arenaKey;
    private int arenaSnapshots;
    private double arenaAt;

    // A layer switched without a map-effect or festival change still shows up within this long.
    private const double ArenaRefreshSeconds = 10;

    public string Path { get; }
    public int Lines { get; private set; }
    public int Files => seenFiles.Count;

    private sealed class Actor
    {
        public Vector3 Position;
        public float Rotation;
        public double MovedAt;
        public uint CastAction;
        public uint Hp;
        public bool Visible;
        public bool Targetable;
        public readonly HashSet<(uint Status, uint Source)> Statuses = [];
        public readonly ushort[] Tethers = new ushort[VfxTetherSlots];
        public readonly ulong[] TetherTargets = new ulong[VfxTetherSlots];
    }

    private const int VfxTetherSlots = 4;

    public ClientCapture(string kind, string label, IReadOnlyDictionary<string, object?> header)
    {
        var dir = System.IO.Path.Combine(Plugin.PluginInterface.ConfigDirectory.FullName, "captures");
        Directory.CreateDirectory(dir);
        Path = System.IO.Path.Combine(dir, $"{kind}-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Sanitize(label)}.jsonl.gz");
        stream = new GZipStream(File.Create(Path), CompressionLevel.Optimal);

        var fields = new Dictionary<string, object?>(header)
        {
            ["k"] = "header",
            ["format"] = 1,
            ["kind"] = kind,
            ["label"] = label,
            ["startedUtc"] = DateTime.UtcNow.ToString("o"),
            ["gameVersion"] = CSFramework.Instance() != null ? CSFramework.Instance()->GameVersionString : null,
            ["plugin"] = Plugin.PluginInterface.Manifest.AssemblyVersion?.ToString(),
            ["territory"] = Plugin.ClientState.TerritoryType,
            ["dutyRecorderPlayback"] = Plugin.Condition[ConditionFlag.DutyRecorderPlayback],
        };
        WriteLine(JsonSerializer.Serialize(fields));

        // Each hook is optional: a capture without file loads or effects still has the objects.
        try
        {
            syncHook = Plugin.GameInterop.HookFromAddress<ResourceManager.Delegates.GetResourceSync>(ResourceManager.Addresses.GetResourceSync.Value, OnGetResourceSync);
            asyncHook = Plugin.GameInterop.HookFromAddress<ResourceManager.Delegates.GetResourceAsync>(ResourceManager.Addresses.GetResourceAsync.Value, OnGetResourceAsync);
            syncHook.Enable();
            asyncHook.Enable();
        }
        catch (Exception e) { Note($"file loads not recorded: {e.Message}"); }
        try
        {
            effectHook = Plugin.GameInterop.HookFromAddress<ActionEffectHandler.Delegates.Receive>(ActionEffectHandler.Addresses.Receive.Value, OnActionEffect);
            effectHook.Enable();
        }
        catch (Exception e) { Note($"action effects not recorded: {e.Message}"); }
    }

    public double Elapsed => clock.Elapsed.TotalSeconds;

    // On the framework thread, once per frame.
    public void Tick(float? scenarioTime = null)
    {
        if (disposed) return;
        var now = Elapsed;
        while (loads.TryDequeue(out var load))
            if (seenFiles.Add(load.Path)) Event(load.Time, "file", w => w.WriteString("path", load.Path));
        while (effects.TryDequeue(out var effect)) WriteLine(effect.Line);
        if (scenarioTime is { } st) Event(now, "scenario", w => w.WriteNumber("st", MathF.Round(st, 3)), throttleKey: "scenario");

        var weatherManager = WeatherManager.Instance();
        if (weatherManager != null && weatherManager->WeatherId != weather)
        {
            weather = weatherManager->WeatherId;
            Event(now, "weather", w => w.WriteNumber("id", weather));
        }

        ObserveArena(now, force: false);

        var present = new HashSet<uint>();
        foreach (var obj in Plugin.ObjectTable)
        {
            if (obj.EntityId is 0 or 0xE0000000) continue;
            present.Add(obj.EntityId);
            Observe(now, obj);
        }
        foreach (var gone in new List<uint>(actors.Keys))
        {
            if (present.Contains(gone)) continue;
            actors.Remove(gone);
            Event(now, "despawn", w => w.WriteNumber("id", gone));
        }
    }

    private void Observe(double now, IGameObject obj)
    {
        var native = (GameObject*)obj.Address;
        var id = obj.EntityId;
        if (!actors.TryGetValue(id, out var actor))
        {
            actor = new Actor { Position = obj.Position, Rotation = obj.Rotation, MovedAt = now };
            actors[id] = actor;
            Event(now, "spawn", w =>
            {
                w.WriteNumber("id", id);
                w.WriteString("objectKind", obj.ObjectKind.ToString());
                w.WriteNumber("subKind", obj.SubKind);
                w.WriteNumber("baseId", obj.BaseId);
                w.WriteNumber("layoutId", native->LayoutId);
                if (obj is IBattleNpc npc) w.WriteNumber("nameId", npc.NameId);
                if (obj.ObjectKind == Dalamud.Game.ClientState.Objects.Enums.ObjectKind.Pc) w.WriteBoolean("pc", true);
                else w.WriteString("name", obj.Name.TextValue);
                if (native->IsCharacter())
                {
                    var chara = (Character*)native;
                    w.WriteNumber("modelChara", chara->ModelContainer.ModelCharaId);
                    w.WriteNumber("modelSkeleton", chara->ModelContainer.ModelSkeletonId);
                    w.WriteNumber("scale", chara->CharacterData.ModelScale);
                    w.WriteNumber("classJob", chara->CharacterData.ClassJob);
                }
                w.WriteNumber("hitbox", obj.HitboxRadius);
                WritePose(w, obj.Position, obj.Rotation);
            });
        }
        else if ((Vector3.Distance(actor.Position, obj.Position) > MoveEpsilon || MathF.Abs(actor.Rotation - obj.Rotation) > TurnEpsilon)
                 && now - actor.MovedAt >= MoveIntervalSeconds)
        {
            actor.Position = obj.Position;
            actor.Rotation = obj.Rotation;
            actor.MovedAt = now;
            Event(now, "move", w => { w.WriteNumber("id", id); WritePose(w, obj.Position, obj.Rotation); });
        }

        var visible = native->RenderFlags == 0;
        var targetable = obj.IsTargetable;
        if (visible != actor.Visible || targetable != actor.Targetable)
        {
            actor.Visible = visible;
            actor.Targetable = targetable;
            Event(now, "visible", w => { w.WriteNumber("id", id); w.WriteBoolean("visible", visible); w.WriteBoolean("targetable", targetable); });
        }

        if (!native->IsCharacter()) return;
        var character = (Character*)native;
        if (obj is IBattleChara battle) ObserveBattle(now, id, actor, battle);
        ObserveTethers(now, id, actor, character);
    }

    private void ObserveBattle(double now, uint id, Actor actor, IBattleChara battle)
    {
        var castAction = battle.IsCasting ? battle.CastActionId : 0;
        if (castAction != actor.CastAction)
        {
            if (actor.CastAction != 0) Event(now, "castEnd", w => { w.WriteNumber("id", id); w.WriteNumber("action", actor.CastAction); });
            actor.CastAction = castAction;
            if (castAction != 0)
            {
                var info = ((BattleChara*)battle.Address)->GetCastInfo();
                Event(now, "cast", w =>
                {
                    w.WriteNumber("id", id);
                    w.WriteNumber("action", castAction);
                    w.WriteNumber("actionType", (int)battle.CastActionType);
                    w.WriteNumber("total", battle.TotalCastTime);
                    w.WriteNumber("target", battle.CastTargetObjectId);
                    if (info != null)
                    {
                        w.WriteNumber("rot", info->Rotation);
                        WriteVector(w, "loc", info->TargetLocation);
                    }
                });
            }
        }

        if (battle.CurrentHp != actor.Hp)
        {
            actor.Hp = battle.CurrentHp;
            Event(now, "hp", w => { w.WriteNumber("id", id); w.WriteNumber("hp", battle.CurrentHp); w.WriteNumber("max", battle.MaxHp); });
        }

        var current = new HashSet<(uint, uint)>();
        foreach (var status in battle.StatusList)
        {
            if (status.StatusId == 0) continue;
            var key = (status.StatusId, status.SourceId);
            current.Add(key);
            if (actor.Statuses.Contains(key)) continue;
            Event(now, "status", w =>
            {
                w.WriteNumber("id", id); w.WriteNumber("status", status.StatusId); w.WriteBoolean("on", true);
                w.WriteNumber("param", status.Param); w.WriteNumber("remaining", status.RemainingTime); w.WriteNumber("source", status.SourceId);
            });
        }
        foreach (var lost in actor.Statuses)
            if (!current.Contains(lost))
                Event(now, "status", w => { w.WriteNumber("id", id); w.WriteNumber("status", lost.Status); w.WriteBoolean("on", false); w.WriteNumber("source", lost.Source); });
        actor.Statuses.Clear();
        actor.Statuses.UnionWith(current);
    }

    private void ObserveTethers(double now, uint id, Actor actor, Character* character)
    {
        var tethers = character->Vfx.Tethers;
        for (var slot = 0; slot < Math.Min(tethers.Length, VfxTetherSlots); ++slot)
        {
            var tether = tethers[slot];
            var target = (ulong)tether.TargetId;
            if (tether.Id == actor.Tethers[slot] && target == actor.TetherTargets[slot]) continue;
            var (oldId, oldTarget) = (actor.Tethers[slot], actor.TetherTargets[slot]);
            actor.Tethers[slot] = tether.Id;
            actor.TetherTargets[slot] = target;
            var s = slot;
            if (oldId != 0) Event(now, "tether", w => { w.WriteNumber("id", id); w.WriteNumber("slot", s); w.WriteNumber("tether", oldId); w.WriteNumber("target", oldTarget); w.WriteBoolean("on", false); });
            if (tether.Id != 0) Event(now, "tether", w => { w.WriteNumber("id", id); w.WriteNumber("slot", s); w.WriteNumber("tether", tether.Id); w.WriteNumber("target", target); w.WriteBoolean("on", true); });
        }
    }

    private void ObserveArena(double now, bool force)
    {
        var key = ArenaSnapshot.StateKey();
        if (key == null || (key == arenaKey && !force && now - arenaAt < ArenaRefreshSeconds)) return;
        object document;
        try { document = ArenaSnapshot.Capture($"capture-{arenaSnapshots}"); }
        catch (InvalidOperationException) { return; }
        arenaKey = key;
        arenaAt = now;
        arenaSnapshots++;
        Event(now, "arena", w =>
        {
            w.WriteString("key", key);
            w.WritePropertyName("snapshot");
            JsonSerializer.Serialize(w, document);
        });
    }

    public void Note(string text) => Event(Elapsed, "note", w => w.WriteString("text", text));

    // ── Hooks: run on the game's threads; they only queue. ────────────────────────────────

    private ResourceHandle* OnGetResourceSync(ResourceManager* self, ResourceCategory* category, uint* type, uint* hash, CStringPointer path, void* parameters, void* unknown, uint unknown2)
    {
        Queue(path);
        return syncHook!.Original(self, category, type, hash, path, parameters, unknown, unknown2);
    }

    private ResourceHandle* OnGetResourceAsync(ResourceManager* self, ResourceCategory* category, uint* type, uint* hash, CStringPointer path, void* parameters, bool isUnknown, void* unknown, uint unknown2)
    {
        Queue(path);
        return asyncHook!.Original(self, category, type, hash, path, parameters, isUnknown, unknown, unknown2);
    }

    private void Queue(CStringPointer path)
    {
        try
        {
            if (!disposed && path.HasValue) loads.Enqueue((Elapsed, path.ToString()));
        }
        catch { /* never let a capture take a resource load down */ }
    }

    private void OnActionEffect(uint casterId, Character* caster, Vector3* position, ActionEffectHandler.Header* header,
        ActionEffectHandler.TargetEffects* targets, GameObjectId* targetIds)
    {
        try
        {
            if (!disposed && header != null) effects.Enqueue((Elapsed, EffectLine(casterId, position, header, targets, targetIds)));
        }
        catch { /* as above */ }
        effectHook!.Original(casterId, caster, position, header, targets, targetIds);
    }

    private string EffectLine(uint casterId, Vector3* position, ActionEffectHandler.Header* header, ActionEffectHandler.TargetEffects* targets, GameObjectId* targetIds)
    {
        using var buffer = new MemoryStream();
        using (var w = new Utf8JsonWriter(buffer))
        {
            w.WriteStartObject();
            w.WriteNumber("t", Math.Round(Elapsed, 3));
            w.WriteString("k", "effect");
            w.WriteNumber("id", casterId);
            w.WriteNumber("action", header->ActionId);
            w.WriteNumber("actionType", header->ActionType);
            w.WriteNumber("spellId", header->SpellId);
            w.WriteNumber("variation", header->AnimationVariation);
            w.WriteNumber("animationTarget", (ulong)header->AnimationTargetId);
            w.WriteNumber("rot", header->RotationInt / 65535f * MathF.Tau - MathF.PI);
            if (position != null) WriteVector(w, "pos", *position);
            w.WriteStartArray("targets");
            for (var i = 0; i < header->NumTargets && targets != null && targetIds != null; ++i)
            {
                w.WriteStartObject();
                w.WriteNumber("id", (ulong)targetIds[i]);
                w.WriteStartArray("effects");
                foreach (var e in targets[i].Effects)
                {
                    if (e.Type == 0) continue;
                    w.WriteStartArray();
                    w.WriteNumberValue(e.Type); w.WriteNumberValue(e.Param0); w.WriteNumberValue(e.Param1);
                    w.WriteNumberValue(e.Param2); w.WriteNumberValue(e.Param3); w.WriteNumberValue(e.Param4); w.WriteNumberValue(e.Value);
                    w.WriteEndArray();
                }
                w.WriteEndArray();
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    // ── Writing ──────────────────────────────────────────────────────────────────────────

    private readonly Dictionary<string, double> throttled = new();

    private void Event(double time, string kind, Action<Utf8JsonWriter> fields, string? throttleKey = null)
    {
        if (disposed) return;
        if (throttleKey != null)
        {
            if (throttled.TryGetValue(throttleKey, out var last) && time - last < 1) return;
            throttled[throttleKey] = time;
        }
        using var buffer = new MemoryStream();
        using (var w = new Utf8JsonWriter(buffer))
        {
            w.WriteStartObject();
            w.WriteNumber("t", Math.Round(time, 3));
            w.WriteString("k", kind);
            fields(w);
            w.WriteEndObject();
        }
        WriteLine(Encoding.UTF8.GetString(buffer.ToArray()));
    }

    private void WriteLine(string line)
    {
        var bytes = Encoding.UTF8.GetBytes(line + "\n");
        stream.Write(bytes);
        Lines++;
    }

    private static void WritePose(Utf8JsonWriter w, Vector3 p, float rotation)
    {
        WriteVector(w, "pos", p);
        w.WriteNumber("rot", MathF.Round(rotation, 3));
    }

    private static void WriteVector(Utf8JsonWriter w, string name, Vector3 p)
    {
        w.WriteStartArray(name);
        w.WriteNumberValue(MathF.Round(p.X, 3)); w.WriteNumberValue(MathF.Round(p.Y, 3)); w.WriteNumberValue(MathF.Round(p.Z, 3));
        w.WriteEndArray();
    }

    private static string Sanitize(string label)
    {
        var builder = new StringBuilder();
        foreach (var c in label)
            builder.Append(char.IsAsciiLetterOrDigit(c) || c is '-' or '_' ? c : '_');
        var text = builder.ToString();
        return text.Length == 0 ? "capture" : text[..Math.Min(text.Length, 48)];
    }

    public void Dispose()
    {
        if (disposed) return;
        // Hooks first, so nothing queues into a closed file; then the last of the queues.
        syncHook?.Dispose();
        asyncHook?.Dispose();
        effectHook?.Dispose();
        Tick();
        ObserveArena(Elapsed, force: true);
        disposed = true;
        stream.Dispose();
    }
}
