using System;
using System.Diagnostics;
using TheLastGate.Characters;
using TheLastGate.State;

namespace TheLastGate.Net.Handlers;

internal static class ServerInfoCommands
{
    private const int BuffNameLength = 15;
    private const int SpellTimeSpareBytes = 2;
    private const int ItemInfoTextLength = 58;
    private const byte ItemInfoComplete = 255;
    private const byte CarriedList = 0;
    private const byte WaypointFound = 1;
    private const byte WaypointHere = 2;
    private const int WaypointNameOffset = 8;
    private const int WaypointNameLength = 31;
    private const int WaypointLineLength = 39;
    private const int WaypointLineOffset = 40;
    private const int HelpTextLength = 56;
    private const int AltarTextLength = 58;

    public static void Apply(GameState state, ReadOnlySpan<byte> command)
    {
        var reader = new PacketReader(command);
        switch ((ServerCommand)reader.ReadByte())
        {
            case ServerCommand.SpellTime:
                ReadSpellTime(state.BuffTimers, ref reader);
                break;
            case ServerCommand.ItemInfo:
                ReadItemInfo(state, ref reader);
                break;
            case ServerCommand.Tiers:
                var tiersFor = reader.ReadByte();
                reader.ReadBytes(ItemTiers.Slots)
                    .CopyTo(tiersFor == CarriedList ? state.ItemTiers.CarriedTiers : state.ItemTiers.ShopTiers);
                break;
            case ServerCommand.ItemMarks:
                var marksFor = reader.ReadByte();
                reader.ReadBytes(ItemTiers.MarkBytes)
                    .CopyTo(marksFor == CarriedList ? state.ItemTiers.CarriedMarks : state.ItemTiers.ShopMarks);
                break;
            case ServerCommand.WaypointRow:
                ReadWaypointRow(state, command);
                break;
            case ServerCommand.Zone:
                reader.ReadBytes(state.Player.LocationField.Length).CopyTo(state.Player.LocationField);
                break;
            case ServerCommand.Meta:
                ReadMeta(state.Terminology.MetaStats, ref reader);
                break;
            case ServerCommand.Help:
                ReadHelp(state.HelpPages, ref reader);
                break;
            case ServerCommand.AltarLine:
                ReadAltarLine(state, ref reader);
                break;
            case ServerCommand.ForgetMap:
                state.ReportMinimapBoxCleared(
                    new MinimapBox(reader.ReadUInt16(), reader.ReadUInt16(), reader.ReadUInt16(), reader.ReadUInt16()));
                break;
            default:
                throw new UnreachableException();
        }
    }

    private static void ReadAltarLine(GameState state, ref PacketReader reader)
    {
        var kind = (AltarLineKind)reader.ReadByte();
        var number = reader.ReadByte();
        var detail = reader.ReadByte();
        var sprite = reader.ReadUInt16();
        var text = NulTerminatedText.Read(reader.ReadBytes(AltarTextLength));
        var altar = state.Altar;
        switch (kind)
        {
            case AltarLineKind.Begin:
                altar.Begin(text, number != 0);
                break;
            case AltarLineKind.Note:
                altar.AddNote(text);
                break;
            case AltarLineKind.Choice:
                altar.AddChoice(number, (AltarGroup)detail, text, sprite != 0);
                break;
            case AltarLineKind.About:
                altar.DescribeLastChoice(text);
                break;
            case AltarLineKind.Item:
                altar.SetItem(sprite, text);
                break;
            case AltarLineKind.ItemNote:
                altar.SetItemNote(text, detail != 0);
                break;
            case AltarLineKind.Action:
                altar.AddAction(number, text);
                break;
            case AltarLineKind.Info:
                altar.AddInfo(text);
                break;
            case AltarLineKind.Footer:
                altar.SetFooter(text, number);
                break;
            case AltarLineKind.End:
                altar.End();
                state.ReportAltarChanged();
                break;
            case AltarLineKind.Close:
                altar.Close();
                state.ReportAltarChanged();
                break;
        }
    }

    private static void ReadHelp(HelpPages pages, ref PacketReader reader)
    {
        var page = reader.ReadByte();
        var kind = (HelpPieceKind)reader.ReadByte();
        var row = reader.ReadUInt16();
        var column = reader.ReadByte();
        var font = reader.ReadByte();
        var part = reader.ReadByte();
        var text = NulTerminatedText.Read(reader.ReadBytes(HelpTextLength));
        pages.Receive(page, kind, row, column, font, part, text);
    }

    private static void ReadMeta(MetaStat[] stats, ref PacketReader reader)
    {
        var number = reader.ReadByte();
        var value = (int)reader.ReadUInt32();
        var show = reader.ReadByte();
        if (number < stats.Length)
        {
            stats[number].Value = value;
            stats[number].Show = show;
        }
    }

    private static void ReadSpellTime(BuffTimers timers, ref PacketReader reader)
    {
        var slot = reader.ReadByte();
        var secondsLeft = reader.ReadUInt16();
        var isHarmful = reader.ReadByte() != 0;
        var name = NulTerminatedText.Read(reader.ReadBytes(BuffNameLength));
        var power = reader.ReadUInt16();
        reader.ReadBytes(SpellTimeSpareBytes);
        if (slot < BuffTimers.Slots)
        {
            timers.Set(slot, new BuffTimer(secondsLeft, isHarmful, name, power));
        }
    }

    private static void ReadItemInfo(GameState state, ref PacketReader reader)
    {
        var where = reader.ReadByte();
        var slot = reader.ReadByte();
        var line = reader.ReadByte();
        var font = reader.ReadByte();
        if (line == ItemInfoComplete)
        {
            state.ItemInfo.Complete(where, slot);
            return;
        }

        state.ItemInfo.Receive(where, slot, line, font, NulTerminatedText.Read(reader.ReadBytes(ItemInfoTextLength)));
    }

    private static void ReadWaypointRow(GameState state, ReadOnlySpan<byte> command)
    {
        var rowIndex = command[1];
        var rowCount = command[2];
        if (rowCount == 0)
        {
            state.WaypointList.Close();
            state.ReportWaypointListChanged();
            return;
        }

        var reader = new PacketReader(command);
        reader.Skip(3);
        var flags = reader.ReadByte();
        var picture = reader.ReadUInt16();
        var number = reader.ReadByte();
        reader.Skip(1);
        var name = NulTerminatedText.Read(reader.ReadBytes(WaypointNameLength));
        reader.Skip(WaypointLineOffset - (WaypointNameOffset + WaypointNameLength));
        var line = NulTerminatedText.Read(reader.ReadBytes(WaypointLineLength));
        var row = new WaypointRow(
            number,
            name,
            line,
            picture,
            (flags & WaypointFound) != 0,
            (flags & WaypointHere) != 0);
        if (state.WaypointList.Receive(rowIndex, rowCount, row))
        {
            state.ReportWaypointListChanged();
        }
    }
}
