using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace TheLastGate.State;

// MyV2's Help window pages (the server's help.c): each comes as SV_HELP pieces, and a text longer than one packet
// comes in parts that are joined. An item row's pictures and stat lines come before its cells.
public enum HelpPieceKind
{
    Start = 0,
    Heading = 1,
    Cell = 2,
    Line = 3,
    SubTab = 4,
    Picture = 5,
    Stat = 6,
    End = 255,
}

public enum HelpPageNumber
{
    Commands = 1,
    Quests = 2,
    Quest = 3,
    Areas = 4,
    KillQuests = 5,
    Ranks = 6,
    Who = 7,
    Armor = 8,
    Weapons = 9,
    Rings = 10,
    Belts = 11,
    SpecialItems = 12,
    Amulets = 13,
}

public enum WeaponList
{
    Daggers = 0,
    Swords = 1,
    TwoHanded = 2,
    Axes = 3,
    Greataxes = 4,
    Staffs = 5,
}

public sealed record HelpHeading(string Text, bool RightAligned, float Width);

public sealed record HelpPicture(int Sprite, string Caption, string Value);

public sealed record HelpStat(string Label, string Value, int Font);

public sealed record HelpRow(
    int Font,
    IReadOnlyList<string> Cells,
    IReadOnlyList<HelpPicture> Pictures,
    IReadOnlyList<HelpStat> Needs,
    IReadOnlyList<HelpStat> Gives)
{
    public HelpRow(int font, IReadOnlyList<string> cells)
        : this(font, cells, [], [], [])
    {
    }
}

public sealed record HelpLine(int Font, string Text);

// A sub-tab the page offers: asking for the page with its argument shows it.
public sealed record HelpSubTab(int Argument, string Name);

public sealed record HelpPage(
    int Argument,
    IReadOnlyList<HelpHeading> Headings,
    IReadOnlyList<HelpRow> Rows,
    IReadOnlyList<HelpLine> Lines,
    IReadOnlyList<HelpSubTab> SubTabs);

public sealed class HelpPages
{
    public const int AllQuests = 1;
    public const int QuestOfAll = 0x8000;

    // A heading's row is its column's width in tenths; 0 leaves the width to the client.
    private const float HeadingWidthUnits = 10f;
    private const char FieldSeparator = '\t';
    private const int GivesGroup = 1;
    private readonly List<(string Text, bool Right, float Width)> headings = [];
    private readonly List<(int Font, string Text)> lines = [];

    private readonly Dictionary<int, HelpPage> pages = [];
    private readonly List<IncomingRow> rows = [];
    private readonly List<(int Argument, string Name)> subTabs = [];
    private int incomingArgument;

    public event Action<HelpPageNumber>? PageArrived;

    public HelpPage? Page(HelpPageNumber number) => pages.GetValueOrDefault((int)number);

    internal void Receive(int page, HelpPieceKind kind, int row, int column, int font, int part, string text)
    {
        switch (kind)
        {
            case HelpPieceKind.Start:
                incomingArgument = row;
                headings.Clear();
                rows.Clear();
                lines.Clear();
                subTabs.Clear();
                break;
            case HelpPieceKind.Heading:
                while (headings.Count <= column)
                {
                    headings.Add(("", false, 0));
                }

                headings[column] = (Joined(headings[column].Text, part, text), font != 0, row / HeadingWidthUnits);
                break;
            case HelpPieceKind.Cell:
                var cells = Row(row).Cells;
                while (cells.Count <= column)
                {
                    cells.Add("");
                }

                cells[column] = Joined(cells[column], part, text);
                Row(row).Font = font;
                break;
            case HelpPieceKind.Picture:
                var pictures = Row(row).Pictures;
                while (pictures.Count <= column)
                {
                    pictures.Add("");
                }

                pictures[column] = Joined(pictures[column], part, text);
                break;
            case HelpPieceKind.Stat:
                var stats = column == GivesGroup ? Row(row).Gives : Row(row).Needs;
                if (part == 0)
                {
                    stats.Add((text, font));
                }
                else if (stats.Count > 0)
                {
                    stats[^1] = (stats[^1].Text + text, stats[^1].Font);
                }

                break;
            case HelpPieceKind.Line:
                while (lines.Count <= row)
                {
                    lines.Add((font, ""));
                }

                lines[row] = (font, Joined(lines[row].Text, part, text));
                break;
            case HelpPieceKind.SubTab:
                if (part == 0)
                {
                    subTabs.Add((row, text));
                }
                else
                {
                    subTabs[^1] = (row, subTabs[^1].Name + text);
                }

                break;
            case HelpPieceKind.End:
                pages[page] = new HelpPage(
                    incomingArgument,
                    headings.Select(heading => new HelpHeading(heading.Text, heading.Right, heading.Width)).ToArray(),
                    rows.Select(shown => shown.Finished()).ToArray(),
                    lines.Select(line => new HelpLine(line.Font, line.Text)).ToArray(),
                    subTabs.Select(subTab => new HelpSubTab(subTab.Argument, subTab.Name)).ToArray());
                PageArrived?.Invoke((HelpPageNumber)page);
                break;
        }
    }

    private static string Joined(string before, int part, string text) => part == 0 ? text : before + text;

    private IncomingRow Row(int row)
    {
        while (rows.Count <= row)
        {
            rows.Add(new IncomingRow());
        }

        return rows[row];
    }

    private static string[] Fields(string text, int count)
    {
        var fields = text.Split(FieldSeparator);
        return Enumerable.Range(0, count).Select(index => index < fields.Length ? fields[index] : "").ToArray();
    }

    private sealed class IncomingRow
    {
        public int Font { get; set; }

        public List<string> Cells { get; } = [];

        public List<string> Pictures { get; } = [];

        public List<(string Text, int Font)> Needs { get; } = [];

        public List<(string Text, int Font)> Gives { get; } = [];

        public HelpRow Finished() =>
            new(
                Font,
                Cells.ToArray(),
                Pictures.Where(picture => picture != "").Select(Picture).ToArray(),
                Needs.Select(Stat).ToArray(),
                Gives.Select(Stat).ToArray());

        private static HelpPicture Picture(string text)
        {
            var fields = Fields(text, 3);
            return new HelpPicture(
                int.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out var sprite) ? sprite : 0,
                fields[1],
                fields[2]);
        }

        private static HelpStat Stat((string Text, int Font) line)
        {
            var fields = Fields(line.Text, 2);
            return new HelpStat(fields[0], fields[1], line.Font);
        }
    }
}
