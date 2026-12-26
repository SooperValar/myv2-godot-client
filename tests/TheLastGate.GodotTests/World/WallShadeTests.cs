using GdUnit4;
using TheLastGate.State;
using TheLastGate.World;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.World;

[TestSuite]
public class WallShadeTests
{
    private const int WallSprite = 36000;
    private const int TreeSprite = 38100;
    private const int TallSprite = 64;
    private const int FlatSprite = 32;
    private const int ReedSprite = 38200;

    [TestCase]
    public void Casts_ForATallWall() =>
        AssertThat(WallShade.Casts(MapFlags.None, WallSprite, TallSprite)).IsTrue();

    [TestCase]
    public void Casts_NotForFlatThingsOrAnEmptyTile()
    {
        AssertThat(WallShade.Casts(MapFlags.None, WallSprite, FlatSprite)).IsFalse();
        AssertThat(WallShade.Casts(MapFlags.None, 0, TallSprite)).IsFalse();
    }

    [TestCase]
    public void Casts_NotForItemsDoorsTreesOrPlants()
    {
        AssertThat(WallShade.Casts(MapFlags.IsItem, WallSprite, TallSprite)).IsFalse();
        AssertThat(WallShade.Casts(MapFlags.IsUsable, WallSprite, TallSprite)).IsFalse();
        AssertThat(WallShade.Casts(MapFlags.None, TreeSprite, TallSprite)).IsFalse();
        AssertThat(WallShade.Casts(MapFlags.None, ReedSprite, TallSprite)).IsFalse();
    }
}
