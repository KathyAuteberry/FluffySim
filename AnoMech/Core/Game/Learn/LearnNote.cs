using System.Collections.Generic;

namespace AnoMech.Core.Game.Learn;

// Something on screen the player has to decode, such as a boss's spoken line, explained in plain
// words. Learn Mode pauses on it like on new debuffs and shows it in the panel until Until.
public sealed record LearnNote(float At, float Until, string Title, IReadOnlyList<string> Lines);
