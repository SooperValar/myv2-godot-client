using System.Collections.Generic;

namespace TheLastGate.World;

public static class GroundScatter
{
    private const int PerMille = 1000;

    private static readonly ScatterSet GrassTufts = new(40320, 8);
    private static readonly ScatterSet MarshTufts = new(40344, 4);

    private static readonly Dictionary<GroundKind, (ScatterSet Set, int PerMille)[]> ScatterByGround = new()
    {
        [GroundKinds.Grass] = [(GrassTufts, 140)],
        [GroundKinds.MarshGrass] = [(MarshTufts, 140), (GrassTufts, 40)],
    };

    // Only a plain piece of a ground gets scattered things: a painted edge tile or another floor never does.
    public static int SpriteFor(int shownFloor, int mapX, int mapY)
    {
        if (GroundKinds.OfPiece(shownFloor) is not { } kind || !ScatterByGround.TryGetValue(kind, out var choices))
        {
            return 0;
        }

        var roll = (int)(Mix(mapX, mapY, 1) % PerMille);
        foreach (var (set, perMille) in choices)
        {
            if (roll < perMille)
            {
                return set.First + (int)(Mix(mapX, mapY, 2) % (uint)set.Variants);
            }

            roll -= perMille;
        }

        return 0;
    }

    private static uint Mix(int mapX, int mapY, int salt)
    {
        var mixed = unchecked((uint)(mapX * 374761393 + mapY * 668265263 + salt * 1442695041));
        mixed = unchecked((mixed ^ (mixed >> 13)) * 1274126177u);
        return mixed ^ (mixed >> 16);
    }

    private readonly record struct ScatterSet(int First, int Variants);
}
