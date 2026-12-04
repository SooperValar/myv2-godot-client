using System;
using System.Collections.Generic;

namespace TheLastGate.World;

// The natural grounds the ground shader draws. A ground's place in All is its id in the shader and its row in the atlas
// (tools/sprites/ground_pieces.py in the project, ATLAS_ORDER); its edge rules live in ground_bake.gdshader.
public static class GroundKinds
{
    public const byte NoFloor = 0;
    public const byte OtherFloor = 6;
    public const byte PavedFloor = 7;

    public static readonly GroundKind Grass = new("grass");
    public static readonly GroundKind MarshGrass = new("marsh grass");
    public static readonly GroundKind Path = new("path");
    public static readonly GroundKind MarshMud = new("marsh mud");
    public static readonly GroundKind MurkyWater = new("murky water");

    public static readonly IReadOnlyList<GroundKind> All = [Grass, MarshGrass, Path, MarshMud, MurkyWater];

    // The old soft-edge floors between two of these grounds count as their base ground: the shader draws the edge.
    // Edge sets with any other ground keep their own sprites.
    private static readonly Dictionary<int, GroundKind> KindsByFloor = Build();

    private static readonly HashSet<int> PavedFloors = BuildPaved();

    public static GroundKind? Of(int floorSprite) => KindsByFloor.GetValueOrDefault(floorSprite);

    public static bool IsNatural(byte ground) => ground is > NoFloor and < OtherFloor;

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
