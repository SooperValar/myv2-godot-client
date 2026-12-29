using System.Buffers.Binary;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using TheLastGate.Net;

namespace TheLastGate.Tests;

public sealed class LoopbackServer : IDisposable
{
    private const int CompressedFlag = 0x8000;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private readonly TestTickCompressor compressor = new();
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);
    private TcpClient? client;
    private SslStream? secured;

    public LoopbackServer() => listener.Start();

    // The certificate the server shows, for this name, and the only root the client under test trusts.
    public static X509Certificate2 Certificate { get; } = CreateCertificate(HostName);

    public const string HostName = "game.test";

    public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

    private Stream Stream =>
        secured ?? throw new InvalidOperationException("No client has connected yet.");

    public void Dispose()
    {
        secured?.Dispose();
        client?.Dispose();
        listener.Stop();
        compressor.Dispose();
    }

    public async Task AcceptAsync()
    {
        using var timeout = new CancellationTokenSource(Timeout);
        client = await listener.AcceptTcpClientAsync(timeout.Token);
        secured = new SslStream(client.GetStream());
        await secured.AuthenticateAsServerAsync(
            new SslServerAuthenticationOptions { ServerCertificate = Certificate },
            timeout.Token);
    }

    // The first bytes a client sends, before any answer.
    public async Task<byte[]> AcceptWithoutTlsAsync()
    {
        using var timeout = new CancellationTokenSource(Timeout);
        client = await listener.AcceptTcpClientAsync(timeout.Token);
        var first = new byte[256];
        var length = await client.GetStream().ReadAsync(first, timeout.Token);
        await client.GetStream().WriteAsync(new byte[64], timeout.Token);
        return first[..length];
    }

    private static X509Certificate2 CreateCertificate(string name)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest($"CN={name}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName(name);
        request.CertificateExtensions.Add(names.Build());
        using var made = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        return new X509Certificate2(made.Export(X509ContentType.Pfx));
    }

    public Task SendTickAsync(byte[] payload, bool compressed)
    {
        var body = compressed ? compressor.Compress(payload) : payload;
        var header = (body.Length + 2) | (compressed ? CompressedFlag : 0);
        return SendRawAsync([(byte)header, (byte)(header >> 8), .. body]);
    }

    public async Task SendRawAsync(byte[] bytes)
    {
        using var timeout = new CancellationTokenSource(Timeout);
        await Stream.WriteAsync(bytes, timeout.Token);
    }

    public async Task<byte[]> ReadPacketAsync()
    {
        var packet = new byte[Protocol.PacketSize];
        using var timeout = new CancellationTokenSource(Timeout);
        await Stream.ReadExactlyAsync(packet, timeout.Token);
        return packet;
    }

    public Task SendPacketAsync(ServerCommand command, params uint[] values)
    {
        var packet = new byte[Protocol.PacketSize];
        packet[0] = (byte)command;
        for (var valueIndex = 0; valueIndex < values.Length; valueIndex++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(1 + valueIndex * sizeof(uint)), values[valueIndex]);
        }

        return SendRawAsync(packet);
    }

    // The Authenticate parts, then the login itself.
    public async Task<List<byte[]>> ReadLoginAsync()
    {
        var packets = new List<byte[]>();
        do
        {
            packets.Add(await ReadPacketAsync());
        }
        while (packets[^1][0] == (byte)ClientCommand.Authenticate);

        return packets;
    }

    public async Task CompleteLoginAsync()
    {
        await ReadLoginAsync();
        await SendPacketAsync(ServerCommand.Challenge, 1);
        await ReadPacketAsync();
        await ReadPacketAsync();
        await SendPacketAsync(ServerCommand.LoginOk, Protocol.NetworkingVersion);
    }

    public void CloseConnection() => client?.Dispose();
}
