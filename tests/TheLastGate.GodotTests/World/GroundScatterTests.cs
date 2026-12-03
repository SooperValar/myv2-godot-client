using GdUnit4;
using TheLastGate.World;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.World;

[TestSuite]
public class GroundScatterTests
{
    private const int FirstScatterSprite = 40320;
    private const int LastScatterSprite = 40359;

    [TestCase(GroundPainter.FirstPaintedKey)]
    [TestCase(551)]
    [TestCase(1118)]
    public void SpriteFor_LeavesEverythingButPlainGroundPiecesBare(int shownFloor)
    {
        var scattered = Enumerable.Range(0, 400).Count(mapX => GroundScatter.SpriteFor(shownFloor, mapX, 50) != 0);

        AssertThat(scattered).IsEqual(0);
    }

    [TestCase]
    public void SpriteFor_ScattersSomeGrassWithItsOwnThings()
    {
        var sprites = Enumerable.Range(0, 1000)
            .Select(mapX => GroundScatter.SpriteFor(GroundKinds.PieceFor(GroundKinds.Grass, mapX, 7), mapX, 7))
            .Where(sprite => sprite != 0)
            .ToList();

        AssertThat(sprites.Count).IsBetween(150, 300);
        AssertThat(sprites.All(sprite => sprite is >= FirstScatterSprite and <= LastScatterSprite)).IsTrue();
    }

    [TestCase]
    public void SpriteFor_IsTheSameEveryTimeForAPlace()
    {
        var piece = GroundKinds.PieceFor(GroundKinds.MarshGrass, 431, 760);

        AssertThat(GroundScatter.SpriteFor(piece, 431, 760)).IsEqual(GroundScatter.SpriteFor(piece, 431, 760));
    }
}
