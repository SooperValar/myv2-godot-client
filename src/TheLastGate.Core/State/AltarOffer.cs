using System.Collections.Generic;

namespace TheLastGate.State;

public enum AltarGroup
{
    Fighting,
    Defense,
    Magic,
    Healing,
}

// A bonus to choose, a rune in the backpack or a challenge. Its number is what the command names it by.
public sealed record AltarChoice(int Number, AltarGroup Group, string Name, string About, bool IsOn = false);

// What can be done with the held item. Replaces is the place of the bonus that would go, or 0 to add one.
public sealed record AltarAction(int Replaces, string Text);

public sealed record AltarItem(int Sprite, string Name, string Note, bool NoteIsWarning);

// The last line: who takes part, and the seconds until the trial begins by itself.
public sealed record AltarFooter(string Text, int Seconds);

// IsTrial: the shrine's window, where the choices are challenges to switch on and off.
public sealed record AltarOffer(
    string Title,
    string Note,
    IReadOnlyList<AltarChoice> Choices,
    AltarItem Item,
    IReadOnlyList<AltarAction> Actions)
{
    public bool IsTrial { get; init; }

    public IReadOnlyList<string> Info { get; init; } = [];

    public AltarFooter Footer { get; init; } = new("", 0);
}
