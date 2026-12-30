namespace TheLastGate.World;

// The server sends a character's look as one 16-bit number, and its pictures normally follow from that number on. The
// looks in this range keep theirs above every number the server can send, so each needs only one of the server's.
public static class CharacterLooks
{
    public const int FirstShelfLook = 40900;
    public const int ShelfLookCount = 76;
    public const int FirstShelfPicture = 65536;
    public const int PicturesPerLook = 448;

    // These looks have eight pictures for standing still in each direction, shown in turn and slowly: water that ripples, embers
    // that rise.
    public const int FirstRipplingLook = 40909;
    public const int RipplingLookCount = 4;
    public const int TicksPerRipple = 3;

    public static bool Ripples(int look) => look is >= FirstRipplingLook and < FirstRipplingLook + RipplingLookCount;

    public static int FirstPicture(int look) =>
        look is >= FirstShelfLook and < FirstShelfLook + ShelfLookCount
            ? FirstShelfPicture + (look - FirstShelfLook) * PicturesPerLook
            : look;
}
