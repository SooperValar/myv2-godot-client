using GdUnit4;
using TheLastGate.Net;
using TheLastGate.State;
using TheLastGate.Windows;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Windows;

[TestSuite]
public class AltarWindowTests
{
    private const int FirstRune = 100;
    private const int Offers = 3;
    private const int Runes = 4;

    private AltarWindow window = new();

    [BeforeTest]
    public void OpenTheWindow()
    {
        window = new AltarWindow();
        window.Show(Offer());
    }

    [TestCase]
    public void Show_ChoosesNothing()
    {
        AssertThat(window.IsOpen).IsTrue();
        AssertThat(window.CanAct).IsFalse();
        AssertThat(window.PutOnItem(0).Count).IsEqual(0);
        AssertThat(window.TakeAsRune().Count).IsEqual(0);
    }

    [TestCase]
    public void Choose_IsSentWithTheButton()
    {
        window.Choose(1);

        AssertThat(window.IsChosen(1)).IsTrue();
        AssertThat(window.PutOnItem(0)).IsEqual(AltarPackets.PutOnItem(2, 0));
        AssertThat(window.PutOnItem(1)).IsEqual(AltarPackets.PutOnItem(2, 1));
        AssertThat(window.PutOnItem(2).Count).IsEqual(0);
        AssertThat(window.TakeAsRune()).IsEqual(AltarPackets.TakeAsRune(2));
    }

    [TestCase]
    public void ARune_CannotBecomeARune()
    {
        window.Choose(Offers);

        AssertThat(window.CanBecomeRune).IsFalse();
        AssertThat(window.TakeAsRune().Count).IsEqual(0);
        AssertThat(window.PutOnItem(0)).IsEqual(AltarPackets.PutOnItem(FirstRune, 0));
    }

    [TestCase]
    public void ScrollTo_StaysInTheListAndMovesTheRows()
    {
        window.ScrollTo(50);

        AssertThat(window.Scroll).IsEqual(Offers + Runes - AltarWindow.VisibleRows);
        AssertThat(window.At(0)!.Number).IsEqual(3);
    }

    // The server sends the offer again when the held item changes.
    [TestCase]
    public void ShowingTheSameOfferAgain_KeepsTheChoice()
    {
        window.Choose(2);

        window.Show(Offer());

        AssertThat(window.IsChosen(2)).IsTrue();
    }

    [TestCase]
    public void AChoiceThatIsGone_IsNoLongerChosen()
    {
        window.Choose(Offers);

        window.Show(Offer() with { Choices = [] });

        AssertThat(window.CanAct).IsFalse();
    }

    [TestCase]
    public void Close_ForgetsTheChoice()
    {
        window.Choose(0);

        AssertThat(window.Close()).IsTrue();
        AssertThat(window.Close()).IsFalse();
        window.Show(Offer());

        AssertThat(window.CanAct).IsFalse();
    }

    [TestCase]
    public void AtTheShrine_ARowSwitchesAChallenge()
    {
        window.Show(Trial());

        AssertThat(window.IsChosen(0)).IsFalse();
        AssertThat(window.IsChosen(1)).IsTrue();
        AssertThat(window.Toggle(0)).IsEqual(AltarPackets.ToggleChallenge(1));
        AssertThat(window.Act(0)).IsEqual(AltarPackets.BeginTrial());
        AssertThat(window.ClosePackets()).IsEqual(AltarPackets.CloseTrial());
        AssertThat(window.CanAct).IsTrue();
        AssertThat(window.OffersRunes).IsFalse();
    }

    [TestCase]
    public void AtTheAltar_ARowSwitchesNothing()
    {
        AssertThat(window.Toggle(0).Count).IsEqual(0);
        AssertThat(window.ClosePackets()).IsEqual(AltarPackets.Close());
    }

    private static AltarOffer Trial() => new(
        "The Trial",
        "Choose challenges.",
        [
            new AltarChoice(1, AltarGroup.Fighting, "Stronger monsters", ""),
            new AltarChoice(2, AltarGroup.Fighting, "More monsters", "", true),
        ],
        new AltarItem(0, "", "", false),
        [new AltarAction(0, "Begin the trial")]) { IsTrial = true };

    private static AltarOffer Offer() => new(
        "Altar of Souls",
        "Choose one bonus.",
        Enumerable.Range(1, Offers)
            .Concat(Enumerable.Range(FirstRune, Runes))
            .Select(number => new AltarChoice(number, AltarGroup.Magic, $"Bonus {number}", "About it."))
            .ToList(),
        new AltarItem(1, "Steel Shield", "", false),
        [new AltarAction(0, "Add it"), new AltarAction(1, "Replace it")]);
}
