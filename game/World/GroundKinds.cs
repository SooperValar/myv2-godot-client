using System;
using System.Collections.Generic;

namespace TheLastGate.World;

// The natural grounds the ground shader draws. A ground's place in All is its id in the shader and its row in the atlas
// (tools/sprites/ground_pieces.py in the project, ATLAS_ORDER); its edge rules live in ground_bake.gdshader.
public static class GroundKinds
{
    private const int EdgeSetSize = 46;

    public const byte NoFloor = 0;
    public const byte OtherFloor = 254;
    public const byte PavedFloor = 255;
    public const byte LoosePaving = 253;

    public static readonly GroundKind Grass = new("grass", 27, true);
    public static readonly GroundKind MarshGrass = new("marsh grass", 22, true);
    public static readonly GroundKind Path = new("path", 3);
    public static readonly GroundKind MarshMud = new("marsh mud", 2);
    public static readonly GroundKind MurkyWater = new("murky water", 0, Sunken: true);
    public static readonly GroundKind DustyPath = new("dusty path", 11);
    public static readonly GroundKind PaleSand = new("pale sand", 17);
    public static readonly GroundKind GoldenSand = new("golden sand", 16);
    public static readonly GroundKind DuneSand = new("dune sand", 15);
    public static readonly GroundKind RedDesert = new("red desert", 12);
    public static readonly GroundKind SoftSnow = new("soft snow", 21);
    public static readonly GroundKind BluishSnow = new("bluish snow", 20);
    public static readonly GroundKind BrightSnow = new("bright snow", 19);
    public static readonly GroundKind ClearWater = new("clear water", 1, Sunken: true);
    public static readonly GroundKind SnowyGrass = new("snowy grass", 23, true);
    public static readonly GroundKind Ash = new("ash", 10);
    public static readonly GroundKind Cinders = new("cinders", 4);
    public static readonly GroundKind ForestFloor = new("forest floor", 28, true);
    public static readonly GroundKind Swamp = new("swamp", 24, true);
    public static readonly GroundKind DarkForest = new("dark forest", 26, true);
    public static readonly GroundKind FlowerMeadow = new("flower meadow", 25, true);
    public static readonly GroundKind DarkStone = new("dark stone", 7);
    public static readonly GroundKind StoneGround = new("stone ground", 8);
    public static readonly GroundKind RockyGround = new("rocky ground", 9);
    public static readonly GroundKind RedRock = new("red rock", 5);
    public static readonly GroundKind Cave = new("cave", 6);
    public static readonly GroundKind DesertSand = new("desert sand", 14);
    public static readonly GroundKind Dunes = new("dunes", 13);
    public static readonly GroundKind Frost = new("frost", 18);

    public static readonly IReadOnlyList<GroundKind> All =
    [
        Grass, MarshGrass, Path, MarshMud, MurkyWater, DustyPath, PaleSand, GoldenSand, DuneSand, RedDesert, SoftSnow,
        BluishSnow, BrightSnow, ClearWater, SnowyGrass, Ash, Cinders, ForestFloor, Swamp, DarkForest, FlowerMeadow,
        DarkStone, StoneGround, RockyGround, RedRock, Cave, DesertSand, Dunes, Frost,
    ];

    private static readonly Dictionary<int, GroundKind> KindsByFloor = Build();

    private static readonly HashSet<int> PavedFloors = BuildPaved();

    public static GroundKind? Of(int floorSprite) => KindsByFloor.GetValueOrDefault(floorSprite);

    // Paving stands on a curb only as part of a road or square, at least two tiles wide: a stone not in any paved 2 x 2
    // block is a stepping stone or a broken bit of road, and lies flat in the ground.
    public static byte Settle(byte ground, bool inPavedBlock) =>
        ground == PavedFloor && !inPavedBlock ? LoosePaving : ground;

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

    // A game floor that is one ground with the soft edge of another drawn on it counts as its base ground: the shader
    // draws the edge from the neighbours (the edge sets in tools/mapedit/mapedit.py: grass, marsh, snowy grass and ash
    // bases).
    private static Dictionary<int, GroundKind> Build()
    {
        var kinds = new Dictionary<int, GroundKind>();
        Add(kinds, Grass, 551, 554);
        foreach (var firstEdge in (ReadOnlySpan<int>)
            [35004, 35104, 35204, 35254, 35304, 35354, 35404, 35454, 35504, 35604, 35704, 35754, 35804, 36104])
        {
            Add(kinds, Grass, firstEdge, firstEdge + EdgeSetSize - 1);
        }

        Add(kinds, MarshGrass, 35700, 35703);
        Add(kinds, MarshGrass, 35650, 35695);
        Add(kinds, MarshGrass, 35850, 35995);
        Add(kinds, Path, 35000, 35003);
        Add(kinds, MarshMud, 35750, 35753);
        Add(kinds, MurkyWater, 35800, 35803);
        Add(kinds, DustyPath, 35100, 35103);
        Add(kinds, PaleSand, 35200, 35203);
        Add(kinds, GoldenSand, 35250, 35253);
        Add(kinds, DuneSand, 35300, 35303);
        Add(kinds, RedDesert, 35350, 35353);
        Add(kinds, SoftSnow, 35400, 35403);
        Add(kinds, BluishSnow, 35450, 35453);
        Add(kinds, BrightSnow, 35600, 35603);
        Add(kinds, ClearWater, 35500, 35503);
        Add(kinds, SnowyGrass, 36100, 36103);
        Add(kinds, SnowyGrass, 36150, 36287);
        Add(kinds, Ash, 37100, 37103);
        Add(kinds, Ash, 37108, 37245);
        Add(kinds, Cinders, 37104, 37107);
        Add(kinds, ForestFloor, 1118, 1118);
        Add(kinds, Swamp, 1003, 1003);
        Add(kinds, Swamp, 1005, 1007);
        Add(kinds, DarkForest, 16728, 16728);
        Add(kinds, FlowerMeadow, 989, 989);
        Add(kinds, DarkStone, 402, 402);
        Add(kinds, StoneGround, 500, 500);
        Add(kinds, RockyGround, 950, 958);
        Add(kinds, RedRock, 558, 558);
        Add(kinds, Cave, 1014, 1014);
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
