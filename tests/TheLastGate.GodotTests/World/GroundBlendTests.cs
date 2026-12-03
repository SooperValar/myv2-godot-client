using GdUnit4;
using TheLastGate.World;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.World;

[TestSuite]
public class GroundBlendTests
{
    private const int DiamondPixels = 256;

    [TestCase(551, "grass")]
    [TestCase(35004, "grass")]
    [TestCase(35720, "grass")]
    [TestCase(35702, "marsh grass")]
    [TestCase(35960, "marsh grass")]
    [TestCase(35001, "path")]
    [TestCase(35752, "marsh mud")]
    [TestCase(35803, "murky water")]
    public void Of_KnowsTheGroundOfAFloor(int floorSprite, string ground)
    {
        AssertThat(GroundKinds.Of(floorSprite)?.Name).IsEqual(ground);
    }

    [TestCase(35104)]
    [TestCase(35650)]
    [TestCase(1118)]
    public void Of_LeavesFloorsWithoutPiecesAlone(int floorSprite)
    {
        AssertThat(GroundKinds.Of(floorSprite)).IsNull();
    }

    [TestCase(0, 0, 40240)]
    [TestCase(1, 0, 40244)]
    [TestCase(0, 1, 40241)]
    [TestCase(447, 802, 40254)]
    public void PieceFor_FollowsTheMapPosition(int mapX, int mapY, int piece)
    {
        AssertThat(GroundKinds.PieceFor(GroundKinds.Grass, mapX, mapY)).IsEqual(piece);
    }

    [TestCase]
    public void NeedsBlend_OnlyWhereAnotherGroundIsNear()
    {
        var alone = Neighbourhood(GroundKinds.Grass);
        var unknownBeside = Neighbourhood(GroundKinds.Grass);
        unknownBeside[GroundBlend.Cell(1, 0)] = null;
        var pathBeside = Neighbourhood(GroundKinds.Grass);
        pathBeside[GroundBlend.Cell(-1, 1)] = GroundKinds.Path;

        AssertThat(GroundBlend.NeedsBlend(alone)).IsFalse();
        AssertThat(GroundBlend.NeedsBlend(unknownBeside)).IsFalse();
        AssertThat(GroundBlend.NeedsBlend(pathBeside)).IsTrue();
    }

    [TestCase]
    public void Pixels_FillTheWholeFloorDiamond()
    {
        var pixels = GroundBlend.Pixels(10, 20, BesidePath());

        AssertThat(pixels.Count).IsEqual(DiamondPixels);
        AssertThat(pixels.Select(pixel => (pixel.PixelX, pixel.PixelY)).Distinct().Count()).IsEqual(DiamondPixels);
    }

    [TestCase]
    public void Pixels_KeepTheMiddleOfATileItsOwnGround()
    {
        foreach (var mapX in Enumerable.Range(0, 16))
        {
            var pixels = GroundBlend.Pixels(mapX, 20, BesidePath());

            AssertThat(pixels.Single(pixel => pixel is { PixelX: 16, PixelY: 24 }).Kind).IsEqual(GroundKinds.Grass);
        }
    }

    [TestCase]
    public void Pixels_LetTheNeighbourIntoSomeEdges()
    {
        var intrusions = Enumerable.Range(0, 16)
            .Count(mapX => GroundBlend.Pixels(mapX, 20, BesidePath()).Any(pixel => pixel.Kind == GroundKinds.Path));

        AssertThat(intrusions).IsGreater(0);
    }

    [TestCase]
    public void Pixels_DarkenOnlyTheLowerGroundAlongAnEdge()
    {
        var pathTilePixels = Enumerable.Range(0, 16)
            .SelectMany(mapX => GroundBlend.Pixels(mapX, 20, Neighbourhood(GroundKinds.Path, GroundKinds.Grass)))
            .ToList();

        AssertThat(pathTilePixels.Any(pixel => pixel.Kind == GroundKinds.Path && pixel.Shade == GroundShade.Lip))
            .IsTrue();
        AssertThat(pathTilePixels.Any(pixel => pixel.Kind == GroundKinds.Grass && pixel.Shade == GroundShade.Lip))
            .IsFalse();
    }

    private static GroundKind?[] BesidePath() => Neighbourhood(GroundKinds.Grass, GroundKinds.Path);

    private static GroundKind?[] Neighbourhood(GroundKind centre, GroundKind towardsGreaterX)
    {
        var neighbourhood = Neighbourhood(centre);
        foreach (var stepY in new[] { -1, 0, 1 })
        {
            neighbourhood[GroundBlend.Cell(1, stepY)] = towardsGreaterX;
        }

        return neighbourhood;
    }

    private static GroundKind?[] Neighbourhood(GroundKind kind) =>
        Enumerable.Repeat<GroundKind?>(kind, GroundBlend.NeighbourhoodSize).ToArray();
}
