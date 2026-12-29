namespace TheLastGate.Net;

public static class ExitReasons
{
    public const int WrongPassword = 6;
    public const int EnteredTavern = 10;
    public const int VersionTooOld = 11;
    public const int UserRequest = 12;
    public const int HasToWait = 15;
    public const int PasswordLength = 16;

    private static readonly string[] Reasons =
    [
        "unknown",
        "Client failed challenge.",
        "Client was idle too long.",
        "No room to drop character.",
        "Invalid parameters.",
        "Character already active or no player character.",
        "Invalid password.",
        "Client too slow.",
        "Receive failure.",
        "Server is being shutdown.",
        "You entered a Tavern.",
        "Client version too old. Update needed.",
        "Aborting on user request.",
        "this should never show up",
        "You have been banned for an hour. Enhance your social behavior before you come back.",
        "Too many wrong tries.",
        "Passwords need 8 to 64 letters.",
    ];

    // The login's own reasons, said to the player as they are; the server gives the seconds to wait with them.
    public static string? DescribeLogin(uint code, uint seconds) => code switch
    {
        WrongPassword => "The password or the character file isn't right.",
        HasToWait => $"Too many wrong tries. Wait {seconds} second{(seconds == 1 ? "" : "s")}, then try again.",
        PasswordLength => "A password needs 8 to 64 letters.",
        _ => null,
    };

    public static string Describe(uint code) => code >= 1 && code < Reasons.Length ? Reasons[code] : "unknown reason";
}
