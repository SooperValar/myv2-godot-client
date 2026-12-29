using System;
using System.Collections.Generic;
using System.Text;
using TheLastGate.Characters;

namespace TheLastGate.Net;

// What a login proves itself with. A password is the player's choice: without one the character file is enough.
// Current is also the password a new character starts with.
public sealed record LoginCredentials(string Current, string New = "", bool Remove = false)
{
    public const int ShortestPassword = 8;
    public const int LongestPassword = 64;

    private const byte Format = 1;
    private const byte RemovePassword = 255;
    private const int PartLength = 14;
    private const int PartCount = 12;
    private const int CurrentLengthOffset = 1;
    private const int NewLengthOffset = 2;
    private const int SecretOffset = 3;
    private const int CurrentOffset = SecretOffset + LoginKey.SecretSize;
    private const int NewOffset = CurrentOffset + LongestPassword;

    public static LoginCredentials None { get; } = new("");

    public static bool HasGoodLength(string password) =>
        Encoding.UTF8.GetByteCount(password) is >= ShortestPassword and <= LongestPassword;

    // Command, part number, 14 bytes of the block the server puts together again (auth.h).
    public IReadOnlyList<byte[]> CreatePackets(string secret)
    {
        var block = new byte[PartCount * PartLength];
        block[0] = Format;
        block[CurrentLengthOffset] = Write(Current, block.AsSpan(CurrentOffset, LongestPassword));
        block[NewLengthOffset] = Remove
            ? RemovePassword
            : Write(New, block.AsSpan(NewOffset, LongestPassword));
        Convert.FromHexString(secret).CopyTo(block.AsSpan(SecretOffset, LoginKey.SecretSize));

        var packets = new List<byte[]>();
        for (var part = 0; part < PartCount; part++)
        {
            var packet = new byte[Protocol.PacketSize];
            packet[0] = (byte)ClientCommand.Authenticate;
            packet[1] = (byte)part;
            block.AsSpan(part * PartLength, PartLength).CopyTo(packet.AsSpan(2));
            packets.Add(packet);
        }

        return packets;
    }

    // Never the passwords themselves.
    public override string ToString() => nameof(LoginCredentials);

    private static byte Write(string password, Span<byte> field)
    {
        var letters = Encoding.UTF8.GetBytes(password);
        if (letters.Length > field.Length)
        {
            throw new ArgumentException($"Passwords have at most {LongestPassword} bytes.");
        }

        letters.CopyTo(field);
        return (byte)letters.Length;
    }
}
