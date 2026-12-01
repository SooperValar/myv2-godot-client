using TheLastGate.Net;
using TheLastGate.State;

namespace TheLastGate.Tests;

public class ItemInfoCacheTests
{
    private const int Sword = 1234;
    private readonly List<byte[]> sent = [];
    private readonly GameState state = new();

    public ItemInfoCacheTests() => state.ItemInfo.Send = sent.Add;

    [Fact]
    public void For_AsksTheServerOnceAndShowsNothingUntilItAnswers()
    {
        Assert.Null(state.ItemInfo.For(ItemInfoCache.Backpack, 5, Sword, 0, 0));
        Assert.Null(state.ItemInfo.For(ItemInfoCache.Backpack, 5, Sword, 0, 100));

        var request = Assert.Single(sent);
        Assert.Equal([(byte)ClientCommand.ItemInfo, ItemInfoCache.Backpack, 5, 0, 0, 0, 0, 0], request[..8]);
    }

    [Fact]
    public void For_ShowsTheServersLinesOnceTheyAreComplete()
    {
        state.ItemInfo.For(ItemInfoCache.Worn, 3, Sword, 0, 0);

        Answer(ItemInfoCache.Worn, 3, ("Steel Sword", 12), ("A sharp blade.", 1));

        Assert.Equal(
            [new LogLine("Steel Sword", 12), new LogLine("A sharp blade.", 1)],
            state.ItemInfo.For(ItemInfoCache.Worn, 3, Sword, 0, 100));
    }

    [Fact]
    public void For_AsksAgainAfterFiveSecondsButKeepsShowingTheOldLines()
    {
        state.ItemInfo.For(ItemInfoCache.Backpack, 0, Sword, 0, 0);
        Answer(ItemInfoCache.Backpack, 0, ("Steel Sword", 12));

        var lines = state.ItemInfo.For(ItemInfoCache.Backpack, 0, Sword, 0, 6000);

        Assert.Equal(2, sent.Count);
        Assert.Equal([new LogLine("Steel Sword", 12)], lines);
    }

    [Fact]
    public void For_AsksAfreshWhenTheSlotHoldsAnotherItem()
    {
        state.ItemInfo.For(ItemInfoCache.Backpack, 0, Sword, 0, 0);
        Answer(ItemInfoCache.Backpack, 0, ("Steel Sword", 12));

        Assert.Null(state.ItemInfo.For(ItemInfoCache.Backpack, 0, Sword + 1, 0, 10));
        Assert.Equal(2, sent.Count);
    }

    [Fact]
    public void Prefetch_AsksForWornItemsThenBackpackItemsAFewAtATime()
    {
        state.Player.Worn[2] = new ItemSlot(Sword, 0, 0, 0);
        state.Player.Inventory[0] = new ItemSlot(Sword + 1, 0, 0, 0);
        state.Player.Inventory[7] = new ItemSlot(Sword + 2, 0, 0, 0);

        state.ItemInfo.Prefetch(state.Player, 0);

        Assert.Equal(ItemInfoCache.PrefetchesPerTick, sent.Count);
        Assert.Equal([ItemInfoCache.Worn, 2], sent[0][1..3]);
        Assert.Equal([ItemInfoCache.Backpack, 0], sent[1][1..3]);

        state.ItemInfo.Prefetch(state.Player, 10);

        Assert.Equal([ItemInfoCache.Backpack, 7], sent[^1][1..3]);
    }

    [Fact]
    public void Prefetch_LeavesItemsAlreadyAskedForAlone()
    {
        state.Player.Inventory[3] = new ItemSlot(Sword, 0, 0, 0);
        state.ItemInfo.Prefetch(state.Player, 0);
        Answer(ItemInfoCache.Backpack, 3, ("Steel Sword", 12));

        state.ItemInfo.Prefetch(state.Player, 60000);

        Assert.Single(sent);
    }

    [Fact]
    public void Prefetch_AsksAgainWhenASlotGetsAnotherItem()
    {
        state.Player.Inventory[3] = new ItemSlot(Sword, 0, 0, 0);
        state.ItemInfo.Prefetch(state.Player, 0);
        Answer(ItemInfoCache.Backpack, 3, ("Steel Sword", 12));
        state.Player.Inventory[3] = new ItemSlot(Sword + 1, 0, 0, 0);

        state.ItemInfo.Prefetch(state.Player, 10);

        Assert.Equal(2, sent.Count);
    }

    [Fact]
    public void Prefetch_RetriesAnUnansweredItemOnlyAfterTheRetryWait()
    {
        state.Player.Inventory[3] = new ItemSlot(Sword, 0, 0, 0);
        state.ItemInfo.Prefetch(state.Player, 0);

        state.ItemInfo.Prefetch(state.Player, 1000);
        Assert.Single(sent);

        state.ItemInfo.Prefetch(state.Player, 4000);
        Assert.Equal(2, sent.Count);
    }

    [Fact]
    public void For_ShowsAPrefetchedItemAtOnce()
    {
        state.Player.Inventory[3] = new ItemSlot(Sword, 0, 0, 0);
        state.ItemInfo.Prefetch(state.Player, 0);
        Answer(ItemInfoCache.Backpack, 3, ("Steel Sword", 12));

        Assert.Equal(
            [new LogLine("Steel Sword", 12)],
            state.ItemInfo.For(ItemInfoCache.Backpack, 3, Sword, 0, 100));
        Assert.Single(sent);
    }

    private void Answer(int where, int slot, params (string Text, int Font)[] lines)
    {
        var commands = lines.Select((line, index) => TestCommand.Of(ServerCommand.ItemInfo)
                .Bytes((byte)where, (byte)slot, (byte)index, (byte)line.Font)
                .Text(line.Text, 59))
            .Append(
                TestCommand.Of(ServerCommand.ItemInfo)
                    .Bytes((byte)where, (byte)slot, 255, (byte)lines.Length)
                    .Text("", 59))
            .ToArray();
        new TickProcessor(state).Process(TestCommand.Payload(commands));
    }
}
