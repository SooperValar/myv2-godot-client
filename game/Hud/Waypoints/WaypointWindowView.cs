using System;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Procedural;
using TheLastGate.State;
using TheLastGate.Windows;

namespace TheLastGate.Hud.Waypoints;

// Eight waypoints at a time from the MyV2 server's list; one not found yet shows the dark picture and no name. The
// search field's placeholder says what a click would do. The scene is saved visible so it can be laid out in the
// editor; the game hides it until the window opens.
[Tool]
public partial class WaypointWindowView : Control
{
    private const int UnknownPicture = 18340;
    private const int StockPicture = 18341;
    private const int LastRow = WaypointWindow.VisibleRows - 1;
    private const int PreviewSelectedRow = 2;
    private const float SelectedPictureBrightness = 2f;
    private const string UnknownName = "Unknown Location";
    private const string UnknownDescription = "\"???\"";

    // The caret sits at the start of an empty field, on top of the placeholder's first letter.
    private const string HintIndent = "  ";

    private static readonly string[] Cells = ["Cells/PictureCell", "Cells/TextCell"];

    private int? hoveredRow;
    private bool wasOpen;
    private WaypointWindow? window;

    public LineEdit Search => GetNode<LineEdit>("%Search");

    public ScrollBar ScrollBar => GetNode<ScrollBar>("%ScrollBar");

    public ClickArea CloseButton => GetNode<ClickArea>("%CloseButton");

    public Control WheelArea => GetNode<Control>("%Rows");

    public event Action? SelectedChosen;

    public event Action? CloseAsked;

    public ClickArea Row(int row) => GetNode<ClickArea>($"%Rows/Row{row}");

    public override void _Ready()
    {
        foreach (var cell in Cells)
        {
            RowNode(LastRow).GetNode<ProceduralPanel>(cell).Edges = ProceduralEdges.Right;
        }

        if (Engine.IsEditorHint())
        {
            PreviewInEditor();
            return;
        }

        Visible = false;
        for (var row = 0; row < WaypointWindow.VisibleRows; row++)
        {
            var shownRow = row;
            RowNode(row).MouseEntered += () => Hover(shownRow);
            RowNode(row).MouseExited += () => Hover(null);
        }

        Search.TextChanged += SearchFor;
        Search.TextSubmitted += _ => SelectedChosen?.Invoke();
        Search.GuiInput += SearchKey;
    }

    public void ShowWaypoints(WaypointWindow shownWindow)
    {
        window = shownWindow;
        Visible = window.IsOpen;
        FollowOpening(window.IsOpen);
        if (!Visible)
        {
            return;
        }

        for (var row = 0; row < WaypointWindow.VisibleRows; row++)
        {
            ShowRow(row, window.HasRow(row) ? window.At(row) : null, window.IsSelected(row) || hoveredRow == row);
        }

        Search.PlaceholderText = HintIndent + window.Hint(hoveredRow);
        ShowScroll(window);
    }

    public void ShowRow(int row, WaypointRow? waypoint, bool highlighted)
    {
        var rowNode = RowNode(row);
        var shown = waypoint is not null;
        rowNode.MouseFilter = shown ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
        if (!shown && rowNode is ClickArea area)
        {
            area.ClearHover();
        }

        var bright = waypoint is { Found: true, YouAreHere: false } && highlighted;
        foreach (var cell in Cells)
        {
            rowNode.GetNode<ProceduralPanel>(cell).Fill = bright ? ProceduralFill.Selected : ProceduralFill.Red;
        }

        var picture = rowNode.GetNode<ArchiveSprite>("Cells/PictureCell/Picture");
        var name = rowNode.GetNode<HudLabel>("Cells/TextCell/Text/Name");
        var description = rowNode.GetNode<HudLabel>("Cells/TextCell/Text/Description");
        picture.Visible = shown;
        picture.Modulate = bright
            ? new Color(SelectedPictureBrightness, SelectedPictureBrightness, SelectedPictureBrightness)
            : Colors.White;
        name.Visible = shown;
        description.Visible = shown;
        if (waypoint is not { } place)
        {
            return;
        }

        picture.SpriteNumber = !place.Found ? UnknownPicture
            : place.Picture != 0 ? place.Picture
            : StockPicture;
        var colour = !place.Found ? TextColour.Dim
            : place.YouAreHere ? TextColour.Green
            : bright ? TextColour.Blue
            : TextColour.Yellow;
        name.Text = place.Found ? place.Name : UnknownName;
        description.Text = place.Found ? place.Line : UnknownDescription;
        name.Colour = colour;
        description.Colour = colour;
    }

    // ClickArea is not a tool script, so in the editor the rows are plain Controls.
    private Control RowNode(int row) => GetNode<Control>($"%Rows/Row{row}");

    private void PreviewInEditor()
    {
        for (var row = 0; row < WaypointWindow.VisibleRows; row++)
        {
            ShowRow(
                row,
                new WaypointRow(row, $"Waypoint {row + 1}", "\"A place to rest.\"", 0, true, false),
                row == PreviewSelectedRow);
        }
    }

    // Zeroed first so a shorter list's maximum never clamps the value and sends a scroll of its own.
    private void ShowScroll(WaypointWindow window)
    {
        ScrollBar.SetValueNoSignal(0);
        ScrollBar.MaxValue = window.ShownCount;
        ScrollBar.SetValueNoSignal(window.Scroll);
    }

    private void Redraw()
    {
        if (window != null)
        {
            ShowWaypoints(window);
        }
    }

    private void Hover(int? row)
    {
        hoveredRow = row;
        Redraw();
    }

    private void FollowOpening(bool isOpen)
    {
        if (isOpen == wasOpen)
        {
            return;
        }

        wasOpen = isOpen;
        if (isOpen)
        {
            Search.Clear();
            Search.GrabFocus();
            Search.Edit();
        }
        else if (Search.HasFocus())
        {
            GetViewport().GuiReleaseFocus();
        }
    }

    private void SearchFor(string search)
    {
        window?.SetSearch(search);
        Redraw();
    }

    private void ClearAndType()
    {
        Search.Clear();
        window?.ClearSearch();
        TypeInSearch();
        Redraw();
    }

    private void TypeInSearch()
    {
        Search.GrabFocus();
        Search.Edit();
    }

    private void MoveSelection(int rows)
    {
        window?.MoveSelection(rows);
        Redraw();
    }

    private void ClearSelection()
    {
        window?.ClearSelection();
        Redraw();
    }

    // Keycodes, not ui_up and ui_down: NavigationKeys takes those off on the game screen. Escape clears a search
    // first, and closes the window once the field is empty.
    private void SearchKey(InputEvent inputEvent)
    {
        if (inputEvent is not InputEventKey { Pressed: true } key)
        {
            return;
        }

        if (key.Keycode == Key.Down)
        {
            MoveSelection(1);
        }
        else if (key.Keycode == Key.Up && window?.Selected == 0)
        {
            ClearSelection();
        }
        else if (key.Keycode == Key.Up && window?.Selected != null)
        {
            MoveSelection(-1);
        }
        else if (key.Keycode == Key.Escape && Search.Text.Length > 0)
        {
            ClearAndType();
        }
        else if (key.Keycode == Key.Escape)
        {
            CloseAsked?.Invoke();
        }
        else
        {
            return;
        }

        AcceptEvent();
    }
}
