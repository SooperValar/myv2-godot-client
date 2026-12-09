using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Procedural;
using TheLastGate.State;

namespace TheLastGate.Hud;

// MyV2's Help window: pages the server builds (help.c), one tab each; a quest's row opens the quest in detail.
public partial class HelpWindowView : CenterContainer
{
    private const string SubTabButtonScenePath = "res://Procedural/text_button.tscn";
    private const int RedFont = 0;
    private const int GreenFont = 2;
    private const int BlueFont = 3;
    private const int DimFont = 10;
    private const int LabelFont = 11;

    private static readonly HelpPageNumber[] TabPages =
    [
        HelpPageNumber.Commands,
        HelpPageNumber.Quests,
        HelpPageNumber.Areas,
        HelpPageNumber.KillQuests,
        HelpPageNumber.Ranks,
        HelpPageNumber.Who,
        HelpPageNumber.Armor,
        HelpPageNumber.Weapons,
        HelpPageNumber.Rings,
        HelpPageNumber.Belts,
        HelpPageNumber.Amulets,
        HelpPageNumber.SpecialItems,
    ];

    private readonly Dictionary<HelpPageNumber, int> subTabs = [];
    private bool allQuests;
    private int? shownQuest;
    private HelpPageNumber tab = HelpPageNumber.Commands;

    public int ShownTab => Array.IndexOf(TabPages, tab);

    private DataTable Table => GetNode<DataTable>("%Table");

    private VBoxContainer Lines => GetNode<VBoxContainer>("%Lines");

    private VBoxContainer Items => GetNode<VBoxContainer>("%Items");

    private ProceduralTabs Pages => GetNode<ProceduralTabs>("%Pages");

    private ProceduralButton Back => GetNode<ProceduralButton>("%Back");

    private ProceduralCheckBox AllQuests => GetNode<ProceduralCheckBox>("%AllQuests");

    private Control SubTabs => GetNode<Control>("%SubTabs");

    public event Action? ClosePressed;

    public event Action<HelpPageNumber, int>? PageRequested;

    public override void _Ready()
    {
        ProceduralScrollBar.StyleScrollContainer(GetNode<ScrollContainer>("%Scroll"));
        GetNode<ClickArea>("%CloseButton").Released += _ => ClosePressed?.Invoke();
        Pages.TabChosen += index => Open(TabPages[index]);
        Back.Pressed += () => Open(HelpPageNumber.Quests);
        AllQuests.Toggled += shown =>
        {
            allQuests = shown;
            Open(HelpPageNumber.Quests);
        };
        Table.RowClicked += OpenQuest;
    }

    public void ShowAllQuests(bool shown)
    {
        allQuests = shown;
        AllQuests.Checked = shown;
    }

    public void ShowSubTab(HelpPageNumber page, int subTab) => subTabs[page] = subTab;

    public void Open(HelpPageNumber page)
    {
        if (page != tab)
        {
            SubTabs.Visible = false;
        }

        tab = page;
        shownQuest = null;
        Visible = true;
        Pages.Select(ShownTab);
        AllQuests.Visible = page == HelpPageNumber.Quests;
        Back.Visible = false;
        PageRequested?.Invoke(page, PageArgument(page));
    }

    public void OpenQuest(int row)
    {
        if (tab != HelpPageNumber.Quests || shownQuest != null)
        {
            return;
        }

        shownQuest = row + 1;
        Back.Visible = true;
        AllQuests.Visible = false;
        PageRequested?.Invoke(HelpPageNumber.Quest, row + 1 + (allQuests ? HelpPages.QuestOfAll : 0));
    }

    public void ShowPage(HelpPageNumber number, HelpPage page)
    {
        var wanted = shownQuest != null ? HelpPageNumber.Quest : tab;
        if (number != wanted || !Visible || (number != HelpPageNumber.Quest && page.Argument != PageArgument(number)))
        {
            return;
        }

        ShowSubTabs(number, page);

        var items = HelpItemCards.HasPictures(page);
        ShowItems(items ? page : null);
        var table = number != HelpPageNumber.Quest && !items;
        Table.Visible = table;
        if (table)
        {
            Table.SetColumns(
                page.Headings.Select(heading => new TableColumn(
                        heading.Text,
                        heading.Width > 0 ? heading.Width : 1,
                        LeftAligned: !heading.RightAligned))
                    .ToArray());
            Table.ShowRows(page.Rows.Select(row => Row(row, page.Headings.Count)).ToArray());
        }

        foreach (var child in Lines.GetChildren())
        {
            child.Free();
        }

        foreach (var line in page.Lines)
        {
            Lines.AddChild(
                new HudLabel
                {
                    Text = line.Text,
                    Colour = Colour(line.Font),
                    AutowrapMode = TextServer.AutowrapMode.WordSmart,
                });
        }

        GetNode<ScrollContainer>("%Scroll").ScrollVertical = 0;
    }

    private void ShowItems(HelpPage? page)
    {
        foreach (var child in Items.GetChildren())
        {
            child.Free();
        }

        Items.Visible = page != null;
        if (page == null)
        {
            return;
        }

        foreach (var card in HelpItemCards.Cards(page))
        {
            Items.AddChild(card);
        }
    }

    private void ShowSubTabs(HelpPageNumber number, HelpPage page)
    {
        SubTabs.Visible = page.SubTabs.Count > 0;
        foreach (var child in SubTabs.GetChildren())
        {
            child.QueueFree();
        }

        var buttonScene = GD.Load<PackedScene>(SubTabButtonScenePath);
        foreach (var subTab in page.SubTabs)
        {
            var button = buttonScene.Instantiate<ProceduralButton>();
            button.Caption = subTab.Name;
            button.On = subTab.Argument == page.Argument;
            button.Pressed += () =>
            {
                ShowSubTab(number, subTab.Argument);
                Open(number);
            };
            SubTabs.AddChild(button);
        }
    }

    private int PageArgument(HelpPageNumber page) => page switch
    {
        HelpPageNumber.Quests when allQuests => HelpPages.AllQuests,
        _ => subTabs.GetValueOrDefault(page),
    };

    private static TableRow Row(HelpRow row, int columns)
    {
        var tone = Tone(row.Font);
        return new TableRow(
            Enumerable.Range(0, columns)
                .Select(column => new TableCell(column < row.Cells.Count ? row.Cells[column] : "", tone))
                .ToArray());
    }

    private static CellTone Tone(int font) => font switch
    {
        RedFont => CellTone.Negative,
        GreenFont => CellTone.Positive,
        BlueFont => CellTone.Blue,
        DimFont => CellTone.Dim,
        LabelFont => CellTone.Label,
        _ => CellTone.Normal,
    };

    private static TextColour Colour(int font) => font switch
    {
        RedFont => TextColour.Red,
        GreenFont => TextColour.Green,
        BlueFont => TextColour.Blue,
        DimFont => TextColour.Grey,
        LabelFont => TextColour.Engraved,
        _ => TextColour.Yellow,
    };
}
