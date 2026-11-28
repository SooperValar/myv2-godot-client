using System.Collections.Generic;
using Godot;

namespace TheLastGate.Hud;

public enum CellTone
{
    Normal,
    Dim,
    Positive,
    Negative,
    Zero,
    Blue,
    Label,
}

public sealed record TableColumn(string Header, float Width = 1, string? Group = null, bool LeftAligned = false);

public sealed record TableCell(string Text, CellTone Tone = CellTone.Normal);

public sealed record TableRow(IReadOnlyList<TableCell> Cells, Color? Swatch = null);
