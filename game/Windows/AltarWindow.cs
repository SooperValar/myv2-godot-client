using System;
using System.Collections.Generic;
using System.Linq;
using TheLastGate.Net;
using TheLastGate.State;

namespace TheLastGate.Windows;

// The Altar of Souls at the end of a trial: one bonus out of three goes on the held item or becomes a rune. Runes from
// the backpack are listed below the offers. The shrine where a trial begins uses it too, for the challenges.
public sealed class AltarWindow
{
    public const int VisibleRows = 5;
    public const int MaxActions = 3;
    private const int LastOffer = 3;

    private int? chosen;

    public bool IsOpen => Offer != null;

    public AltarOffer? Offer { get; private set; }

    public int Scroll { get; private set; }

    public int ScrollLimit => Math.Max(0, Choices.Count - VisibleRows);

    public int ChoiceCount => Choices.Count;

    // A rune is one already.
    public bool CanBecomeRune => chosen <= LastOffer;

    public bool IsTrial => Offer?.IsTrial == true;

    public bool OffersRunes => !IsTrial && Choices.Any(choice => choice.Number <= LastOffer);

    // The trial can begin without any challenge.
    public bool CanAct => IsTrial || chosen != null;

    private IReadOnlyList<AltarChoice> Choices => Offer?.Choices ?? [];

    // Sent again with every change of the held item, which must not lose the choice.
    public void Show(AltarOffer offer)
    {
        Offer = offer;
        if (Choices.All(choice => choice.Number != chosen))
        {
            chosen = null;
        }

        ScrollTo(Scroll);
    }

    public bool Close()
    {
        var wasOpen = IsOpen;
        Offer = null;
        chosen = null;
        Scroll = 0;
        return wasOpen;
    }

    public AltarChoice? At(int row) => row + Scroll < Choices.Count ? Choices[row + Scroll] : null;

    public bool IsChosen(int row) => At(row) is { } choice && (IsTrial ? choice.IsOn : choice.Number == chosen);

    public void Choose(int row)
    {
        if (!IsTrial && At(row) is { } choice)
        {
            chosen = choice.Number;
        }
    }

    public void ScrollTo(int row) => Scroll = Math.Clamp(row, 0, ScrollLimit);

    public AltarAction? Action(int button) =>
        Offer is { } offer && button < offer.Actions.Count ? offer.Actions[button] : null;

    // The server answers with the challenge switched on or off.
    public IReadOnlyList<byte[]> Toggle(int row) =>
        IsTrial && At(row) is { } challenge ? AltarPackets.ToggleChallenge(challenge.Number) : [];

    public IReadOnlyList<byte[]> Act(int button) =>
        !IsTrial ? PutOnItem(button) : Action(button) != null ? AltarPackets.BeginTrial() : [];

    public IReadOnlyList<byte[]> ClosePackets() => IsTrial ? AltarPackets.CloseTrial() : AltarPackets.Close();

    public IReadOnlyList<byte[]> PutOnItem(int button) =>
        chosen is { } number && Action(button) is { } action ? AltarPackets.PutOnItem(number, action.Replaces) : [];

    public IReadOnlyList<byte[]> TakeAsRune() =>
        chosen is { } number && CanBecomeRune ? AltarPackets.TakeAsRune(number) : [];
}
