using System;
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

    // Floors that stand above the ground beside them and are drawn as themselves: paving (raised by a curb), and any
    // other floor beside sunken ground (a walkway or jetty over the water).
    public static readonly GroundKind Paved = new("paved", 0, 5, false, Raised: true);
    public static readonly GroundKind Deck = new("deck", 0, 5, false, Raised: true);

    private static readonly HashSet<int> PavedFloors = BuildPaved();

    // The old soft-edge floors whose two grounds both have pieces are drawn as their base ground; the edges are drawn
    // from the neighbouring floors instead. Edge sets with any other ground keep their own sprites.
    private static readonly Dictionary<int, GroundKind> KindsByFloor = Build();

    public static GroundKind? Beside(int floorSprite, GroundKind ground) =>
        floorSprite == 0 || Of(floorSprite) != null ? null
        : PavedFloors.Contains(floorSprite) ? Paved
        : ground.Sunken ? Deck
        : null;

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

    // Cobbled roads, stone and marble floors, stone tiles, flagstones, setts and black cobbles.
    private static HashSet<int> BuildPaved()
    {
        var floors = new HashSet<int> { 1052, 1100, 1158 };
        foreach (var (first, last) in (ReadOnlySpan<(int, int)>)
            [(542, 550), (171, 175), (808, 811), (37020, 37023), (37060, 37063)])
        {
            for (var floorSprite = first; floorSprite <= last; floorSprite++)
            {
                floors.Add(floorSprite);
            }
        }

        return floors;
    }

    private static void Add(Dictionary<int, GroundKind> kinds, GroundKind kind, int firstFloor, int lastFloor)
    {
        for (var floorSprite = firstFloor; floorSprite <= lastFloor; floorSprite++)
        {
            kinds[floorSprite] = kind;
        }
    }
}
