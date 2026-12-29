using System.Buffers.Binary;
using System.Text;
using TheLastGate.Characters;
using TheLastGate.Net;

namespace TheLastGate.Tests;

public class LoginHandshakeTests
{
    private const int NewCharacterRace = 3;
    private const uint UniqueId1 = 0x11111111;
    private const uint UniqueId2 = 0x22222222;
    private static readonly LoginKey Key = new(1001, 0xAAAA0001, 0xBBBB0002, "Ishtar", 76)
    {
        Secret = Convert.ToHexString(Enumerable.Range(1, LoginKey.SecretSize).Select(value => (byte)value).ToArray()),
    };

    [Fact]
    public void CreateOpeningPackets_LogsInWithTheCharactersNumberAndNotItsOldKey()
    {
        Assert.Equal(Packet(ClientCommand.Login, 1001), Handshake(Key).CreateOpeningPackets()[^1]);
    }

    [Fact]
    public void CreateOpeningPackets_AsksForANewCharacterWithoutAKey()
    {
        Assert.Equal(Packet(ClientCommand.NewLogin), Handshake(null).CreateOpeningPackets()[^1]);
    }

    [Fact]
    public void CreateOpeningPackets_TreatsAKeyNumberedZeroAsANewCharacter()
    {
        var unsavedKey = Key with { UserNumber = 0 };

        Assert.Equal(Packet(ClientCommand.NewLogin), Handshake(unsavedKey).CreateOpeningPackets()[^1]);
    }

    [Fact]
    public void CreateOpeningPackets_SendsTheSecretAndPasswordsInTwelveNumberedPartsFirst()
    {
        var block = Block(Key, new LoginCredentials("open sesame", "nöw shut it"));

        Assert.Equal(168, block.Length);
        Assert.Equal([1, 11, 12], block[..3]);
        Assert.Equal(Convert.FromHexString(Key.Secret), block[3..35]);
        Assert.Equal("open sesame", Encoding.UTF8.GetString(block[35..46]));
        Assert.Equal(0, block[46]);
        Assert.Equal("nöw shut it", Encoding.UTF8.GetString(block[99..111]));
        Assert.All(block[111..], value => Assert.Equal(0, value));
    }

    [Fact]
    public void CreateOpeningPackets_SaysWithoutAPasswordThatThereIsNone() =>
        Assert.Equal([1, 0, 0], Block(Key, LoginCredentials.None)[..3]);

    [Fact]
    public void CreateOpeningPackets_CanAskToRemoveThePassword() =>
        Assert.Equal([1, 11, 255], Block(Key, new LoginCredentials("open sesame", "", true))[..3]);

    [Fact]
    public void CreateOpeningPackets_TakesSixtyFourLettersAndNoMore()
    {
        Assert.Equal(64, Block(Key, new LoginCredentials(new string('x', 64)))[1]);
        Assert.Throws<ArgumentException>(() => Block(Key, new LoginCredentials(new string('x', 65))));
    }

    [Fact]
    public void KeysAndPasswords_AreNotShownWhenPrinted()
    {
        Assert.DoesNotContain(Key.Secret, Key.ToString());
        Assert.DoesNotContain("sesame", new LoginCredentials("open sesame").ToString());
    }

    [Fact]
    public void Handle_AnswersTheChallengeWithTheVersionRaceAndUniqueId()
    {
        var handshake = Handshake(Key);

        var replies = handshake.Handle(Packet(ServerCommand.Challenge, 0x12345678));

        Assert.Equal(
            [
                Packet(ClientCommand.Challenge, ChallengeCipher.Encrypt(0x12345678), Protocol.NetworkingVersion, 76),
                Packet(ClientCommand.Unique, UniqueId1, UniqueId2),
            ],
            replies);
        Assert.Equal(LoginStage.WaitingForResult, handshake.Stage);
    }

    [Fact]
    public void Handle_AnswersTheChallengeWithTheNewCharactersRace()
    {
        var replies = Handshake(null).Handle(Packet(ServerCommand.Challenge, 7));

        Assert.Equal((uint)NewCharacterRace, BinaryPrimitives.ReadUInt32LittleEndian(replies[0].AsSpan(9)));
    }

    [Fact]
    public void Handle_LogsInWhenTheServerAcceptsTheKey()
    {
        var handshake = AnsweredHandshake(Key);

        var replies = handshake.Handle(Packet(ServerCommand.LoginOk, 0x000F02));

        Assert.Empty(replies);
        Assert.Equal(LoginStage.LoggedIn, handshake.Stage);
        Assert.Equal(0x000F02u, handshake.ServerVersion);
        Assert.Null(handshake.CreatedKey);
    }

    [Fact]
    public void Handle_KeepsTheKeyOfANewCharacter()
    {
        var handshake = AnsweredHandshake(null);
        var secret = Convert.FromHexString(Key.Secret);
        for (var part = 0; part < 3; part++)
        {
            var secretPacket = Packet(ServerCommand.LoginSecret);
            secretPacket[1] = (byte)part;
            secret.AsSpan(part * 14, Math.Min(14, secret.Length - part * 14)).CopyTo(secretPacket.AsSpan(2));
            Assert.Empty(handshake.Handle(secretPacket));
        }

        var packet = Packet(ServerCommand.NewPlayer, 2002);
        packet[13] = 0x02;
        packet[14] = 0x0F;
        packet[15] = 0x00;

        handshake.Handle(packet);

        Assert.Equal(LoginStage.LoggedIn, handshake.Stage);
        Assert.Equal(
            new LoginKey(2002, 0, 0, CharacterRecord.NewAccountName, NewCharacterRace) { Secret = Key.Secret },
            handshake.CreatedKey);
        Assert.Equal(0x000F02u, handshake.ServerVersion);
    }

    [Theory]
    [InlineData(6u, "The password or the character file isn't right.")]
    [InlineData(11u, "Server demands exit: Client version too old. Update needed.")]
    [InlineData(0u, "Server demands exit: unknown reason")]
    [InlineData(15u, "Too many wrong tries. Wait 8 seconds, then try again.")]
    [InlineData(16u, "A password needs 8 to 64 letters.")]
    [InlineData(17u, "Server demands exit: unknown reason")]
    public void Handle_FailsWithTheServersReasonForSendingTheClientAway(uint reasonCode, string expected)
    {
        var handshake = AnsweredHandshake(Key);

        handshake.Handle(Packet(ServerCommand.Exit, reasonCode, 8));

        Assert.Equal(LoginStage.Failed, handshake.Stage);
        Assert.Equal(expected, handshake.Status);
    }

    [Fact]
    public void Handle_RemembersWhyTheServerSentTheClientAway()
    {
        var handshake = AnsweredHandshake(Key);
        Assert.Null(handshake.ExitReason);

        handshake.Handle(Packet(ServerCommand.Exit, (uint)ExitReasons.VersionTooOld));

        Assert.Equal((uint)ExitReasons.VersionTooOld, handshake.ExitReason);
    }

    [Fact]
    public void Handle_ShowsThePlaceInTheQueueWhileTheServerIsFull()
    {
        var handshake = AnsweredHandshake(Key);

        handshake.Handle(Packet(ServerCommand.Cap, 5, 1));
        handshake.Handle(Packet(ServerCommand.Cap, 3, 2));

        Assert.Equal(LoginStage.WaitingForResult, handshake.Stage);
        Assert.Equal("Player limit reached. Queue position: 3, Priority: 2, Try: 2", handshake.Status);
    }

    [Fact]
    public void Handle_JoinsTheServersMessageFromItsEightParts()
    {
        var handshake = AnsweredHandshake(Key);
        var message = "Welcome to The Last Gate! Season 4 starts on Friday.";
        var messageBytes = Encoding.Latin1.GetBytes(message).Concat(new byte[120]).Take(120).ToArray();

        for (var partIndex = 0; partIndex < 8; partIndex++)
        {
            var packet = Packet((ServerCommand)((byte)ServerCommand.Mod1 + partIndex));
            messageBytes.AsSpan(partIndex * 15, 15).CopyTo(packet.AsSpan(1));
            handshake.Handle(packet);
        }

        Assert.Equal(message, handshake.ModText);
        Assert.Equal(LoginStage.WaitingForResult, handshake.Stage);
    }

    [Fact]
    public void Handle_RejectsAPacketThatIsNotSixteenBytes()
    {
        Assert.Throws<ArgumentException>(() => Handshake(Key).Handle(new byte[15]));
    }

    [Fact]
    public void Handle_RejectsPacketsAfterTheLoginHasEnded()
    {
        var handshake = AnsweredHandshake(Key);
        handshake.Handle(Packet(ServerCommand.LoginOk, 1));

        Assert.Throws<InvalidOperationException>(() => handshake.Handle(Packet(ServerCommand.LoginOk, 1)));
    }

    private static LoginHandshake Handshake(LoginKey? key, LoginCredentials? credentials = null) =>
        new(key, NewCharacterRace, credentials ?? LoginCredentials.None, UniqueId1, UniqueId2);

    private static byte[] Block(LoginKey key, LoginCredentials credentials)
    {
        var parts = Handshake(key, credentials).CreateOpeningPackets().SkipLast(1).ToList();
        Assert.Equal(12, parts.Count);
        for (var part = 0; part < parts.Count; part++)
        {
            Assert.Equal([(byte)ClientCommand.Authenticate, (byte)part], parts[part][..2]);
        }

        return parts.SelectMany(part => part[2..]).ToArray();
    }

    private static LoginHandshake AnsweredHandshake(LoginKey? key)
    {
        var handshake = Handshake(key);
        handshake.Handle(Packet(ServerCommand.Challenge, 1));
        return handshake;
    }

    private static byte[] Packet(ClientCommand command, params uint[] values) => Packet((byte)command, values);

    private static byte[] Packet(ServerCommand command, params uint[] values) => Packet((byte)command, values);

    private static byte[] Packet(byte command, uint[] values)
    {
        var packet = new byte[Protocol.PacketSize];
        packet[0] = command;
        for (var valueIndex = 0; valueIndex < values.Length; valueIndex++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(1 + valueIndex * 4), values[valueIndex]);
        }

        return packet;
    }
}
