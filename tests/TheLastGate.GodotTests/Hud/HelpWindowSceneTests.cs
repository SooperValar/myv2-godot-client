using GdUnit4;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Hud;
using TheLastGate.Procedural;
using TheLastGate.State;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Hud;

[TestSuite]
[RequireGodotRuntime]
public class HelpWindowSceneTests
{
    private const string ScenePath = "res://Hud/help_window.tscn";
    private const int GreenFont = 2;
    private const int LabelFont = 11;

    private readonly List<(HelpPageNumber Page, int Argument)> requested = [];
    private HelpWindowView window = null!;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [BeforeTest]
    public async Task ShowTheWindow()
    {
        window = await HudScene.Show<HelpWindowView>(ScenePath);
        requested.Clear();
        window.PageRequested += (page, argument) => requested.Add((page, argument));
    }

    [AfterTest]
    public void FreeTheWindow() => window.Free();

    [TestCase]
    public void TheTabs_AreEveryPageInOrder() =>
        AssertThat(window.GetNode<ProceduralTabs>("%Pages").Titles)
            .ContainsExactly(
                "Commands",
                "Quests",
                "Area Quests",
                "Kill quests",
                "Ranks",
                "Who",
                "Armor",
                "Weapons",
                "Rings",
                "Belts",
                "Amulets",
                "Special items");

    [TestCase]
    public void TheFrame_IsDrawnProcedurally()
    {
        AssertThat(window.GetNode<ProceduralPanel>("Window/Frame").Profile).IsEqual("GBGGBG");
        AssertThat(window.GetNode<Control>("%CloseButton").SceneFilePath)
            .IsEqual("res://Procedural/close_button.tscn");
    }

    [TestCase]
    public void Open_ShowsTheWindowAndAsksForThatPage()
    {
        window.Open(HelpPageNumber.Rings);

        AssertThat(window.Visible).IsTrue();
        AssertThat(requested).ContainsExactly((HelpPageNumber.Rings, 0));
    }

    [TestCase]
    public void TheAllQuestsBox_ShowsOnlyOnTheQuestsTab()
    {
        window.Open(HelpPageNumber.Quests);
        AssertThat(window.GetNode<Control>("%AllQuests").Visible).IsTrue();

        window.Open(HelpPageNumber.Commands);
        AssertThat(window.GetNode<Control>("%AllQuests").Visible).IsFalse();
    }

    [TestCase]
    public void AQuestsRow_OpensThatQuestWithABackButton()
    {
        window.Open(HelpPageNumber.Quests);

        window.OpenQuest(4);

        AssertThat(requested[^1]).IsEqual((HelpPageNumber.Quest, 5));
        AssertThat(window.GetNode<Control>("%Back").Visible).IsTrue();
        AssertThat(window.GetNode<Control>("%AllQuests").Visible).IsFalse();
    }

    [TestCase]
    public void ShowPage_FillsTheTableAndColoursItsRows()
    {
        window.Open(HelpPageNumber.Commands);

        window.ShowPage(HelpPageNumber.Commands, CommandsPage());

        var cells = window.GetNode("%Table").FindChildren("*", nameof(Label), true, false).Cast<HudLabel>().ToList();
        AssertThat(cells.Select(cell => cell.Text)).Contains("/help", "Opens this window");
        AssertThat(cells.Single(cell => cell.Text == "/help").Colour).IsEqual(TextColour.Green);
    }

    [TestCase]
    public void ShowPage_WritesItsLinesInTheirColours()
    {
        window.Open(HelpPageNumber.Commands);

        window.ShowPage(HelpPageNumber.Commands, CommandsPage());

        var line = window.GetNode("%Lines").GetChild<HudLabel>(0);
        AssertThat(line.Text).IsEqual("Commands start with /");
        AssertThat(line.Colour).IsEqual(TextColour.Engraved);
    }

    [TestCase]
    public void SubTabs_AreTextButtonsWithTheShownOneMarked()
    {
        window.Open(HelpPageNumber.Weapons);
        var page = new HelpPage(1, [], [], [], [new HelpSubTab(0, "Daggers"), new HelpSubTab(1, "Swords")]);
        window.ShowSubTab(HelpPageNumber.Weapons, 1);
        window.Open(HelpPageNumber.Weapons);

        window.ShowPage(HelpPageNumber.Weapons, page);

        var buttons = window.GetNode("%SubTabs").GetChildren().Cast<ProceduralButton>().Where(IsLive).ToList();
        AssertThat(window.GetNode<Control>("%SubTabs").Visible).IsTrue();
        AssertThat(buttons.Select(button => button.Caption)).ContainsExactly("Daggers", "Swords");
        AssertThat(buttons.Select(button => button.On)).ContainsExactly(false, true);
    }

    [TestCase]
    public void ThePagesTab_FollowsTheOpenPage()
    {
        window.Open(HelpPageNumber.Ranks);

        AssertThat(window.ShownTab).IsEqual(4);
    }

    [TestCase]
    public void APageWithPictures_ShowsItemCardsInsteadOfTheTable()
    {
        window.Open(HelpPageNumber.Weapons);

        window.ShowPage(HelpPageNumber.Weapons, SwordsPage());

        AssertThat(window.GetNode<Control>("%Table").Visible).IsFalse();
        var items = window.GetNode<VBoxContainer>("%Items");
        AssertThat(items.Visible).IsTrue();
        AssertThat(items.GetChildCount()).IsEqual(3);
        AssertThat(Texts(items)).Contains("Bronze Sword", "Agility", "10", "Weapon value", "4", "Special:", "Nothing");
        AssertThat(Sprites(items)).ContainsExactly(440, 445);
    }

    [TestCase]
    public void AnArmorSet_ShowsEveryPieceWithItsCaptionAndTheTotal()
    {
        window.Open(HelpPageNumber.Armor);

        window.ShowPage(HelpPageNumber.Armor, ArmorPage());

        var items = window.GetNode<VBoxContainer>("%Items");
        AssertThat(Sprites(items)).ContainsExactly(1385, 1390, 1400);
        AssertThat(Texts(items))
            .Contains("Bronze", "Helmet", "Cloak", "Armor", "AV 1", "Full set, all 3 pieces:", "AV 3");
    }

    [TestCase]
    public void APageWithoutPictures_StaysATable()
    {
        window.Open(HelpPageNumber.Weapons);
        window.ShowPage(HelpPageNumber.Weapons, SwordsPage());

        window.Open(HelpPageNumber.Commands);
        window.ShowPage(HelpPageNumber.Commands, CommandsPage());

        AssertThat(window.GetNode<Control>("%Table").Visible).IsTrue();
        AssertThat(window.GetNode<Control>("%Items").Visible).IsFalse();
        AssertThat(window.GetNode<Control>("%Items").GetChildCount()).IsEqual(0);
    }

    private static List<string> Texts(Node node) =>
        node.FindChildren("*", nameof(Label), true, false).Cast<Label>().Select(label => label.Text).ToList();

    private static List<int> Sprites(Node node) =>
        node.FindChildren("*", "", true, false).OfType<ArchiveSprite>().Select(sprite => sprite.SpriteNumber).ToList();

    private static HelpPage SwordsPage() =>
        new(
            0,
            [new HelpHeading("Weapon", false, 2)],
            [
                new HelpRow(
                    1,
                    ["Bronze Sword", "10"],
                    [new HelpPicture(440, "", "")],
                    [new HelpStat("Agility", "10", 1)],
                    [new HelpStat("Weapon value", "4", GreenFont)]),
                new HelpRow(1, ["Special:", ""]),
                new HelpRow(GreenFont, ["Skua's Sword", "24"], [new HelpPicture(445, "", "")], [], []),
                new HelpRow(LabelFont, ["", "Needs"]),
            ],
            [],
            []);

    private static HelpPage ArmorPage() =>
        new(
            0,
            [new HelpHeading("Armor", false, 2)],
            [
                new HelpRow(
                    1,
                    ["Bronze", "12"],
                    [
                        new HelpPicture(1385, "Helmet", "AV 1"),
                        new HelpPicture(1390, "Cloak", "AV 1"),
                        new HelpPicture(1400, "Armor", "AV 1"),
                    ],
                    [new HelpStat("Agility", "12", 1)],
                    [new HelpStat("Full set, all 3 pieces", "AV 3", GreenFont)]),
            ],
            [],
            []);

    private static bool IsLive(Node node) => !node.IsQueuedForDeletion();

    private static HelpPage CommandsPage() =>
        new(
            0,
            [new HelpHeading("Command", false, 1), new HelpHeading("What it does", false, 3)],
            [new HelpRow(GreenFont, ["/help", "Opens this window"])],
            [new HelpLine(LabelFont, "Commands start with /")],
            []);
}
