using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;

namespace TheLastGate.Net;

// Everything goes through TLS, and the server has to prove it is the host the address names, also when the connection
// itself goes to the proxy. There is no way back to an unencrypted connection. The tests trust a root of their own.
public sealed class ServerConnection(X509Certificate2? trustedRoot = null) : IDisposable
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(10);

    private readonly CancellationTokenSource cancellation = new();
    private readonly ConcurrentQueue<string> messages = new();
    private readonly ConcurrentQueue<byte[]> outgoingCommands = new();
    private readonly ConcurrentQueue<ReceivedTick> receivedTicks = new();
    private volatile TcpClient? client;
    private Task? runTask;
    private volatile ConnectionState state = ConnectionState.Idle;

    public ConnectionState State => state;

    public void Dispose() => Disconnect();

    public void Start(ServerAddress address, LoginHandshake handshake)
    {
        if (runTask != null)
        {
            throw new InvalidOperationException("A connection can only be started once.");
        }

        state = ConnectionState.Connecting;
        runTask = Task.Run(() => RunAsync(address, handshake, cancellation.Token));
    }

    // Closing the socket is how the server expects a client to leave: it logs the character out
    // without the penalty the in-game exit command gives.
    public void Disconnect()
    {
        cancellation.Cancel();
        client?.Dispose();
    }

    public void SendCommand(byte[] command)
    {
        if (command.Length != Protocol.PacketSize)
        {
            throw new ArgumentException($"Client commands are {Protocol.PacketSize} bytes.", nameof(command));
        }

        outgoingCommands.Enqueue(command);
    }

    public bool TryDequeueTick(out ReceivedTick tick) => receivedTicks.TryDequeue(out tick);

    public bool TryDequeueMessage(out string message) => messages.TryDequeue(out message!);

    private async Task RunAsync(ServerAddress address, LoginHandshake handshake, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await SecureAsync(
                await ConnectAsync(address, cancellationToken),
                address.Host,
                cancellationToken);
            state = ConnectionState.LoggingIn;
            if (!await LogInAsync(stream, handshake, cancellationToken))
            {
                state = ConnectionState.Failed;
                return;
            }

            state = ConnectionState.Connected;
            await ReadTicksAsync(stream, cancellationToken);
            End(ConnectionState.Failed, "The server closed the connection.");
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested
            && exception is OperationCanceledException or IOException or SocketException or ObjectDisposedException)
        {
            End(ConnectionState.Closed, "Disconnected.");
        }
        catch (EndOfStreamException)
        {
            End(ConnectionState.Failed, "The server closed the connection.");
        }
        catch (AuthenticationException)
        {
            End(
                ConnectionState.Failed,
                "The server couldn't prove who it is, so nothing was sent to it. Try again later, or ask on Discord.");
        }
        catch (Exception exception) when (exception is IOException or SocketException or InvalidDataException
            or ProtocolDesyncException)
        {
            End(ConnectionState.Failed, $"Connection failed: {exception.Message}");
        }
        finally
        {
            client?.Dispose();
        }
    }

    private void End(ConnectionState finalState, string message)
    {
        messages.Enqueue(message);
        state = finalState;
    }

    private async Task<TcpClient> ConnectAsync(ServerAddress address, CancellationToken cancellationToken)
    {
        foreach (var host in new[] { address.Host, address.Proxy })
        {
            if (string.IsNullOrWhiteSpace(host))
            {
                continue;
            }

            messages.Enqueue($"Connecting to {host}:{address.Port}...");
            var candidate = new TcpClient { NoDelay = true };
            client = candidate;
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(ConnectTimeout);
            try
            {
                await candidate.ConnectAsync(host, address.Port, timeout.Token);
                messages.Enqueue($"Connected to {host}.");
                return candidate;
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested
                && exception is SocketException or OperationCanceledException)
            {
                candidate.Dispose();
                messages.Enqueue(
                    exception is OperationCanceledException
                        ? $"Timed out connecting to {host}."
                        : $"Couldn't connect to {host}: {exception.Message}");
            }
        }

        throw new IOException("Couldn't connect to the host or the proxy.");
    }

    private async Task<SslStream> SecureAsync(TcpClient connected, string host, CancellationToken cancellationToken)
    {
        var secured = new SslStream(connected.GetStream());
        var options = new SslClientAuthenticationOptions
        {
            TargetHost = host,
            EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
        };
        if (trustedRoot != null)
        {
            options.CertificateChainPolicy = new X509ChainPolicy
            {
                TrustMode = X509ChainTrustMode.CustomRootTrust,
                CustomTrustStore = { trustedRoot },
                RevocationMode = X509RevocationMode.NoCheck,
            };
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(ConnectTimeout);
        try
        {
            await secured.AuthenticateAsClientAsync(options, timeout.Token);
            return secured;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new IOException("The server didn't answer the secure connection in time.");
        }
    }

    private async Task<bool> LogInAsync(
        Stream stream,
        LoginHandshake handshake,
        CancellationToken cancellationToken)
    {
        foreach (var openingPacket in handshake.CreateOpeningPackets())
        {
            await stream.WriteAsync(openingPacket, cancellationToken);
        }

        var serverPacket = new byte[Protocol.PacketSize];
        while (handshake.Stage is LoginStage.WaitingForChallenge or LoginStage.WaitingForResult)
        {
            await stream.ReadExactlyAsync(serverPacket, cancellationToken);
            var statusBefore = handshake.Status;
            foreach (var reply in handshake.Handle(serverPacket))
            {
                await stream.WriteAsync(reply, cancellationToken);
            }

            if (handshake.Status != statusBefore)
            {
                messages.Enqueue(handshake.Status);
            }
        }

        return handshake.Stage == LoginStage.LoggedIn;
    }

    private async Task ReadTicksAsync(Stream stream, CancellationToken cancellationToken)
    {
        var frameReader = new TickFrameReader(stream);
        using var decompressor = new TickDecompressor();
        var decompressed = new byte[TickDecompressor.MaxPayloadSize];
        while (await frameReader.ReadAsync(cancellationToken) is { } frame)
        {
            var receivedAt = Stopwatch.GetTimestamp();
            var payload = frame.IsCompressed
                ? decompressed[..decompressor.Decompress(frame.Body, decompressed)]
                : frame.Body;
            receivedTicks.Enqueue(new ReceivedTick(payload, receivedAt));

            while (outgoingCommands.TryDequeue(out var command))
            {
                await stream.WriteAsync(command, cancellationToken);
            }
        }
    }
}
