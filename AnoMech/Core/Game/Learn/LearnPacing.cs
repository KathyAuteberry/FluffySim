using System.Collections.Generic;

namespace AnoMech.Core.Game.Learn;

// When Learn Mode pauses and slows a scenario down, in scenario time. Pauses: when debuffs are
// handed out (the pause comes LearnAssist.PauseDelay later); null takes them from the LearnSheet,
// which knows the player's seat. Slow motion runs inside each window; null slows down ahead of each
// guidance deadline instead.
public sealed record LearnPacing(IReadOnlyList<float>? Pauses, IReadOnlyList<LearnSlowWindow>? SlowWindows);

public sealed record LearnSlowWindow(float From, float To);
