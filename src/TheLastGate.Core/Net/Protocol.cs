namespace TheLastGate.Net;

public static class Protocol
{
    // 3.3.0: the server may send AltarLine and ForgetMap.
    // 3.2.0: the login key's secret and the password go in the Authenticate packets, over TLS.
    public const uint NetworkingVersion = 0x030300;
    public const int DefaultPort = 5555;
    public const int PacketSize = 16;

    // Versions pack major, minor and patch into the low three bytes.
    public static string VersionText(uint version) =>
        $"{version >> 16}.{(version >> 8) & 255:00}.{version & 255:00}";
}
