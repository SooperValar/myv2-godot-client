using TheLastGate.Net;
using TheLastGate.State;

namespace TheLastGate.Tests;

public class AltarTests
{
    private const int TextLength = 58;

    private readonly TickProcessor processor;
    private readonly GameState state = new();

    public AltarTests() => processor = new TickProcessor(state);

    [Fact]
    public void Lines_MakeAnOfferOnceTheLastOneCame()
    {
        var changes = 0;
        state.AltarChanged += () => changes++;

        Receive(AltarLineKind.Begin, "Altar of Souls");
        Receive(AltarLineKind.Note, "Choose one bonus.");
        Receive(AltarLineKind.Choice, "Dodge +3%", 2, (byte)AltarGroup.Defense);
        Receive(AltarLineKind.About, "You avoid more blows.", 2);
        Receive(AltarLineKind.Item, "Steel Shield", 1, sprite: 44561);
        Receive(AltarLineKind.ItemNote, "Will need the rank of General.", detail: 1);
        Receive(AltarLineKind.Action, "Replace Parry +2%", 2);
        Assert.Null(state.Altar.Offer);

        Receive(AltarLineKind.End, "");

        var offer = Assert.IsType<AltarOffer>(state.Altar.Offer);
        Assert.Equal("Altar of Souls", offer.Title);
        Assert.Equal("Choose one bonus.", offer.Note);
        Assert.Equal([new AltarChoice(2, AltarGroup.Defense, "Dodge +3%", "You avoid more blows.")], offer.Choices);
        Assert.Equal(new AltarItem(44561, "Steel Shield", "Will need the rank of General.", true), offer.Item);
        Assert.Equal([new AltarAction(2, "Replace Parry +2%")], offer.Actions);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Begin_StartsANewOfferWithoutTheOldOnesLines()
    {
        Receive(AltarLineKind.Begin, "First");
        Receive(AltarLineKind.Choice, "Dodge +3%", 1, (byte)AltarGroup.Defense);
        Receive(AltarLineKind.Item, "Steel Shield", 1, sprite: 44561);
        Receive(AltarLineKind.End, "");
        Receive(AltarLineKind.Begin, "Second");
        Receive(AltarLineKind.End, "");

        var offer = Assert.IsType<AltarOffer>(state.Altar.Offer);
        Assert.Equal("Second", offer.Title);
        Assert.Empty(offer.Choices);
        Assert.Equal(0, offer.Item.Sprite);
    }

    [Fact]
    public void TheShrinesLines_MakeATrialOffer()
    {
        Receive(AltarLineKind.Begin, "The Trial", 1);
        Receive(AltarLineKind.Note, "First line.");
        Receive(AltarLineKind.Note, "Second line.");
        Receive(AltarLineKind.Choice, "Darkness", 3, sprite: 1);
        Receive(AltarLineKind.Info, "Reward with 1 star:");
        Receive(AltarLineKind.Footer, "You go alone", 48);
        Receive(AltarLineKind.End, "");
        Receive(AltarLineKind.Footer, "You go alone", 47);
        Receive(AltarLineKind.End, "");

        var offer = Assert.IsType<AltarOffer>(state.Altar.Offer);
        Assert.True(offer.IsTrial);
        Assert.Equal("First line.\nSecond line.", offer.Note);
        Assert.True(Assert.Single(offer.Choices).IsOn);
        Assert.Equal(["Reward with 1 star:"], offer.Info);
        Assert.Equal(new AltarFooter("You go alone", 47), offer.Footer);
    }

    [Fact]
    public void Close_TakesTheOfferAway()
    {
        Receive(AltarLineKind.Begin, "Altar of Souls");
        Receive(AltarLineKind.End, "");

        Receive(AltarLineKind.Close, "");

        Assert.Null(state.Altar.Offer);
    }

    [Fact]
    public void ForgetMap_ClearsTheBoxOfTheMinimap()
    {
        MinimapBox? cleared = null;
        state.MinimapBoxCleared += box => cleared = box;

        processor.Process(
            TestCommand.Of(ServerCommand.ForgetMap).UInt16(649).UInt16(457).UInt16(77).UInt16(78).ToArray());

        Assert.Equal(new MinimapBox(649, 457, 77, 78), cleared);
    }

    [Fact]
    public void Packets_SendTheAltarCommand()
    {
        Assert.Equal(ChatPackets.Say("#altar 3 item"), AltarPackets.PutOnItem(3, 0));
        Assert.Equal(ChatPackets.Say("#altar 102 item 2"), AltarPackets.PutOnItem(102, 2));
        Assert.Equal(ChatPackets.Say("#altar 1 rune"), AltarPackets.TakeAsRune(1));
        Assert.Equal(ChatPackets.Say("#altar close"), AltarPackets.Close());
        Assert.Equal(ChatPackets.Say("#trial 4"), AltarPackets.ToggleChallenge(4));
        Assert.Equal(ChatPackets.Say("#trial begin"), AltarPackets.BeginTrial());
        Assert.Equal(ChatPackets.Say("#trial close"), AltarPackets.CloseTrial());
    }

    private void Receive(AltarLineKind kind, string text, byte number = 0, byte detail = 0, ushort sprite = 0) =>
        processor.Process(
            TestCommand.Of(ServerCommand.AltarLine)
                .Byte((byte)kind)
                .Byte(number)
                .Byte(detail)
                .UInt16(sprite)
                .Text(text, TextLength)
                .ToArray());
}
