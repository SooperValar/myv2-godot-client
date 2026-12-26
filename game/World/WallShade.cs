using TheLastGate.State;

namespace TheLastGate.World;

public static class WallShade
{
    private const int TallestFlatSprite = 32;
    private const int FirstPlant = 38000;
    private const int AfterPlants = 39000;

    public static bool Casts(MapFlags flags, int objectSprite, int spriteHeight) =>
        objectSprite != 0
        && (flags & (MapFlags.IsItem | MapFlags.IsUsable)) == 0
        && !MapSpriteRules.IsTree(objectSprite)
        && objectSprite is not (>= FirstPlant and < AfterPlants)
        && spriteHeight > TallestFlatSprite;
}
