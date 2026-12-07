using System;
using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Core.Game.Learn;

public sealed record LearnAssistOptions(bool PauseOnNewDebuffs, bool SlowMotion);

// Learn Mode's pacing: pauses once the seat's new debuffs are on screen, so the player can read them,
// and runs the client in slow motion while the player is still on the way to a spot that is due soon.
// Slow motion slows the player too, so it buys thinking time, never extra reach.
public sealed class LearnAssist(PlayerGuidance guidance, Func<LearnSheet?> sheet, LearnAssistOptions options)
{
    public const float SlowSpeed = 0.5f;
    // Long enough for the new icons to show on the HUD.
    public const float PauseDelay = 0.3f;
    // No pause this close to a deadline: the player is mid-dash.
    public const float ActingWindow = 2f;
    // How far ahead of a deadline slow motion starts.
    public const float SlowLead = 5f;
    private const float RampPerSecond = 3f;

    private readonly HashSet<float> pausedFor = [];
    private readonly HashSet<GuidanceStep> reached = [];

    public LearnAssistOptions Options => options;
    public float Speed { get; private set; } = 1f;

    // The rows the last auto-pause stopped for, until the run resumes.
    public IReadOnlyList<LearnSheetRow> PausedForRows { get; private set; } = [];

    // True when the run should pause now for newly handed-out debuffs.
    public bool ShouldPause(float now)
    {
        if (!options.PauseOnNewDebuffs || sheet() is not { } current) return false;
        var started = float.IsNaN(guidance.StartedAt) ? now : guidance.StartedAt;
        var fresh = current.Rows.Where(r => r.GivenAt >= started && r.GivenAt + PauseDelay <= now && !pausedFor.Contains(r.GivenAt)).ToArray();
        if (fresh.Length == 0) return false;
        foreach (var row in fresh) pausedFor.Add(row.GivenAt);
        if (DueWithin(now, ActingWindow)) return false;
        var latest = fresh.Max(r => r.GivenAt);
        PausedForRows = current.Rows.Where(r => r.GivenAt == latest).ToArray();
        return true;
    }

    public void OnResumed() => PausedForRows = [];

    public void Tick(float now, float deltaSeconds)
    {
        foreach (var step in guidance.Steps)
            if (step.IsOpen && step.Reached) reached.Add(step);
        var target = options.SlowMotion && OnTheWay(now) ? SlowSpeed : 1f;
        var change = RampPerSecond * MathF.Max(0f, deltaSeconds);
        Speed = Speed < target ? MathF.Min(target, Speed + change) : MathF.Max(target, Speed - change);
    }

    private bool OnTheWay(float now) => guidance.Steps.Any(s =>
        s.IsOpen && !reached.Contains(s) && s.IssuedAt <= now && s.Deadline is { } due
        && now >= due - SlowLead && now <= due + PlayerGuidance.LateGraceSeconds);

    private bool DueWithin(float now, float seconds) => guidance.Steps.Any(s =>
        s.IsOpen && s.Deadline is { } due && due >= now && due - now < seconds);
}
