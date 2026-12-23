using System;
using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Core.Game.Learn;

public sealed record LearnAssistOptions(bool PauseOnNewDebuffs, bool SlowMotion);

// Learn Mode's pacing: pauses once the seat's new debuffs or a LearnNote are on screen, so the player can read them,
// and runs the client in slow motion around the moments the player has to move. Slow motion slows the
// player too, so it buys thinking time, never extra reach. A scenario's LearnPacing names the moments;
// without one, the pauses follow its LearnSheet and slow motion each step that isn't a tether.
public sealed class LearnAssist(PlayerGuidance guidance, Func<LearnSheet?> sheet, Func<IReadOnlyList<LearnNote>> notes, LearnPacing? pacing,
    LearnAssistOptions options)
{
    public const float SlowSpeed = 0.5f;
    // Long enough for the new icons to show on the HUD.
    public const float PauseDelay = 0.3f;
    // No pause this close to a deadline: the player is mid-dash.
    public const float ActingWindow = 2f;
    // How far ahead of a deadline slow motion starts, without a LearnPacing.
    public const float SlowLead = 5f;
    // Real seconds a change of speed takes, eased out: most of it at once, settling at the end.
    public const float SlowingSeconds = 0.8f;
    public const float SpeedingUpSeconds = 0.6f;

    private readonly HashSet<float> pausedFor = [];
    private readonly HashSet<GuidanceStep> reached = [];
    private float easeFrom = 1f;
    private float target = 1f;
    private float easedFor;

    public LearnAssistOptions Options => options;
    public float Speed { get; private set; } = 1f;

    // Set by the last auto-pause until the run resumes, with the sheet rows and notes it stopped for.
    public bool AutoPaused { get; private set; }
    public IReadOnlyList<LearnSheetRow> PausedForRows { get; private set; } = [];
    public IReadOnlyList<LearnNote> PausedForNotes { get; private set; } = [];

    public IEnumerable<LearnNote> NotesShownAt(float now) => notes().Where(n => n.At <= now && now <= n.Until);

    // True when the run should pause now for newly handed-out debuffs.
    public bool ShouldPause(float now)
    {
        if (!options.PauseOnNewDebuffs) return false;
        var started = float.IsNaN(guidance.StartedAt) ? now : guidance.StartedAt;
        var due = PauseTimes().Where(t => t >= started && t + PauseDelay <= now && !pausedFor.Contains(t)).ToArray();
        if (due.Length == 0) return false;
        var previous = pausedFor.Where(t => t < due.Max()).DefaultIfEmpty(float.NegativeInfinity).Max();
        var acting = DueWithin(now, ActingWindow);
        // A note is the reason to stop, so it waits for the player to finish acting rather than being skipped.
        foreach (var time in due)
            if (!acting || !notes().Any(n => n.At == time && now < n.Until)) pausedFor.Add(time);
        if (acting) return false;
        var latest = due.Max();
        AutoPaused = true;
        PausedForRows = sheet()?.Rows.Where(r => r.Pauses && r.GivenAt > previous && r.GivenAt <= latest).ToArray() ?? [];
        PausedForNotes = notes().Where(n => n.At > previous && n.At <= latest).ToArray();
        return true;
    }

    public void OnResumed()
    {
        AutoPaused = false;
        PausedForRows = [];
        PausedForNotes = [];
    }

    private IEnumerable<float> PauseTimes()
        => (pacing?.Pauses ?? sheet()?.Rows.Where(r => r.Pauses).Select(r => r.GivenAt) ?? []).Concat(notes().Select(n => n.At)).Distinct();

    public void Tick(float now, float deltaSeconds)
    {
        foreach (var step in guidance.Steps)
            if (step.IsOpen && step.Reached) reached.Add(step);
        var wanted = options.SlowMotion && ShouldBeSlow(now) ? SlowSpeed : 1f;
        if (MathF.Abs(wanted - target) > 0.001f)
        {
            easeFrom = Speed;
            target = wanted;
            easedFor = 0f;
        }
        // The sim's delta is already scaled by the clock; the ease runs in real time.
        easedFor += MathF.Max(0f, deltaSeconds) / MathF.Max(Speed, 0.1f);
        var duration = target < easeFrom ? SlowingSeconds : SpeedingUpSeconds;
        Speed = easeFrom + (target - easeFrom) * EaseOut(easedFor / duration);
    }

    private static float EaseOut(float t)
    {
        var x = Math.Clamp(t, 0f, 1f);
        return 1f - (1f - x) * (1f - x) * (1f - x);
    }

    private bool ShouldBeSlow(float now) => pacing?.SlowWindows is { } windows
        ? windows.Any(w => now >= w.From && now <= w.To)
        : guidance.Steps.Any(s =>
            s.IsOpen && s.Kind is GuidanceKind.Stand or GuidanceKind.Follow && !reached.Contains(s) && s.IssuedAt <= now && s.Deadline is { } due
            && now >= due - SlowLead && now <= due + PlayerGuidance.LateGraceSeconds);

    private bool DueWithin(float now, float seconds) => guidance.Steps.Any(s =>
        s.IsOpen && s.Deadline is { } due && due >= now && due - now < seconds);
}
