using System.Collections.Generic;

namespace AnoMech.Core.Game.Learn;

// What the player has to remember for a mechanic and when it resolves, one row per thing. A row
// appears once its debuff is handed out (GivenAt) and comes to the front as ResolvesAt nears.
// Pauses: false for a row that needs no reading, so Learn Mode doesn't stop for it.
public sealed record LearnSheetRow(float GivenAt, float ResolvesAt, ushort StatusId, IReadOnlyList<string> Cells, bool Pauses = true);

// IconColumn: the cell the row's status icon is drawn in front of.
public sealed record LearnSheet(IReadOnlyList<string> Columns, IReadOnlyList<LearnSheetRow> Rows, int IconColumn = 1);
