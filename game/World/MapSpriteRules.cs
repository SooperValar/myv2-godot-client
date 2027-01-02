using System;
using System.Collections.Generic;
using System.Linq;
using TheLastGate.State;

namespace TheLastGate.World;

public static class MapSpriteRules
{
    private const int Centre = WorldMap.Size / 2;
    private const int Waypoint = 598;
    private const int LitWaypoint = 599;
    private const int FirstMineWall = 16350;
    private const int LastMineWall = 16421;
    private const int MineWallsPerLowWall = 8;
    private const int FacingRight = 1;
    private const int FacingLeft = 2;
    private const int FacingUp = 3;
    private const int FacingDown = 4;
    private const int ShimmeringFloor = 16980;
    private const int FlickerTicks = 10;
    private const int FlickerCycle = 666;
    private const int FirstTreeStump = 18190;
    private const int FirstNewWall = 36000;
    private const int AfterNewWalls = 36080;
    private const int NewWallsPerMaterial = 10;
    private const int PlainLowNewWall = 8;
    private const int FirstGrainNewWall = 4;
    private const int FirstNewArch = 36400;
    private const int AfterNewArches = 36410;
    private const int FirstNewTree = 38100;
    private const int AfterNewTreeStumps = 38169;
    private const int OwnStumpOffset = 500;
    private const int FirstWebbedWall = 39000;
    private const int WebsPerWall = 3;
    private const int FirstLooseWeb = 39300;
    private const int WebOnTheFloor = 39302;
    private const int TornWeb = 39303;
    private const int LastLooseWeb = 39305;

    private static readonly int[] TreesWithStumps =
        [320, 356, 358, 360, 362, 880, 882, 884, 1112, 1114, 1116, 1238, 1240];

    // MyV2's own trees (Dec 2): each has its own stump, cut from its trunk, at sprite + 500 (38600-38663). The stumps and
    // logs placed as scenery in the same block (38112, 38124, 38134, 38144, 38158, 38164-38168) are low already.
    private static readonly HashSet<int> NewTreesWithOwnStumps =
    [
        .. Enumerable.Range(38100, 12), .. Enumerable.Range(38120, 4), .. Enumerable.Range(38130, 4),
        .. Enumerable.Range(38140, 4), .. Enumerable.Range(38150, 8), .. Enumerable.Range(38160, 4),
    ];

    private static readonly int[] LowMineWalls = [457, 456, 455, 466, 459, 458, 468, 467, 467];

    // The walls that have cobwebbed copies (three of each, from 39000 on).
    private static readonly int[] WallsWithWebs =
    [
        1200, 1210, 930, 400, 1156, 556, 1214, 1260, 16718, 36000, 36010, 36020, 36030, 36040, 36050, 36060, 36070,
    ];

    private static readonly int[] WaypointFloors =
    [
        1002, 1008, 1013, 1034, 1010, 1052, 1100, 1099, 1012, 1109, 1118, 1141, 1158, 1145, 1014, 1005,
        1006, 1007, 402, 500, 520, 531, 542, 551, 558, 543, 544, 545, 546, 547, 548, 549,
    ];

    public static int FloorSprite(in MapTile tile, int clientTick)
    {
        if (((MapFlags)tile.Flags).HasFlag(MapFlags.Invisible))
        {
            return 0;
        }

        return tile.BackgroundSprite == ShimmeringFloor
            ? ShimmeringFloor + FlickerStep(tile.X, tile.Y, clientTick) / 2
            : tile.BackgroundSprite;
    }

    public static int ObjectSprite(
        in MapTile tile,
        int itemSprite,
        int column,
        int row,
        PlayerState player,
        bool hideWalls)
    {
        if (itemSprite == 0 || HidesObjectsAndCharacters(tile, column, row))
        {
            return 0;
        }

        var hidesHere = hideWalls && !IsInFrontOfPlayer(column, row);
        if (hidesHere && !((MapFlags)tile.Flags).HasFlag(MapFlags.IsItem))
        {
            return LowSprite(itemSprite);
        }

        if (hidesHere && !IsFacedByPlayer(column, row, player.Direction)
            && LowMineWall(itemSprite) is { } lowWall)
        {
            return lowWall;
        }

        return itemSprite == Waypoint && IsFoundWaypoint(tile.BackgroundSprite, player.Waypoints)
            ? LitWaypoint
            : itemSprite;
    }

    public static int CharacterSprite(in MapTile tile, int characterSprite, int column, int row) =>
        HidesObjectsAndCharacters(tile, column, row) ? 0 : characterSprite;

    public static SpriteTint EnvironmentTint(in MapTile tile, bool plainInfravision)
    {
        var flags = (MapFlags)tile.Flags;
        return (flags.HasFlag(MapFlags.Infrared) && !plainInfravision ? SpriteTint.Infrared : SpriteTint.None)
            | (flags.HasFlag(MapFlags.Underwater) ? SpriteTint.Underwater : SpriteTint.None);
    }

    public static SpriteTint CharacterTint(in MapTile tile, bool plainInfravision)
    {
        var flags = (MapFlags)tile.Flags;
        return EnvironmentTint(tile, plainInfravision)
            | (flags.HasFlag(MapFlags.Stoned) ? SpriteTint.Grey : SpriteTint.None)
            | (flags.HasFlag(MapFlags.Bloody) ? SpriteTint.Infrared : SpriteTint.None);
    }

    public static bool HidesObjectsAndCharacters(in MapTile tile, int column, int row) =>
        ((MapFlags)tile.Flags).HasFlag(MapFlags.Invisible) || IsInHiddenCorner(column, row);

    // The current client draws no objects or characters in this corner of the map, which lies along the bottom edge of
    // the screen.
    private static bool IsInHiddenCorner(int column, int row) =>
        (row <= 5 && column >= WorldMap.Size - 9)
        || (row <= 6 && column >= WorldMap.Size - 8)
        || (row <= 7 && column >= WorldMap.Size - 7)
        || (row <= 8 && column >= WorldMap.Size - 6)
        || (row <= 9 && column >= WorldMap.Size - 5);

    private static bool IsInFrontOfPlayer(int column, int row) => column < Centre && row > Centre;

    private static bool IsFacedByPlayer(int column, int row, int direction) => direction switch
    {
        FacingRight => column == Centre + 1 && row == Centre,
        FacingLeft => column == Centre - 1 && row == Centre,
        FacingUp => column == Centre && row == Centre - 1,
        FacingDown => column == Centre && row == Centre + 1,
        _ => false,
    };

    // A hidden wall or tree draws the next sprite, except where that isn't its low version: MyV2's trees become their own stumps,
    // its new walls their material's low block, webbed walls that of the wall without webs, webs hanging on
    // a wall go with it, and its arches and webs on the floor stay whole (the same as merc.exe's hide_sprite, which doesn't know the webs).
    public static bool IsTree(int sprite) =>
        Array.IndexOf(TreesWithStumps, sprite) >= 0 || NewTreesWithOwnStumps.Contains(sprite);

    public static int LowSprite(int sprite)
    {
        var tree = Array.FindIndex(TreesWithStumps, stump => sprite == stump || sprite == stump + 1);
        if (tree >= 0)
        {
            return FirstTreeStump + tree;
        }

        if (sprite >= FirstWebbedWall && sprite < FirstWebbedWall + WallsWithWebs.Length * WebsPerWall)
        {
            return LowSprite(WallsWithWebs[(sprite - FirstWebbedWall) / WebsPerWall]);
        }

        if (sprite is >= FirstLooseWeb and <= LastLooseWeb)
        {
            return sprite is WebOnTheFloor or TornWeb ? sprite : 0;
        }

        var wallVariant = sprite % NewWallsPerMaterial;
        if (sprite is >= FirstNewWall and < AfterNewWalls && wallVariant < PlainLowNewWall)
        {
            return sprite - wallVariant + PlainLowNewWall + (wallVariant >= FirstGrainNewWall ? 1 : 0);
        }

        if (sprite is >= FirstNewArch and < AfterNewArches)
        {
            return sprite;
        }

        if (sprite is >= FirstNewTree and < AfterNewTreeStumps)
        {
            return NewTreesWithOwnStumps.Contains(sprite) ? sprite + OwnStumpOffset : sprite;
        }

        return sprite + 1;
    }

    // The last wall in each group of eight has no low version.
    private static int? LowMineWall(int wall)
    {
        var offset = wall - FirstMineWall;
        return wall is >= FirstMineWall and <= LastMineWall && offset % MineWallsPerLowWall != MineWallsPerLowWall - 1
            ? LowMineWalls[offset / MineWallsPerLowWall]
            : null;
    }

    // Each shimmering floor tile takes its turn to flicker for ten ticks out of every 6660, picked by a hash of its
    // position.
    private static int FlickerStep(int x, int y, int clientTick)
    {
        var turn = (x * 43 + y * 77 + x * y + x * 24 + y * 39) % FlickerCycle;
        return clientTick / FlickerTicks % FlickerCycle == turn ? clientTick % FlickerTicks : 0;
    }

    private static bool IsFoundWaypoint(int floor, int foundWaypoints)
    {
        var waypoint = Array.IndexOf(WaypointFloors, floor);
        return waypoint >= 0 && (foundWaypoints & (1 << waypoint)) != 0;
    }
}
