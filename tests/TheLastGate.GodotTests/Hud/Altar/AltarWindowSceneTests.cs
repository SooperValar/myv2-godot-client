using GdUnit4;
using Godot;
using TheLastGate.Hud.Altar;
using TheLastGate.State;
using TheLastGate.Windows;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Hud.Altar;

[TestSuite]
[RequireGodotRuntime]
public class AltarWindowSceneTests
{
    private const string ScenePath = "res://Hud/Altar/altar_window.tscn";

    private AltarWindow altar = null!;
    private AltarWindowView view = null!;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [BeforeTest]
    public void ShowTheWindow()
    {
        view = GD.Load<PackedScene>(ScenePath).Instantiate<AltarWindowView>();
        Tree.Root.AddChild(view);
        altar = new AltarWindow();
    }

    [AfterTest]
    public void FreeTheWindow() => view.Free();

    [TestCase]
    public void TheWindow_ShowsOnlyWhileTheAltarIsOpen()
    {
        AssertThat(view.Visible).IsFalse();

        Show(1, 0);
        AssertThat(view.Visible).IsTrue();

        altar.Close();
        view.ShowAltar(altar);
        AssertThat(view.Visible).IsFalse();
    }

    [TestCase]
    public void OnlyRowsWithAChoiceShow()
    {
        Show(3, 1);

        AssertThat(view.Row(2).Visible).IsTrue();
        AssertThat(view.Row(3).Visible).IsFalse();
        AssertThat(view.GetNode<Control>("%ScrollColumn").Visible).IsFalse();
    }

    [TestCase]
    public void TheButtons_WaitForAChoice()
    {
        Show(3, 2);
        AssertThat(view.ActionButton(0).Disabled).IsTrue();
        AssertThat(view.RuneButton.Disabled).IsTrue();

        altar.Choose(0);
        view.ShowAltar(altar);

        AssertThat(view.ActionButton(0).Disabled).IsFalse();
        AssertThat(view.ActionButton(1).Visible).IsTrue();
        AssertThat(view.ActionButton(2).Visible).IsFalse();
        AssertThat(view.RuneButton.Disabled).IsFalse();
    }

    private void Show(int choices, int actions)
    {
        altar.Show(
            new AltarOffer(
                "Altar of Souls",
                "Choose one bonus.",
                Enumerable.Range(1, choices)
                    .Select(number => new AltarChoice(number, AltarGroup.Fighting, "Accuracy +7%", ""))
                    .ToList(),
                new AltarItem(0, "", "Hold an item.", false),
                Enumerable.Range(0, actions).Select(replaces => new AltarAction(replaces, "Add it")).ToList()));
        view.ShowAltar(altar);
    }
}
