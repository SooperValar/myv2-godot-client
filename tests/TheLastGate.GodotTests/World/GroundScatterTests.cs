using GdUnit4;
using TheLastGate.World;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.World;

[TestSuite]
public class GroundScatterTests
{
    private const int FirstGrassTuft = 40320;
    private const int LastGrassTuft = 40327;

    [TestCase]
    public void SpriteFor_LeavesPathsMudWaterAndOtherFloorsBare()
    {
        foreach (var kind in new[] { GroundKinds.Path, GroundKinds.MarshMud, GroundKinds.MurkyWater, null })
        {
            AssertThat(Enumerable.Range(0, 400).Count(mapX => GroundScatter.SpriteFor(kind, mapX, 50) != 0)).IsEqual(0);
        }
    }

    [TestCase]
    public void SpriteFor_ScattersTuftsOverSomeGrass()
    {
        var sprites = Enumerable.Range(0, 1000)
            .Select(mapX => GroundScatter.SpriteFor(GroundKinds.Grass, mapX, 7))
            .Where(sprite => sprite != 0)
            .ToList();

        AssertThat(sprites.Count).IsBetween(100, 200);
        AssertThat(sprites.All(sprite => sprite is >= FirstGrassTuft and <= LastGrassTuft)).IsTrue();
    }

    [TestCase]
    public void SpriteFor_IsTheSameEveryTimeForAPlace()
    {
        AssertThat(GroundScatter.SpriteFor(GroundKinds.MarshGrass, 431, 760))
            .IsEqual(GroundScatter.SpriteFor(GroundKinds.MarshGrass, 431, 760));
    }
}
