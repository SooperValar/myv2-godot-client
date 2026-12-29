using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using TheLastGate.Characters;

namespace TheLastGate.Net;

public sealed class LoginHandshake
{
    private const int SecretPartLength = 14;
    private const int ModPartLength = 15;
    private const int ModPartCount = ServerCommand.Mod8 - ServerCommand.Mod1 + 1;

    private readonly LoginKey? key;
    private readonly byte[] modBytes = new byte[ModPartCount * ModPartLength];
    private readonly LoginCredentials credentials;
    private readonly int race;
    private readonly uint uniqueId1;
    private readonly uint uniqueId2;
    private readonly byte[] createdSecret = new byte[LoginKey.SecretSize];
    private int queueTries;

    public LoginHandshake(
        LoginKey? key,
        int newCharacterRace,
        LoginCredentials credentials,
        uint uniqueId1,
        uint uniqueId2)
    {
        this.key = key is { UserNumber: not 0 } ? key : null;
        race = this.key?.Race ?? newCharacterRace;
        this.credentials = credentials;
        this.uniqueId1 = uniqueId1;
        this.uniqueId2 = uniqueId2;
    }

    public LoginStage Stage { get; private set; } = LoginStage.WaitingForChallenge;

    public string Status { get; private set; } = "Waiting for server response...";

    public uint? ExitReason { get; private set; }

    public uint ServerVersion { get; private set; }

    public LoginKey? CreatedKey { get; private set; }

    public string ModText => NulTerminatedText.Read(modBytes);

    public IReadOnlyList<byte[]> CreateOpeningPackets()
    {
        var packets = new List<byte[]>(credentials.CreatePackets(key?.Secret ?? ""));
        packets.Add(
            key == null
                ? NewPacket(ClientCommand.NewLogin)
                : NewPacket(ClientCommand.Login, key.UserNumber));
        return packets;
    }

    public IReadOnlyList<byte[]> Handle(ReadOnlySpan<byte> packet)
    {
        if (packet.Length != Protocol.PacketSize)
        {
            throw new ArgumentException(
                $"Login packets are {Protocol.PacketSize} bytes, not {packet.Length}.",
                nameof(packet));
        }

        if (Stage is LoginStage.LoggedIn or LoginStage.Failed)
        {
            throw new InvalidOperationException($"The login has already ended ({Stage}).");
        }

        var reader = new PacketReader(packet);
        var command = (ServerCommand)reader.ReadByte();
        switch (command)
        {
            case ServerCommand.Challenge:
                Stage = LoginStage.WaitingForResult;
                Status = "Login challenge...";
                return
                [
                    NewPacket(
                        ClientCommand.Challenge,
                        ChallengeCipher.Encrypt(reader.ReadUInt32()),
                        Protocol.NetworkingVersion,
                        (uint)race),
                    NewPacket(ClientCommand.Unique, uniqueId1, uniqueId2),
                ];

            // A new character's secret comes in parts before NewPlayer, this one time only.
            case ServerCommand.LoginSecret:
                var secretOffset = reader.ReadByte() * SecretPartLength;
                if (secretOffset < createdSecret.Length)
                {
                    reader.ReadBytes(Math.Min(SecretPartLength, createdSecret.Length - secretOffset))
                        .CopyTo(createdSecret.AsSpan(secretOffset));
                }

                return [];

            case ServerCommand.NewPlayer:
                CreatedKey = new LoginKey(
                    reader.ReadUInt32(),
                    reader.ReadUInt32(),
                    reader.ReadUInt32(),
                    CharacterRecord.NewAccountName,
                    race) { Secret = Convert.ToHexString(createdSecret) };
                ServerVersion = reader.ReadUInt16() | ((uint)reader.ReadByte() << 16);
                Stage = LoginStage.LoggedIn;
                Status = "Login as new player OK";
                return [];

            case ServerCommand.LoginOk:
                ServerVersion = reader.ReadUInt32();
                Stage = LoginStage.LoggedIn;
                Status = "Login OK";
                return [];

            case ServerCommand.Exit:
                Stage = LoginStage.Failed;
                ExitReason = reader.ReadUInt32();
                Status = ExitReasons.DescribeLogin(ExitReason.Value, reader.ReadUInt32())
                    ?? $"Server demands exit: {ExitReasons.Describe(ExitReason.Value)}";
                return [];

            case ServerCommand.Cap:
                var queuePosition = reader.ReadUInt32();
                var priority = reader.ReadUInt32();
                queueTries++;
                Status =
                    $"Player limit reached. Queue position: {queuePosition}, Priority: {priority}, Try: {queueTries}";
                return [];

            case >= ServerCommand.Mod1 and <= ServerCommand.Mod8:
                var partIndex = command - ServerCommand.Mod1;
                reader.ReadBytes(ModPartLength).CopyTo(modBytes.AsSpan(partIndex * ModPartLength));
                return [];

            default:
                return [];
        }
    }

    private static byte[] NewPacket(ClientCommand command, params uint[] values)
    {
        var packet = new byte[Protocol.PacketSize];
        packet[0] = (byte)command;
        for (var valueIndex = 0; valueIndex < values.Length; valueIndex++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(1 + valueIndex * sizeof(uint)), values[valueIndex]);
        }

        return packet;
    }
}
