using System.Collections.Generic;
using System.Linq;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Procedural;
using TheLastGate.State;

namespace TheLastGate.Hud;

public static class HelpItemCards
{
    private const int SpriteSize = 32;
    private const int PictureScale = 2;
    private const int NameWidth = 170;
    private const int StatColumnWidth = 210;
    private const int StatLabelWidth = 120;
    private const int StatValueWidth = 40;
    private const int LinesForOneColumn = 6;
    private const int GivesFont = 2;
    private const int WhileUsedFont = 3;

    public static bool HasPictures(HelpPage page) => page.Rows.Any(row => row.Pictures.Count > 0);

    public static IEnumerable<Control> Cards(HelpPage page)
    {
        foreach (var row in page.Rows)
        {
            if (row.Pictures.Count > 1)
            {
                yield return SetCard(row);
            }
            else if (row.Pictures.Count == 1)
            {
                yield return ItemCard(row);
            }
            else if (IsSection(row))
            {
                yield return Text(row.Cells[0], TextColour.Engraved);
            }
        }
    }

    private static bool IsSection(HelpRow row) =>
        row.Cells.Count > 0 && row.Cells[0] != "" && row.Cells.Skip(1).All(cell => cell == "");

    private static Control SetCard(HelpRow row)
    {
        var layout = new VBoxContainer();
        layout.AddThemeConstantOverride("separation", 6);

        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 12);
        top.AddChild(Text(Name(row), TextColour.Yellow, true));
        if (row.Needs.Count > 0)
        {
            top.AddChild(Text("Needs", TextColour.White));
        }

        foreach (var need in row.Needs)
        {
            top.AddChild(Text($"{need.Label} {need.Value}", TextColour.White));
        }

        layout.AddChild(top);

        var pieces = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        pieces.AddThemeConstantOverride("separation", 10);
        foreach (var picture in row.Pictures)
        {
            var piece = new VBoxContainer();
            piece.AddThemeConstantOverride("separation", 2);
            piece.AddChild(Cell(picture.Sprite));
            piece.AddChild(Centred(Text(picture.Caption, TextColour.White)));
            piece.AddChild(Centred(Text(picture.Value, TextColour.Green)));
            pieces.AddChild(piece);
        }

        layout.AddChild(pieces);
        foreach (var give in row.Gives)
        {
            var total = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
            total.AddThemeConstantOverride("separation", 8);
            total.AddChild(Text($"{give.Label}:", TextColour.White));
            total.AddChild(Text(give.Value, ValueColour(give.Font)));
            layout.AddChild(total);
        }

        return Card(layout, "GBG", 6);
    }

    private static Control ItemCard(HelpRow row)
    {
        var layout = new HBoxContainer();
        layout.AddThemeConstantOverride("separation", 14);
        layout.AddChild(Cell(row.Pictures[0].Sprite));
        var name = Text(Name(row), TextColour.Yellow);
        name.CustomMinimumSize = new Vector2(NameWidth, 0);
        name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        name.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        layout.AddChild(name);
        layout.AddChild(StatColumn("Needs", row.Needs, false));
        layout.AddChild(StatColumn("Gives", row.Gives, true));
        return Card(layout, "G", 5);
    }

    private static string Name(HelpRow row) => row.Cells.Count > 0 ? row.Cells[0] : "";

    private static Control StatColumn(string title, IReadOnlyList<HelpStat> stats, bool fills)
    {
        var column = new VBoxContainer
        {
            CustomMinimumSize = new Vector2(StatColumnWidth, 0),
            SizeFlagsHorizontal = fills ? Control.SizeFlags.ExpandFill : Control.SizeFlags.Fill,
        };
        column.AddThemeConstantOverride("separation", 2);
        column.AddChild(Text(title, TextColour.Dim));
        if (stats.Count == 0)
        {
            column.AddChild(Text("Nothing", TextColour.Grey));
            return column;
        }

        var grid = new GridContainer { Columns = stats.Count > LinesForOneColumn && fills ? 4 : 2 };
        grid.AddThemeConstantOverride("h_separation", 12);
        foreach (var stat in stats)
        {
            var label = Text(stat.Label, TextColour.White);
            label.CustomMinimumSize = new Vector2(StatLabelWidth, 0);
            grid.AddChild(label);
            var value = Text(stat.Value, ValueColour(stat.Font));
            value.HorizontalAlignment = HorizontalAlignment.Right;
            value.CustomMinimumSize = new Vector2(StatValueWidth, 0);
            grid.AddChild(value);
        }

        column.AddChild(grid);
        return column;
    }

    private static TextColour ValueColour(int font) => font switch
    {
        GivesFont => TextColour.Green,
        WhileUsedFont => TextColour.Blue,
        _ => TextColour.White,
    };

    private static ProceduralPanel Card(Control content, string profile, int padding)
    {
        var card = new ProceduralPanel { Fill = ProceduralFill.Blue, Profile = profile, Padding = padding };
        card.AddChild(content);
        return card;
    }

    private static Control Cell(int sprite)
    {
        var cell = new ProceduralPanel { Fill = ProceduralFill.Red, Profile = "GB", Padding = 2 };
        cell.AddChild(
            new ArchiveSprite
            {
                SpriteNumber = sprite,
                CustomMinimumSize = new Vector2(SpriteSize * PictureScale, SpriteSize * PictureScale),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            });
        return Centred(cell);
    }

    private static Control Centred(Control child)
    {
        var holder = new CenterContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkBegin };
        holder.AddChild(child);
        return holder;
    }

    private static HudLabel Text(string text, TextColour colour, bool fills = false) =>
        new()
        {
            Text = text,
            Colour = colour,
            SizeFlagsHorizontal = fills ? Control.SizeFlags.ExpandFill : Control.SizeFlags.Fill,
        };
}
