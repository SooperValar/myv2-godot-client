using System.Collections.Generic;

namespace TheLastGate.State;

// The server sends the altar's window line by line, from Begin to End, and again whenever the held item changes.
public sealed class Altar
{
    private readonly List<AltarAction> actions = [];
    private readonly List<AltarChoice> choices = [];
    private readonly List<string> info = [];
    private AltarFooter footer = new("", 0);
    private bool isTrial;
    private AltarItem item = NoItem;
    private string note = "";
    private string title = "";

    public AltarOffer? Offer { get; private set; }

    private static AltarItem NoItem => new(0, "", "", false);

    internal void Close() => Offer = null;

    internal void Begin(string newTitle, bool forTrial)
    {
        title = newTitle;
        isTrial = forTrial;
        footer = new AltarFooter("", 0);
        info.Clear();
        note = "";
        item = NoItem;
        choices.Clear();
        actions.Clear();
    }

    internal void AddNote(string text) => note = note.Length == 0 ? text : $"{note}\n{text}";

    internal void AddInfo(string text) => info.Add(text);

    internal void SetFooter(string text, int seconds) => footer = new AltarFooter(text, seconds);

    internal void AddChoice(int number, AltarGroup group, string name, bool isOn) =>
        choices.Add(new AltarChoice(number, group, name, "", isOn));

    internal void DescribeLastChoice(string about)
    {
        if (choices.Count > 0)
        {
            choices[^1] = choices[^1] with { About = about };
        }
    }

    internal void SetItem(int sprite, string name) => item = item with { Sprite = sprite, Name = name };

    internal void SetItemNote(string text, bool isWarning) =>
        item = item with { Note = text, NoteIsWarning = isWarning };

    internal void AddAction(int replaces, string text) => actions.Add(new AltarAction(replaces, text));

    // Also sent after a new footer alone, every second; the other lines stay as they were.
    internal void End() => Offer = new AltarOffer(title, note, [.. choices], item, [.. actions])
    {
        IsTrial = isTrial,
        Info = [.. info],
        Footer = footer,
    };
}
