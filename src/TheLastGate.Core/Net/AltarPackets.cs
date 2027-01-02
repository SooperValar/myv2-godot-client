using System.Collections.Generic;

namespace TheLastGate.Net;

public static class AltarPackets
{
    public static IReadOnlyList<byte[]> PutOnItem(int choice, int replaces) =>
        ChatPackets.Say(replaces > 0 ? $"#altar {choice} item {replaces}" : $"#altar {choice} item");

    public static IReadOnlyList<byte[]> TakeAsRune(int choice) => ChatPackets.Say($"#altar {choice} rune");

    public static IReadOnlyList<byte[]> Close() => ChatPackets.Say("#altar close");

    public static IReadOnlyList<byte[]> ToggleChallenge(int challenge) => ChatPackets.Say($"#trial {challenge}");

    public static IReadOnlyList<byte[]> BeginTrial() => ChatPackets.Say("#trial begin");

    public static IReadOnlyList<byte[]> CloseTrial() => ChatPackets.Say("#trial close");
}
