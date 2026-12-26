using GdUnit4;
using Godot;
using TheLastGate.Hud;
using TheLastGate.State;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Hud;

[TestSuite]
[RequireGodotRuntime]
public class CurrenciesViewTests
{
    private CurrenciesView view = null!;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [BeforeTest]
    public async Task ShowTheBox() => view = await HudScene.Show<CurrenciesView>("res://Hud/currencies_view.tscn");

    [AfterTest]
    public void FreeTheBox() => view.Free();

    private static async Task Frame() => await Tree.ToSignal(Tree, SceneTree.SignalName.ProcessFrame);

    [TestCase]
    public void Show_WritesMoneyAndHidesTheNamesOfEmptyPointRows()
    {
        view.Show(new PlayerState());

        AssertThat(view.GetNode<Label>("%Money").Text).IsEqual("0G  0S");
        foreach (var row in (string[])["Stronghold", "Casino", "Contract"])
        {
            AssertThat(view.GetNode<Label>($"%{row}Name").Text).IsEqual("???");
            AssertThat(view.GetNode<Label>($"%{row}").Text).IsEqual("0");
            AssertThat(view.GetNode<Control>($"Frame/Rows/{row}Row").Visible).IsFalse();
        }
    }

    [TestCase]
    public async Task WithOnlyMoney_TheBoxShrinksToTheMoneyRow()
    {
        view.Show(new PlayerState());
        await Frame();

        AssertThat(view.GetNode<Control>("Frame/Rows/StrongholdRow").Visible).IsFalse();
        AssertThat(view.Size.Y).IsEqual(view.GetNode<Control>("Frame").GetCombinedMinimumSize().Y);
        AssertThat(view.GetNode<Control>("Frame/Rows/MoneyRow").Size.Y).IsEqual(14f);
    }

    [TestCase]
    public async Task APointRowWithPoints_GrowsTheBoxAgain()
    {
        view.Show(new PlayerState());
        await Frame();
        var oneRow = view.Size.Y;

        view.GetNode<Control>("Frame/Rows/CasinoRow").Visible = true;
        await Frame();

        AssertThat(view.Size.Y).IsEqual(oneRow + 14f);
    }

    [TestCase]
    public void TheRows_ShareTheFramesHeightEvenly()
    {
        var rows = view.GetNode("Frame/Rows").GetChildren().Cast<Control>().ToList();

        AssertThat(rows.Select(row => row.Size.Y).Distinct().ToList()).ContainsExactly(14f);
    }
}
