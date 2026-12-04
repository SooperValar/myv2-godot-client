using System;
using System.Collections.Generic;

namespace TheLastGate.World;

// The natural grounds the ground shader draws. A ground's place in All is its id in the shader and its row in the atlas
// (tools/sprites/ground_pieces.py in the project, ATLAS_ORDER); its edge rules live in ground_bake.gdshader.
public static class GroundKinds
{
    public const byte NoFloor = 0;
    public const byte OtherFloor = 30;
    public const byte PavedFloor = 31;

    public static readonly GroundKind Grass = new("grass", 19, true);
    public static readonly GroundKind MarshGrass = new("marsh grass", 15, true);
    public static readonly GroundKind Path = new("path", 2);
    public static readonly GroundKind MarshMud = new("marsh mud", 1);
    public static readonly GroundKind MurkyWater = new("murky water", 0, Sunken: true);
    public static readonly GroundKind Sand = new("sand", 12);
    public static readonly GroundKind PaleSand = new("pale sand", 11);
    public static readonly GroundKind Snow = new("snow", 14);
    public static readonly GroundKind Gravel = new("gravel", 8);
    public static readonly GroundKind Ash = new("ash", 3);
    public static readonly GroundKind ForestFloor = new("forest floor", 16, true);
    public static readonly GroundKind Meadow = new("meadow", 20, true);
    public static readonly GroundKind DarkGrass = new("dark grass", 18, true);
    public static readonly GroundKind FlowerMeadow = new("flower meadow", 17, true);
    public static readonly GroundKind CaveFloor = new("cave floor", 5);
    public static readonly GroundKind StoneGround = new("stone ground", 6);
    public static readonly GroundKind RockyGround = new("rocky ground", 7);
    public static readonly GroundKind RedRock = new("red rock", 4);
    public static readonly GroundKind DesertSand = new("desert sand", 10);
    public static readonly GroundKind Dunes = new("dunes", 9);
    public static readonly GroundKind Frost = new("frost", 13);

    public static readonly IReadOnlyList<GroundKind> All =
    [
        Grass, MarshGrass, Path, MarshMud, MurkyWater, Sand, PaleSand, Snow, Gravel, Ash, ForestFloor, Meadow,
        DarkGrass,
        FlowerMeadow, CaveFloor, StoneGround, RockyGround, RedRock, DesertSand, Dunes, Frost,
    ];

    // The old soft-edge floors between two of these grounds count as their base ground: the shader draws the edge.
    // Edge sets with any other ground keep their own sprites.
    private static readonly Dictionary<int, GroundKind> KindsByFloor = Build();

    private static readonly HashSet<int> PavedFloors = BuildPaved();

    public static GroundKind? Of(int floorSprite) => KindsByFloor.GetValueOrDefault(floorSprite);

    public static bool IsNatural(byte ground) => ground > NoFloor && ground <= All.Count;

    public static byte IdOf(int floorSprite)
    {
        if (floorSprite == 0)
        {
            return NoFloor;
        }

        if (Of(floorSprite) is { } kind)
        {
            for (var index = 0; index < All.Count; index++)
            {
                if (All[index] == kind)
                {
                    return (byte)(index + 1);
                }
            }
        }

        return PavedFloors.Contains(floorSprite) ? PavedFloor : OtherFloor;
    }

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
        Add(kinds, Sand, 35100, 35103);
        Add(kinds, PaleSand, 35200, 35203);
        Add(kinds, PaleSand, 35300, 35303);
        Add(kinds, Snow, 35400, 35403);
        Add(kinds, Gravel, 37100, 37103);
        Add(kinds, Ash, 37104, 37107);
        Add(kinds, ForestFloor, 1003, 1003);
        Add(kinds, ForestFloor, 1005, 1007);
        Add(kinds, Meadow, 1118, 1118);
        Add(kinds, DarkGrass, 16728, 16728);
        Add(kinds, FlowerMeadow, 989, 989);
        Add(kinds, CaveFloor, 402, 402);
        Add(kinds, StoneGround, 500, 500);
        Add(kinds, RockyGround, 950, 958);
        Add(kinds, RedRock, 558, 558);
        Add(kinds, DesertSand, 1002, 1002);
        Add(kinds, Dunes, 116, 116);
        Add(kinds, Frost, 16670, 16673);
        return kinds;
    }

    // Cobbled roads, stone and marble floors, stone tiles, flagstones, setts and black cobbles: raised by a curb.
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
