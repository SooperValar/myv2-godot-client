using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using TheLastGate.Net;

namespace TheLastGate.State;

// The MyV2 server describes an item when asked: where it is (the backpack, worn, or a shop or grave), its slot and, for
// a shop, the merchant. Answers are kept until the slot holds something else, and asked for again on hover now and then
// so values like the condition stay current, as merc.exe does.
public sealed class ItemInfoCache
{
    public const int Backpack = 0;
    public const int Worn = 1;
    public const int Shop = 2;

    // Not an item: what an attribute (0-4), hitpoints, endurance, mana (5-7) or a skill (8 on) gives right now.
    public const int Stat = 3;

    // The server buffers 16 commands a player sends in one tick, so the background fetch takes only a few of them.
    public const int PrefetchesPerTick = 2;

    private const long RefreshAfterMilliseconds = 5000;
    private const long RetryAfterMilliseconds = 3000;
    private const int SlotOffset = 2;
    private const int MerchantOffset = 4;
    private readonly Dictionary<(int Where, int Slot), List<LogLine>> arriving = [];

    private readonly Dictionary<(int Where, int Slot), Entry> entries = [];

    public Action<byte[]> Send { get; set; } = _ => { };

    public IReadOnlyList<LogLine>? For(int where, int slot, int sprite, int merchant, long nowMilliseconds)
    {
        var key = (where, slot);
        entries.TryGetValue(key, out var entry);
        var sameItem = entry != null && entry.Sprite == sprite && entry.Merchant == merchant;
        var wait = entry?.Lines != null ? RefreshAfterMilliseconds : RetryAfterMilliseconds;
        if (!sameItem || nowMilliseconds - entry!.AskedAt > wait)
        {
            entry = Ask(where, slot, sprite, merchant, nowMilliseconds, sameItem ? entry!.Lines : null);
        }

        return entry.Lines;
    }

    public void Prefetch(PlayerState player, long nowMilliseconds)
    {
        var asked = PrefetchSlots(Worn, player.Worn, nowMilliseconds, PrefetchesPerTick);
        PrefetchSlots(Backpack, player.Inventory, nowMilliseconds, PrefetchesPerTick - asked);
    }

    private int PrefetchSlots(int where, ItemSlot[] slots, long nowMilliseconds, int allowed)
    {
        var asked = 0;
        for (var slot = 0; slot < slots.Length && asked < allowed; slot++)
        {
            var sprite = slots[slot].Sprite;
            if (sprite != 0 && NeedsFetching(where, slot, sprite, nowMilliseconds))
            {
                Ask(where, slot, sprite, 0, nowMilliseconds, null);
                asked++;
            }
        }

        return asked;
    }

    private bool NeedsFetching(int where, int slot, int sprite, long nowMilliseconds) =>
        !entries.TryGetValue((where, slot), out var entry)
        || entry.Sprite != sprite
        || entry.Merchant != 0
        || (entry.Lines == null && nowMilliseconds - entry.AskedAt > RetryAfterMilliseconds);

    private Entry Ask(
        int where,
        int slot,
        int sprite,
        int merchant,
        long nowMilliseconds,
        IReadOnlyList<LogLine>? lines)
    {
        Send(Request(where, slot, merchant));
        var entry = new Entry(sprite, merchant, nowMilliseconds, lines);
        entries[(where, slot)] = entry;
        return entry;
    }

    internal void Receive(int where, int slot, int line, int font, string text)
    {
        var key = (where, slot);
        if (line == 0)
        {
            arriving[key] = [];
        }

        if (arriving.TryGetValue(key, out var lines) && line == lines.Count)
        {
            lines.Add(new LogLine(text, font));
        }
    }

    internal void Complete(int where, int slot)
    {
        var key = (where, slot);
        if (arriving.Remove(key, out var lines) && entries.TryGetValue(key, out var entry))
        {
            entries[key] = entry with { Lines = lines };
        }
    }

    private static byte[] Request(int where, int slot, int merchant)
    {
        var packet = new byte[Protocol.PacketSize];
        packet[0] = (byte)ClientCommand.ItemInfo;
        packet[1] = (byte)where;
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(SlotOffset), (ushort)slot);
        BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(MerchantOffset), merchant);
        return packet;
    }

    private sealed record Entry(int Sprite, int Merchant, long AskedAt, IReadOnlyList<LogLine>? Lines);
}
