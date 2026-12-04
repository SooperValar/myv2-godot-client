using System.Collections.Generic;

namespace TheLastGate.World;

public static class GroundKinds
{
    public const int PiecesPerSide = 4;

    public static readonly GroundKind Grass = new("grass", 40240, 4, true);
    public static readonly GroundKind MarshGrass = new("marsh grass", 40256, 3, true);
    public static readonly GroundKind Path = new("path", 40272, 2, false);
    public static readonly GroundKind MarshMud = new("marsh mud", 40288, 1, false);
    public static readonly GroundKind MurkyWater = new("murky water", 40304, 0, false, true);

    public static readonly IReadOnlyList<GroundKind> All = [Grass, MarshGrass, Path, MarshMud, MurkyWater];

    // Any other floor beside sunken ground: a walkway or jetty standing over the water, drawn as its own floor.
    public static readonly GroundKind Deck = new("deck", 0, 5, false);

    // The old soft-edge floors whose two grounds both have pieces are drawn as their base ground; the edges are drawn
    // from the neighbouring floors instead. Edge sets with any other ground keep their own sprites.
    private static readonly Dictionary<int, GroundKind> KindsByFloor = Build();

    public static GroundKind? Of(int floorSprite) => KindsByFloor.GetValueOrDefault(floorSprite);

    public static GroundKind? OfPiece(int shownFloor)
    {
        foreach (var kind in All)
        {
            if (shownFloor >= kind.FirstPiece && shownFloor < kind.FirstPiece + PiecesPerSide * PiecesPerSide)
            {
                return kind;
            }
        }

        return null;
    }

    public static int PieceFor(GroundKind kind, int mapX, int mapY) =>
        kind.FirstPiece + mapX % PiecesPerSide * PiecesPerSide + mapY % PiecesPerSide;

    private static Dictionary<int, GroundKind> Build()
    {
        var kinds = new Dictionary<int, GroundKind>();
        Add(kinds, Grass, 551, 554);
        Add(kinds, Grass, 35004, 35049);
        Add(kinds, Grass, 35704, 35749);
        Add(kinds, Grass, 35754, 35799);
        Add(kinds, Grass, 35804, 35849);
        Add(kinds, MarshGrass, 35700, 35703);
        Add(kinds, MarshGrass, 35850, 35895);
        Add(kinds, MarshGrass, 35900, 35945);
        Add(kinds, MarshGrass, 35950, 35995);
        Add(kinds, Path, 35000, 35003);
        Add(kinds, MarshMud, 35750, 35753);
        Add(kinds, MurkyWater, 35800, 35803);
        return kinds;
    }

    private static void Add(Dictionary<int, GroundKind> kinds, GroundKind kind, int firstFloor, int lastFloor)
    {
        for (var floorSprite = firstFloor; floorSprite <= lastFloor; floorSprite++)
        {
            kinds[floorSprite] = kind;
        }
    }
}
