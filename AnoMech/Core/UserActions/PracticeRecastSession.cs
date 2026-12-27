using System;
using System.Collections.Generic;

namespace AnoMech.Core.UserActions;

internal readonly record struct LocalRecast(bool Active, uint ActionId, float Elapsed, float Total)
{
    public LocalRecast After(double seconds)
    {
        if (!Active) return this;
        var elapsed = Math.Min(Total, Elapsed + (float)Math.Max(0, seconds));
        return this with { Active = elapsed < Total, Elapsed = elapsed };
    }
}

internal interface IPracticeRecastStore
{
    IEnumerable<int> Groups { get; }
    int Group(uint action);
    LocalRecast? Read(int group);
    void Write(int group, LocalRecast value);
}

internal sealed class PracticeRecastSession(IPracticeRecastStore store, Func<bool> isolated, Func<double> seconds)
{
    private readonly Dictionary<int, LocalRecast> original = new();
    private readonly HashSet<int> changed = new();
    private readonly Dictionary<int, LocalRecast> paused = new();
    private bool suspended;
    private readonly Dictionary<int, double> capturedAt = new();
    public bool Captured { get; private set; }
    public static readonly uint[] Actions = [3, 30, 43, 3638, 16152, 7548, 7559,
        36920, 3540, 22, 36923, 7388, 40, 36927, 16471, 3634, 36935, 16160, 16140, 7531, 7535, 17, 44, 3636, 16148, 3542, 25746, 7382, 3551, 25751, 16464, 7393, 25754, 16161, 25758, 7538, 7551, 7533];

    public void Capture()
    {
        if (Captured) throw new InvalidOperationException("Recast session already captured");
        if (!isolated()) return;
        original.Clear();
        capturedAt.Clear();
        changed.Clear();
        foreach (var group in store.Groups) TryOwn(group);
        Captured = true;
    }

    private LocalRecast? TryOwn(int group)
    {
        if (group < 0 || store.Read(group) is not { } value) return null;
        if (original.TryAdd(group, value)) capturedAt.Add(group, seconds());
        return value;
    }

    public void ForgetPause()
    {
        suspended = false;
        paused.Clear();
    }

    public void SetPaused(bool value)
    {
        if (!Captured || !isolated() || value == suspended) return;
        if (value)
        {
            paused.Clear();
            foreach (var group in changed)
                paused.Add(group, store.Read(group) ?? throw new InvalidOperationException("Owned recast unavailable at pause"));
            suspended = true;
        }
        else
        {
            foreach (var (group, record) in paused) store.Write(group, record);
            ForgetPause();
        }
    }

    public void Track(uint action)
    {
        if (!Captured || !isolated() || Array.IndexOf(Actions, action) < 0) return;
        var group = store.Group(action);
        if (original.ContainsKey(group)) changed.Add(group);
    }

    public bool Reset(uint action)
    {
        if (!Captured || !isolated() || Array.IndexOf(Actions, action) < 0) return false;
        var group = store.Group(action);
        if (TryOwn(group) is not { } value) return false;
        // Shared groups must not clear a cooldown belonging to an unrelated action.
        if (value.ActionId != 0 && Array.IndexOf(Actions, value.ActionId) < 0) return false;
        changed.Add(group);
        store.Write(group, value with { Active = false, Elapsed = value.Total });
        return true;
    }

    public bool ResetAll()
    {
        if (!Captured || !isolated()) return false;
        foreach (var group in store.Groups)
        {
            if (TryOwn(group) is not { } value) continue;
            changed.Add(group);
            if (value.Active) store.Write(group, value with { Active = false, Elapsed = value.Total });
        }
        return true;
    }

    public void Restore()
    {
        if (!Captured) return;
        if (!isolated()) throw new InvalidOperationException("Cannot restore recasts without the firewall");
        foreach (var group in changed) store.Write(group, original[group].After(seconds() - capturedAt[group]));
        changed.Clear();
        original.Clear();
        capturedAt.Clear();
        ForgetPause();
        Captured = false;
    }
}
