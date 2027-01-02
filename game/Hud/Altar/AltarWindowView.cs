using System;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Procedural;
using TheLastGate.State;
using TheLastGate.Windows;

namespace TheLastGate.Hud.Altar;

// The scene is saved visible so it can be laid out in the editor; the game hides it until the window opens.
[Tool]
public partial class AltarWindowView : Control
{
    private const int InfoLines = 4;

    private AltarWindow? window;

    public ScrollBar ScrollBar => GetNode<ScrollBar>("%ScrollBar");

    public ClickArea CloseButton => GetNode<ClickArea>("%CloseButton");

    public Control WheelArea => GetNode<Control>("%Rows");

    public ProceduralButton RuneButton => GetNode<ProceduralButton>("%RuneButton");

    public event Action? CloseAsked;
    public event Action<int>? RowClicked;

    public ClickArea Row(int row) => GetNode<ClickArea>($"%Rows/Row{row}");

    public ProceduralButton ActionButton(int button) => GetNode<ProceduralButton>($"%Actions/Action{button}");

    public static TextColour ColourOf(AltarGroup group) => group switch
    {
        AltarGroup.Fighting => TextColour.Orange,
        AltarGroup.Defense => TextColour.Blue,
        AltarGroup.Magic => TextColour.Pink,
        AltarGroup.Healing => TextColour.Green,
        _ => TextColour.Yellow,
    };

    public override void _Ready()
    {
        if (Engine.IsEditorHint())
        {
            return;
        }

        Visible = false;
        CloseButton.Released += _ => CloseAsked?.Invoke();
        ScrollBar.ValueChanged += row =>
        {
            window?.ScrollTo((int)row);
            Redraw();
        };
        WheelArea.GuiInput += Wheel;
        for (var row = 0; row < AltarWindow.VisibleRows; row++)
        {
            var clicked = row;
            Row(row).Released += _ =>
            {
                window?.Choose(clicked);
                Redraw();
                RowClicked?.Invoke(clicked);
            };
        }
    }

    public void ShowAltar(AltarWindow shownWindow)
    {
        window = shownWindow;
        Visible = window.IsOpen;
        if (window.Offer is not { } offer)
        {
            return;
        }

        GetNode<HudLabel>("%Title").Text = offer.Title;
        GetNode<HudLabel>("%Note").Text = offer.Note;
        for (var row = 0; row < AltarWindow.VisibleRows; row++)
        {
            ShowRow(row, window);
        }

        ShowItem(offer.Item);
        ShowInfo(offer);
        ShowButtons(window);
        ShowScroll(window);
    }

    private void ShowRow(int row, AltarWindow shown)
    {
        var rowNode = Row(row);
        rowNode.Visible = shown.At(row) != null;
        if (shown.At(row) is not { } choice)
        {
            rowNode.ClearHover();
            return;
        }

        var isChosen = shown.IsChosen(row);
        rowNode.GetNode<ProceduralPanel>("Cell").Fill = isChosen ? ProceduralFill.Selected : ProceduralFill.Red;
        var name = rowNode.GetNode<HudLabel>("Cell/Columns/Text/Name");
        name.Text = choice.Name;
        name.Colour = !shown.IsTrial ? ColourOf(choice.Group) : isChosen ? TextColour.Yellow : TextColour.White;
        rowNode.GetNode<HudLabel>("Cell/Columns/Text/About").Text = choice.About;
        var mark = rowNode.GetNode<HudLabel>("Cell/Columns/Chosen");
        mark.Visible = isChosen;
        mark.Text = shown.IsTrial ? "on" : "chosen";
        mark.Colour = shown.IsTrial ? TextColour.Green : TextColour.Yellow;
    }

    private void ShowItem(AltarItem item)
    {
        GetNode<Control>("%ItemCell").Visible = item.Sprite != 0;
        GetNode<ArchiveSprite>("%ItemPicture").SpriteNumber = item.Sprite;
        var name = GetNode<HudLabel>("%ItemName");
        name.Visible = item.Name.Length > 0;
        name.Text = item.Name;
        var note = GetNode<HudLabel>("%ItemNote");
        note.Text = item.Note;
        note.Colour = item.NoteIsWarning ? TextColour.Red : TextColour.White;
        GetNode<Control>("%Item").Visible = item.Name.Length > 0 || item.Note.Length > 0;
    }

    private void ShowInfo(AltarOffer offer)
    {
        GetNode<Control>("%Info").Visible = offer.Info.Count > 0;
        for (var line = 0; line < InfoLines; line++)
        {
            var label = GetNode<HudLabel>($"%Info/Lines/Line{line}");
            label.Visible = line < offer.Info.Count;
            label.Text = label.Visible ? offer.Info[line] : "";
        }

        GetNode<Control>("%Footer").Visible = offer.Footer.Text.Length > 0;
        GetNode<HudLabel>("%FooterText").Text = offer.Footer.Text;
        GetNode<HudLabel>("%FooterSeconds").Text = $"{offer.Footer.Seconds} s";
    }

    private void ShowButtons(AltarWindow shown)
    {
        for (var button = 0; button < AltarWindow.MaxActions; button++)
        {
            var node = ActionButton(button);
            var action = shown.Action(button);
            node.Visible = action != null;
            node.Caption = action?.Text ?? "";
            Enable(node, shown.CanAct);
        }

        GetNode<Control>("%ButtonPanel").Visible = shown.OffersRunes || shown.Action(0) != null;
        RuneButton.Visible = shown.OffersRunes;
        Enable(RuneButton, shown.CanBecomeRune);
    }

    // Brighter than other buttons' labels, so it shows that a choice has switched them on.
    private static void Enable(ProceduralButton button, bool enabled)
    {
        button.Disabled = !enabled;
        button.GetNode<HudLabel>("Label").Colour = enabled ? TextColour.Yellow : TextColour.Dim;
    }

    // Zeroed first so a shorter list's maximum never clamps the value and sends a scroll of its own.
    private void ShowScroll(AltarWindow shown)
    {
        GetNode<Control>("%ScrollColumn").Visible = shown.ScrollLimit > 0;
        ScrollBar.SetValueNoSignal(0);
        ScrollBar.MaxValue = shown.ChoiceCount;
        ScrollBar.SetValueNoSignal(shown.Scroll);
    }

    private void Wheel(InputEvent inputEvent)
    {
        if (inputEvent is InputEventMouseButton { Pressed: true } wheel
            && wheel.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown && window != null)
        {
            window.ScrollTo(window.Scroll + (wheel.ButtonIndex == MouseButton.WheelDown ? 1 : -1));
            Redraw();
        }
    }

    private void Redraw()
    {
        if (window != null)
        {
            ShowAltar(window);
        }
    }
}
