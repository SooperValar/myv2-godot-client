using GdUnit4;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Characters;
using TheLastGate.Config;
using TheLastGate.Launcher;
using TheLastGate.Procedural;
using TheLastGate.World;
using static GdUnit4.Assertions;
using ClickArea = TheLastGate.Hud.ClickArea;
using HudLabel = TheLastGate.Hud.HudLabel;

namespace TheLastGate.GodotTests.Launcher;

[TestSuite]
[RequireGodotRuntime]
public class LauncherSceneTests
{
    private const string ScenePath = "res://Launcher/launcher.tscn";

    private static readonly string[] SavedFiles = ["user://settings.cfg", "user://character.moa"];

    private readonly Dictionary<string, byte[]?> saved = [];
    private TempFolder folder = null!;
    private LauncherScreen? launcher;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    private LauncherScreen Launcher => launcher!;

    [BeforeTest]
    public void KeepTheSavedFiles()
    {
        folder = new TempFolder();
        foreach (var path in SavedFiles)
        {
            var globalPath = ProjectSettings.GlobalizePath(path);
            saved[path] = File.Exists(globalPath) ? File.ReadAllBytes(globalPath) : null;
        }
    }

    [AfterTest]
    public void PutTheSavedFilesBack()
    {
        launcher?.Free();
        launcher = null;
        HudTextTheme.Apply(HudTextTheme.Load(), new ClassicFonts());
        foreach (var (path, bytes) in saved)
        {
            var globalPath = ProjectSettings.GlobalizePath(path);
            if (bytes is null)
            {
                File.Delete(globalPath);
            }
            else
            {
                File.WriteAllBytes(globalPath, bytes);
            }
        }

        folder.Dispose();
    }

    [TestCase]
    public void TheLauncher_HasNoClassicNodes()
    {
        var scene = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate())!;
        var nodes = scene.FindChildren("*");

        AssertThat(
                nodes.Any(node => node is Button or CheckBox or OptionButton or HSlider or PanelContainer
                    or NinePatchRect))
            .IsFalse();
        AssertThat(nodes.OfType<Label>().All(label => label is HudLabel)).IsTrue();
    }

    [TestCase]
    public async Task TheLauncher_FillsTheScreen()
    {
        await ShowLauncher();

        AssertThat(Launcher.GetNode<Control>("Frame").GetGlobalRect()).IsEqual(Launcher.GetViewportRect());
    }

    [TestCase]
    public async Task ClickingAPreviousCharacter_LoadsItAndLightsIt()
    {
        var first = WriteCharacter("First", 0);
        var second = WriteCharacter("Second", 0);
        RememberCharacters(first, second);
        await ShowLauncher();

        Rows()[1].EmitSignal(Control.SignalName.GuiInput, LeftClick());

        AssertThat(Launcher.GetNode<Label>("%AccountName").Text).IsEqual("Second");
        AssertThat(Table().SelectedRow).IsEqual(0);
        AssertThat(Rows()[0].Fill).IsEqual(ProceduralFill.Selected);
    }

    [TestCase]
    public async Task AnExistingCharacter_ShowsItsChoicesAsText()
    {
        var existing = WriteCharacter("Ishtar", 7);
        RememberCharacters(existing);
        await ShowLauncher();

        Rows()[0].EmitSignal(Control.SignalName.GuiInput, LeftClick());

        AssertThat(Launcher.GetNode<Control>("%ClassPicker").Visible).IsFalse();
        AssertThat(Launcher.GetNode<Label>("%ClassText").Visible).IsTrue();
        AssertThat(Launcher.GetNode<Label>("%ClassText").Text).IsEqual("Seyan");
    }

    [TestCase]
    public async Task APreviousCharacterSavedWithoutFacts_ShowsThemFromItsFile()
    {
        var existing = WriteCharacter("Ishtar", 7);
        RememberCharacters(existing);
        await ShowLauncher();

        var cells = Rows()[0].FindChildren("*", nameof(Label), true, false).Cast<Label>().Select(label => label.Text);

        AssertThat(cells).ContainsExactly("Ishtar", "Seyan");
    }

    [TestCase]
    public async Task TheCharacterLoadedAtStart_IsLitWhereverItIsInTheList()
    {
        var first = WriteCharacter("First", 0);
        var second = WriteCharacter("Second", 0);
        RememberCharacters(first, second);
        CharacterStore.Save(CharacterRecords.Read(second));
        await ShowLauncher();

        AssertThat(Table().SelectedRow).IsEqual(1);
    }

    [TestCase]
    public async Task ACharacterCreatedByStarting_GetsItsFactsInTheList()
    {
        var saved = WriteCharacter("Ishtar", 0);
        RememberCharacters(saved);
        var created = CharacterRecords.Read(saved);
        created.Key = created.Key with { UserNumber = 7 };
        CharacterStore.Save(created);
        await ShowLauncher();

        var cells = Rows()[0].FindChildren("*", nameof(Label), true, false).Cast<Label>().Select(label => label.Text);

        AssertThat(cells).ContainsExactly("Ishtar", "Seyan");
        AssertThat(ClientSettings.Load().CharacterHistory.Entries[0].Class).IsEqual("Seyan");
    }

    [TestCase]
    public void StartLoadSave_SitLeftAndDiscordExit_Right()
    {
        var scene = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate())!;
        var footer = scene.GetNode("Frame/Layout/Footer/Row").GetChildren().Select(child => child.Name.ToString());

        AssertThat(footer)
            .ContainsExactly(
                "StartButton",
                "LoadButton",
                "SaveButton",
                "StatusCentre",
                "DiscordButton",
                "ExitButton");
    }

    [TestCase]
    public async Task TypingIntoTheName_KeepsOnlyLetters()
    {
        await ShowLauncher();
        var name = NameField();
        name.Text = "";
        name.GrabFocus();

        await TypeIntoTheName(Key.B, 'b');
        await TypeIntoTheName(Key.Key7, '7');
        await TypeIntoTheName(Key.Space, ' ');
        await TypeIntoTheName(Key.Minus, '-');
        await TypeIntoTheName(Key.O, 'o');

        AssertThat(name.Text).IsEqual("bo");
    }

    [TestCase]
    public async Task ARefusedCharacter_LeavesTheCaretWhereItWas()
    {
        await ShowLauncher();
        var name = NameField();
        name.Text = "Bob";
        name.GrabFocus();
        name.CaretColumn = 1;

        await TypeIntoTheName(Key.Key7, '7');
        await TypeIntoTheName(Key.X, 'x');

        AssertThat(name.Text).IsEqual("Bxob");
    }

    [TestCase]
    public async Task ANewCharacter_RepeatsItsPasswordOnlyWhenOneIsTyped()
    {
        CharacterStore.Save(CharacterRecords.CreateNew());
        await ShowLauncher();

        AssertThat(Shown("%ChangePasswordButton")).IsFalse();
        AssertThat(Shown("%RepeatPasswordField")).IsFalse();

        TypePassword("%PasswordField", "open sesame");

        AssertThat(Shown("%RepeatPasswordField")).IsTrue();
        AssertThat(Shown("%NewPasswordField")).IsFalse();
    }

    [TestCase]
    public async Task AnExistingCharacter_ChangesItsPasswordInTheLauncher()
    {
        await ShowExistingCharacter(new string('A', 64));

        AssertThat(Shown("%ChangePasswordButton")).IsTrue();
        AssertThat(Shown("%PasswordChangePicker")).IsFalse();
        AssertThat(Shown("%NewPasswordField")).IsFalse();
        AssertThat(Shown("%RepeatPasswordField")).IsFalse();

        PressChangePassword();

        AssertThat(Shown("%PasswordChangePicker")).IsTrue();
        AssertThat(Shown("%NewPasswordField")).IsTrue();
        AssertThat(Shown("%RepeatPasswordField")).IsTrue();

        ChooseToRemoveIt();

        AssertThat(Shown("%NewPasswordField")).IsFalse();
        AssertThat(Shown("%RepeatPasswordField")).IsFalse();

        PressChangePassword();

        AssertThat(Shown("%PasswordChangePicker")).IsFalse();
        AssertThat(Shown("%NewPasswordField")).IsFalse();
    }

    [TestCase("short", "short", "A password needs 8 to 64 letters.")]
    [TestCase("open sesame", "open sesamf", "The two passwords aren't the same. Type them again.")]
    public async Task ABadNewPassword_DoesNotStartTheLogin(string password, string repeated, string expected)
    {
        await ShowExistingCharacter(new string('A', 64));
        PressChangePassword();
        TypePassword("%NewPasswordField", password);
        TypePassword("%RepeatPasswordField", repeated);

        Click(Launcher.GetNode("%StartButton/Click"));

        AssertThat(PromptText()).IsEqual(expected);
    }

    [TestCase]
    public async Task ACharacterFileFromBeforeSecureLogins_SaysThatANewOneIsNeeded()
    {
        await ShowExistingCharacter("");

        Click(Launcher.GetNode("%StartButton/Click"));

        AssertThat(PromptText()).Contains("no longer works");
    }

    private bool Shown(string path) => Launcher.GetNode<Control>(path).Visible;

    private string PromptText() => Launcher.GetNode("%Prompt").GetNode<Label>("%Question").Text;

    private static void Click(Node area) =>
        area.EmitSignal(ClickArea.SignalName.Released, Variant.From(MapButton.Left));

    private void PressChangePassword() => Click(Launcher.GetNode("%ChangePasswordButton/Click"));

    private void ChooseToRemoveIt()
    {
        var picker = Launcher.GetNode<ProceduralPicker>("%PasswordChangePicker");
        Click(picker.GetNode("Click"));
        Click(picker.Menu.GetNode("Frame/Items/Item1/Click"));
    }

    private void TypePassword(string path, string password)
    {
        var field = Launcher.GetNode<LineEdit>(path);
        field.Text = password;
        field.EmitSignal(LineEdit.SignalName.TextChanged, password);
    }

    private async Task ShowExistingCharacter(string secret)
    {
        var record = CharacterRecords.Read(WriteCharacter("Ishtar", 7));
        record.Key = record.Key with { Secret = secret };
        CharacterStore.Save(record);
        await ShowLauncher();
    }

    // The field emits text_changed at the end of the frame, so each key waits for it.
    private static async Task TypeIntoTheName(Key key, char typed)
    {
        Keyboard.Press(key, typed: typed);
        await Tree.ToSignal(Tree, SceneTree.SignalName.ProcessFrame);
    }

    private static InputEventMouseButton LeftClick() => new() { ButtonIndex = MouseButton.Left, Pressed = true };

    private async Task ShowLauncher()
    {
        launcher = GD.Load<PackedScene>(ScenePath).Instantiate<LauncherScreen>();
        Tree.Root.AddChild(launcher);
        await Tree.ToSignal(Tree, SceneTree.SignalName.ProcessFrame);
    }

    private LineEdit NameField() => Launcher.GetNode<LineEdit>("%NameField");

    private DataTable Table() => Launcher.GetNode<DataTable>("%PreviousCharacters");

    private List<SettingsRow> Rows() => Table().GetNode("Rows/Body").GetChildren().Cast<SettingsRow>().ToList();

    private string WriteCharacter(string name, uint userNumber)
    {
        var record = CharacterRecords.CreateNew();
        var race = new CharacterRace(CharacterClass.Seyan, Body.Feminine, GameMode.Hard, Season.Current);
        record.Key = record.Key with { UserNumber = userNumber, Name = name, Race = race.ToNumber() };
        var path = Path.Combine(folder.FolderPath, name + ".moa");
        record.Write(path);
        return path;
    }

    private static void RememberCharacters(params string[] newestFirst)
    {
        var settings = ClientSettings.Load();
        foreach (var path in newestFirst.Reverse())
        {
            settings.CharacterHistory.Use(new PreviousCharacter(Path.GetFileNameWithoutExtension(path), path));
        }

        settings.Save();
    }
}
