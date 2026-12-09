using TheLastGate.Net;
using TheLastGate.State;

namespace TheLastGate.Tests;

public class HelpPagesTests
{
    private const byte Commands = (byte)HelpPageNumber.Commands;
    private const int TextLength = 56;

    [Fact]
    public void Page_HoldsTheHeadingsRowsAndLinesOfAFinishedPage()
    {
        var state = new GameState();
        var processor = new TickProcessor(state);
        HelpPageNumber? arrived = null;
        state.HelpPages.PageArrived += number => arrived = number;

        processor.Process(Piece(HelpPieceKind.Start, 0, 0, 0, 0, ""));
        processor.Process(Piece(HelpPieceKind.Heading, 0, 0, 0, 0, "Command"));
        processor.Process(Piece(HelpPieceKind.Heading, 15, 1, 1, 0, "Exp"));
        processor.Process(Piece(HelpPieceKind.Cell, 0, 0, 2, 0, "#who"));
        processor.Process(Piece(HelpPieceKind.Cell, 0, 1, 2, 0, "who is online"));
        processor.Process(Piece(HelpPieceKind.Line, 0, 0, 3, 0, "Most commands are toggles."));
        Assert.Null(arrived);
        processor.Process(Piece(HelpPieceKind.End, 1, 0, 0, 0, ""));

        Assert.Equal(HelpPageNumber.Commands, arrived);
        var page = state.HelpPages.Page(HelpPageNumber.Commands)!;
        Assert.Equal([new HelpHeading("Command", false, 0), new HelpHeading("Exp", true, 1.5f)], page.Headings);
        Assert.Equal(2, page.Rows[0].Font);
        Assert.Equal(["#who", "who is online"], page.Rows[0].Cells);
        Assert.Equal(new HelpLine(3, "Most commands are toggles."), page.Lines[0]);
    }

    [Fact]
    public void Page_HoldsItsSubTabsInTheOrderTheyCame()
    {
        var state = new GameState();
        var processor = new TickProcessor(state);

        processor.Process(Piece(HelpPieceKind.Start, 1, 0, 0, 0, ""));
        processor.Process(Piece(HelpPieceKind.SubTab, 0, 0, 0, 0, "Attribute Rings"));
        processor.Process(Piece(HelpPieceKind.SubTab, 1, 0, 0, 0, "Skill Rings"));
        processor.Process(Piece(HelpPieceKind.End, 0, 0, 0, 0, ""));

        var page = state.HelpPages.Page(HelpPageNumber.Commands)!;
        Assert.Equal(1, page.Argument);
        Assert.Equal([new HelpSubTab(0, "Attribute Rings"), new HelpSubTab(1, "Skill Rings")], page.SubTabs);
    }

    [Fact]
    public void Page_JoinsTheTextOfALongCell()
    {
        var state = new GameState();
        var processor = new TickProcessor(state);
        var first = new string('a', TextLength);

        processor.Process(Piece(HelpPieceKind.Start, 0, 0, 0, 0, ""));
        processor.Process(Piece(HelpPieceKind.Cell, 0, 1, 1, 0, first));
        processor.Process(Piece(HelpPieceKind.Cell, 0, 1, 1, 1, "end"));
        processor.Process(Piece(HelpPieceKind.End, 1, 0, 0, 0, ""));

        Assert.Equal(first + "end", state.HelpPages.Page(HelpPageNumber.Commands)!.Rows[0].Cells[1]);
    }

    [Fact]
    public void Page_GivesARowItsPicturesAndStatLinesSentBeforeItsCells()
    {
        var state = new GameState();
        var processor = new TickProcessor(state);

        processor.Process(Piece(HelpPieceKind.Start, 0, 0, 0, 0, ""));
        processor.Process(Piece(HelpPieceKind.Picture, 0, 0, 0, 0, "1385\tHelmet\tAV 1"));
        processor.Process(Piece(HelpPieceKind.Picture, 0, 2, 0, 0, "1400\tArmor\tAV 1"));
        processor.Process(Piece(HelpPieceKind.Stat, 0, 0, 1, 0, "Agility\t12"));
        processor.Process(Piece(HelpPieceKind.Stat, 0, 1, 2, 0, "Full set, all 6 pieces\tAV 6"));
        processor.Process(Piece(HelpPieceKind.Stat, 0, 0, 1, 0, "Strength\t12"));
        processor.Process(Piece(HelpPieceKind.Cell, 0, 0, 1, 0, "Bronze"));
        processor.Process(Piece(HelpPieceKind.End, 1, 0, 0, 0, ""));

        var row = state.HelpPages.Page(HelpPageNumber.Commands)!.Rows[0];
        Assert.Equal(1, row.Font);
        Assert.Equal(["Bronze"], row.Cells);
        Assert.Equal([new HelpPicture(1385, "Helmet", "AV 1"), new HelpPicture(1400, "Armor", "AV 1")], row.Pictures);
        Assert.Equal([new HelpStat("Agility", "12", 1), new HelpStat("Strength", "12", 1)], row.Needs);
        Assert.Equal([new HelpStat("Full set, all 6 pieces", "AV 6", 2)], row.Gives);
    }

    [Fact]
    public void Page_JoinsTheTextOfALongStatLine()
    {
        var state = new GameState();
        var processor = new TickProcessor(state);
        var first = "Seyan'Du only: +4 WV a shrine of Kwai, up to\t15-";

        processor.Process(Piece(HelpPieceKind.Start, 0, 0, 0, 0, ""));
        processor.Process(Piece(HelpPieceKind.Stat, 0, 1, 3, 0, first));
        processor.Process(Piece(HelpPieceKind.Stat, 0, 1, 3, 1, "103"));
        processor.Process(Piece(HelpPieceKind.Cell, 0, 0, 1, 0, "Sword of Seyan'Du"));
        processor.Process(Piece(HelpPieceKind.End, 1, 0, 0, 0, ""));

        var stat = Assert.Single(state.HelpPages.Page(HelpPageNumber.Commands)!.Rows[0].Gives);
        Assert.Equal(new HelpStat("Seyan'Du only: +4 WV a shrine of Kwai, up to", "15-103", 3), stat);
    }

    [Fact]
    public void Page_LeavesARowWithoutPicturesAsATableRow()
    {
        var state = new GameState();
        var processor = new TickProcessor(state);

        processor.Process(Piece(HelpPieceKind.Start, 0, 0, 0, 0, ""));
        processor.Process(Piece(HelpPieceKind.Cell, 0, 0, 1, 0, "#who"));
        processor.Process(Piece(HelpPieceKind.End, 1, 0, 0, 0, ""));

        var row = state.HelpPages.Page(HelpPageNumber.Commands)!.Rows[0];
        Assert.Empty(row.Pictures);
        Assert.Empty(row.Needs);
        Assert.Empty(row.Gives);
    }

    [Fact]
    public void Page_StartsAgainWhenTheServerSendsItAgain()
    {
        var state = new GameState();
        var processor = new TickProcessor(state);

        processor.Process(Piece(HelpPieceKind.Start, 0, 0, 0, 0, ""));
        processor.Process(Piece(HelpPieceKind.Cell, 0, 0, 1, 0, "old"));
        processor.Process(Piece(HelpPieceKind.End, 1, 0, 0, 0, ""));
        processor.Process(Piece(HelpPieceKind.Start, 7, 0, 0, 0, ""));
        processor.Process(Piece(HelpPieceKind.End, 0, 0, 0, 0, ""));

        var page = state.HelpPages.Page(HelpPageNumber.Commands)!;
        Assert.Empty(page.Rows);
        Assert.Equal(7, page.Argument);
    }

    [Fact]
    public void For_AsksForAPageAndItsArgument()
    {
        var packet = HelpPackets.For(HelpPageNumber.Quest, 0x8003);

        Assert.Equal((byte)ClientCommand.Help, packet[0]);
        Assert.Equal((byte)HelpPageNumber.Quest, packet[1]);
        Assert.Equal(0, packet[2]);
        Assert.Equal([0x03, 0x80, 0, 0], packet[3..7]);
    }

    private static byte[] Piece(HelpPieceKind kind, int row, int column, int font, int part, string text) =>
        TestCommand.Payload(
            TestCommand.Of(ServerCommand.Help)
                .Byte(Commands)
                .Byte((byte)kind)
                .UInt16((ushort)row)
                .Byte((byte)column)
                .Byte((byte)font)
                .Byte((byte)part)
                .Text(text, TextLength));
}
