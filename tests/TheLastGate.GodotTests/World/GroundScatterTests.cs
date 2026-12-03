using GdUnit4;
using TheLastGate.World;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.World;

[TestSuite]
public class GroundScatterTests
{
    private const int FirstGrassTuft = 40320;
    private const int LastGrassTuft = 40327;

    [TestCase(GroundPainter.FirstPaintedKey)]
    [TestCase(551)]
    [TestCase(40272)]
    [TestCase(40304)]
    [TestCase(1118)]
    public void SpriteFor_LeavesEverythingButPlainGroundPiecesBare(int shownFloor)
    {
        var scattered = Enumerable.Range(0, 400).Count(mapX => GroundScatter.SpriteFor(shownFloor, mapX, 50) != 0);

        AssertThat(scattered).IsEqual(0);
    }

    [TestCase]
    public void SpriteFor_ScattersTuftsOverSomeGrass()
    {
        var sprites = Enumerable.Range(0, 1000)
            .Select(mapX => GroundScatter.SpriteFor(GroundKinds.PieceFor(GroundKinds.Grass, mapX, 7), mapX, 7))
            .Where(sprite => sprite != 0)
            .ToList();

        AssertThat(sprites.Count).IsBetween(100, 200);
        AssertThat(sprites.All(sprite => sprite is >= FirstGrassTuft and <= LastGrassTuft)).IsTrue();
    }

    [TestCase]
    public void SpriteFor_IsTheSameEveryTimeForAPlace()
    {
        var piece = GroundKinds.PieceFor(GroundKinds.MarshGrass, 431, 760);

        AssertThat(GroundScatter.SpriteFor(piece, 431, 760)).IsEqual(GroundScatter.SpriteFor(piece, 431, 760));
    }
}
