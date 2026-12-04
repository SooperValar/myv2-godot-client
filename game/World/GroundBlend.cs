using System;
using System.Collections.Generic;

namespace TheLastGate.World;

public enum GroundShade
{
    Plain,
    Lip,
    Lifted,
    BankWall,
    BankShadow,
    DeckEdge,
    CurbFace,
}

public readonly record struct GroundPixel(int PixelX, int PixelY, GroundKind Kind, GroundShade Shade, int Depth = 0);

public static class GroundBlend
{
    public const int NeighbourhoodSize = 9;
    public const int CentreCell = 4;

    private const int SpriteSize = 32;
    private const int DiamondCentreRow = 24;
    private const int DiamondFirstRow = 17;
    private const double HalfTileWidth = 16;
    private const double HalfTileHeight = 8;
    private const int LargePeriod = 16;
    private const int SmallPeriod = 8;
    private const double LargeWarp = 0.08;
    private const double SmallWarp = 0.18;
    private const int WarpStepsPerTile = 32;
    private const double PullRadius = 1.0;
    private const double CornerSharpness = 4;
    private const int BankHeight = 4;
    private const int BankShadowLength = 3;
    private const int RaisedFaceHeight = 3;
    private const int RaisedShadowLength = 2;

    // Within this of its own tile's centre the own tile out-pulls any three neighbours together.
    private const double OwnGroundReach = 0.3;
    private const double TileStepPerScreenPixel = 1.0 / 16;
    private const int WarpTableSide = LargePeriod * WarpStepsPerTile;

    private static readonly Wave[] LargeWaves =
    [
        new(1, 0, 1), new(0, 1, 1), new(1, 1, 0.8), new(1, -1, 0.8), new(2, 1, 0.5), new(1, 2, 0.5),
        new(2, -1, 0.45), new(1, -2, 0.45), new(3, 1, 0.25), new(1, 3, 0.25),
    ];

    private static readonly Wave[] SmallWaves =
    [
        new(3, 2, 1), new(2, 3, 1), new(3, -2, 0.9), new(2, -3, 0.9), new(4, 1, 0.6), new(1, 4, 0.6),
        new(5, 2, 0.4), new(2, 5, 0.4), new(4, -3, 0.4),
    ];

    private static readonly WaveSet WarpSmallU = new(SmallWaves, SmallPeriod, 91);
    private static readonly WaveSet WarpLargeU = new(LargeWaves, LargePeriod, 93);
    private static readonly WaveSet WarpSmallV = new(SmallWaves, SmallPeriod, 97);
    private static readonly WaveSet WarpLargeV = new(LargeWaves, LargePeriod, 95);
    private static readonly Lazy<(float[] U, float[] V)> WarpTable = new(BuildWarpTable);

    private static readonly (int StepX, int StepY)[] LipSteps = [(1, 0), (-1, 0), (0, 1), (0, -1)];

    private static readonly (int PixelX, int PixelY, double Across, double Down)[] DiamondPixels = Diamond();

    public static int Cell(int stepX, int stepY) => (stepY + 1) * 3 + stepX + 1;

    public static bool NeedsBlend(ReadOnlySpan<GroundKind?> neighbourhood)
    {
        var centre = neighbourhood[CentreCell];
        if (centre == null)
        {
            return false;
        }

        foreach (var kind in neighbourhood)
        {
            if (kind != null && kind != centre)
            {
                return true;
            }
        }

        return false;
    }

    public static List<GroundPixel> Pixels(int mapX, int mapY, ReadOnlySpan<GroundKind?> neighbourhood)
    {
        var centre = neighbourhood[CentreCell]
            ?? throw new ArgumentException("The centre tile has no ground.", nameof(neighbourhood));
        var kinds = new PixelKinds(mapX, mapY, centre);
        var pixels = new List<GroundPixel>(DiamondPixels.Length);
        foreach (var (pixelX, pixelY, _, _) in DiamondPixels)
        {
            var kind = kinds.At(pixelX, pixelY, neighbourhood);
            pixels.Add(
                EdgeAbove(pixelX, pixelY, kind, kinds, neighbourhood) is { } edge
                    ? edge.Shade(pixelX, pixelY, kind)
                    : new GroundPixel(pixelX, pixelY, kind, ShadeAt(pixelX, pixelY, kind, kinds, neighbourhood)));
        }

        return pixels;
    }

    // Ground shows the face of whatever stands above it just up the screen, and lies in its shadow for a few pixels
    // below that: paving shows its curb, a deck its boards' edge, and sunken ground (water) shows the earth bank under
    // the land on its far side.
    private static Edge? EdgeAbove(
        int pixelX,
        int pixelY,
        GroundKind kind,
        PixelKinds kinds,
        ReadOnlySpan<GroundKind?> neighbourhood)
    {
        var reach = kind.Sunken ? BankHeight + BankShadowLength : RaisedFaceHeight + RaisedShadowLength;
        for (var pixelsUp = 1; pixelsUp <= reach; pixelsUp++)
        {
            if (kinds.RaisedAt(pixelX, pixelY - pixelsUp, neighbourhood) is { } raised)
            {
                return pixelsUp <= RaisedFaceHeight
                    ? new Edge(raised == GroundKinds.Paved ? GroundShade.CurbFace : GroundShade.DeckEdge, pixelsUp - 1)
                    : pixelsUp <= RaisedFaceHeight + RaisedShadowLength
                        ? new Edge(GroundShade.BankShadow, 0)
                        : null;
            }

            if (kind.Sunken && !kinds.At(pixelX, pixelY - pixelsUp, neighbourhood).Sunken)
            {
                return pixelsUp <= BankHeight
                    ? new Edge(GroundShade.BankWall, pixelsUp - 1)
                    : new Edge(GroundShade.BankShadow, 0);
            }
        }

        return null;
    }

    private static GroundShade ShadeAt(
        int pixelX,
        int pixelY,
        GroundKind kind,
        PixelKinds kinds,
        ReadOnlySpan<GroundKind?> neighbourhood)
    {
        var lowerNearby = false;
        foreach (var (stepX, stepY) in LipSteps)
        {
            var nearby = kinds.At(pixelX + stepX, pixelY + stepY, neighbourhood);
            if (nearby.EdgePriority > kind.EdgePriority)
            {
                return GroundShade.Lip;
            }

            lowerNearby |= nearby.EdgePriority < kind.EdgePriority;
        }

        return lowerNearby && kind.LiftsItsEdge ? GroundShade.Lifted : GroundShade.Plain;
    }

    private static (double U, double V) MapPoint(int mapX, int mapY, int pixelX, int pixelY)
    {
        var across = (pixelX + 0.5 - HalfTileWidth) / HalfTileWidth;
        var down = (pixelY - DiamondCentreRow) / HalfTileHeight;
        return (mapX + 0.5 + (across + down) / 2, mapY + 0.5 + (across - down) / 2);
    }

    // Each nearby tile pulls on a pixel by how close its centre is, and the ground pulling hardest wins: borders between
    // straight runs of tiles stay straight, and the steps of a diagonal border only soften a little (distance is measured
    // squarer than a circle, so corners stay fairly sharp). A deck never pulls: its own floor is drawn over the edge.
    private static GroundKind GroundAt(
        int mapX,
        int mapY,
        double mapU,
        double mapV,
        GroundKind centre,
        ReadOnlySpan<GroundKind?> neighbourhood)
    {
        var (warpedU, warpedV) = Warp(mapU, mapV);
        if (Math.Abs(warpedU - (mapX + 0.5)) <= OwnGroundReach && Math.Abs(warpedV - (mapY + 0.5)) <= OwnGroundReach)
        {
            return centre;
        }

        Span<double> pullOfKind = stackalloc double[NeighbourhoodSize];
        var strongest = CentreCell;
        for (var stepY = -1; stepY <= 1; stepY++)
        {
            for (var stepX = -1; stepX <= 1; stepX++)
            {
                var cell = Cell(stepX, stepY);
                var acrossU = warpedU - (mapX + stepX + 0.5);
                var acrossV = warpedV - (mapY + stepY + 0.5);
                var (squareU, squareV) = (acrossU * acrossU, acrossV * acrossV);
                var reach = Math.Max(
                    0,
                    1 - Math.Sqrt(squareU * squareU + squareV * squareV) / (PullRadius * PullRadius));
                var owner = FirstCellOfKind(KindOf(cell, centre, neighbourhood), cell, centre, neighbourhood);
                pullOfKind[owner] += reach * reach;
                if (pullOfKind[owner] > pullOfKind[strongest])
                {
                    strongest = owner;
                }
            }
        }

        return KindOf(strongest, centre, neighbourhood);
    }

    private static GroundKind KindOf(int cell, GroundKind centre, ReadOnlySpan<GroundKind?> neighbourhood) =>
        neighbourhood[cell] is { Raised: false } kind ? kind : centre;

    private static int FirstCellOfKind(
        GroundKind kind,
        int cell,
        GroundKind centre,
        ReadOnlySpan<GroundKind?> neighbourhood)
    {
        if (kind == centre)
        {
            return CentreCell;
        }

        for (var earlier = 0; earlier < cell; earlier++)
        {
            if (KindOf(earlier, centre, neighbourhood) == kind)
            {
                return earlier;
            }
        }

        return cell;
    }

    // The edge shape repeats every LargePeriod tiles, so it is worked out once into a table instead of for every pixel.
    private static (double U, double V) Warp(double mapU, double mapV)
    {
        var column = WarpTableIndex(mapU);
        var row = WarpTableIndex(mapV);
        var offset = row * WarpTableSide + column;
        return (mapU + WarpTable.Value.U[offset], mapV + WarpTable.Value.V[offset]);
    }

    private static int WarpTableIndex(double mapCoordinate)
    {
        var withinPeriod = mapCoordinate % LargePeriod;
        if (withinPeriod < 0)
        {
            withinPeriod += LargePeriod;
        }

        return Math.Min(WarpTableSide - 1, (int)(withinPeriod * WarpStepsPerTile));
    }

    private static (float[] U, float[] V) BuildWarpTable()
    {
        var shiftsU = new float[WarpTableSide * WarpTableSide];
        var shiftsV = new float[WarpTableSide * WarpTableSide];
        for (var row = 0; row < WarpTableSide; row++)
        {
            for (var column = 0; column < WarpTableSide; column++)
            {
                var (mapU, mapV) = ((column + 0.5) / WarpStepsPerTile, (row + 0.5) / WarpStepsPerTile);
                var offset = row * WarpTableSide + column;
                shiftsU[offset] = (float)(SmallWarp * (WarpSmallU.At(mapU, mapV) - 0.5)
                    + LargeWarp * (WarpLargeU.At(mapU, mapV) - 0.5));
                shiftsV[offset] = (float)(SmallWarp * (WarpSmallV.At(mapU, mapV) - 0.5)
                    + LargeWarp * (WarpLargeV.At(mapU, mapV) - 0.5));
            }
        }

        return (shiftsU, shiftsV);
    }

    private static (int, int, double, double)[] Diamond()
    {
        var pixels = new List<(int, int, double, double)>();
        for (var pixelY = DiamondFirstRow; pixelY < SpriteSize; pixelY++)
        {
            for (var pixelX = 0; pixelX < SpriteSize; pixelX++)
            {
                var across = (pixelX + 0.5 - HalfTileWidth) / HalfTileWidth;
                var down = (pixelY - DiamondCentreRow) / HalfTileHeight;
                if (Math.Abs(across) + Math.Abs(down) <= 1.0 + 1e-9)
                {
                    pixels.Add((pixelX, pixelY, across, down));
                }
            }
        }

        return [.. pixels];
    }

    private readonly record struct Edge(GroundShade Kind, int Depth)
    {
        public GroundPixel Shade(int pixelX, int pixelY, GroundKind ground) => new(pixelX, pixelY, ground, Kind, Depth);
    }

    // The ground of every pixel of a tile, and of the pixels just around its diamond, worked out once: the lip and the
    // bank look at the pixels beside and above.
    private sealed class PixelKinds(int mapX, int mapY, GroundKind centre)
    {
        private const int Margin = BankHeight + BankShadowLength + 1;
        private const int Width = SpriteSize + 2 * Margin;
        private readonly GroundKind centre = centre;
        private readonly GroundKind?[] kinds = new GroundKind?[Width * Width];
        private readonly int mapX = mapX;
        private readonly int mapY = mapY;

        public GroundKind At(int pixelX, int pixelY, ReadOnlySpan<GroundKind?> neighbourhood)
        {
            var index = (pixelY + Margin) * Width + pixelX + Margin;
            if (kinds[index] is { } known)
            {
                return known;
            }

            var (mapU, mapV) = MapPoint(mapX, mapY, pixelX, pixelY);
            var kind = GroundAt(mapX, mapY, mapU, mapV, centre, neighbourhood);
            kinds[index] = kind;
            return kind;
        }

        public GroundKind? RaisedAt(int pixelX, int pixelY, ReadOnlySpan<GroundKind?> neighbourhood)
        {
            var (mapU, mapV) = MapPoint(mapX, mapY, pixelX, pixelY);
            var stepX = Math.Clamp((int)Math.Floor(mapU) - mapX, -1, 1);
            var stepY = Math.Clamp((int)Math.Floor(mapV) - mapY, -1, 1);
            return neighbourhood[Cell(stepX, stepY)] is { Raised: true } raised ? raised : null;
        }
    }

    private readonly record struct Wave(int AlongU, int AlongV, double Amplitude);

    // Whole-number frequencies over a period of tiles, in several directions, give soft shapes that don't line up
    // with the tile grid.
    private sealed class WaveSet
    {
        private readonly int period;
        private readonly double[] phases;
        private readonly double totalAmplitude;
        private readonly Wave[] waves;

        public WaveSet(Wave[] waves, int period, int seed)
        {
            this.waves = waves;
            this.period = period;
            phases = new double[waves.Length];
            for (var waveIndex = 0; waveIndex < waves.Length; waveIndex++)
            {
                var mixed = unchecked((uint)(seed * 374761393 + waveIndex * 668265263));
                mixed = unchecked((mixed ^ (mixed >> 13)) * 1274126177u);
                phases[waveIndex] = (mixed ^ (mixed >> 16)) % 65536 / 65536.0 * Math.Tau;
                totalAmplitude += waves[waveIndex].Amplitude;
            }
        }

        public double At(double mapU, double mapV)
        {
            double sum = 0;
            for (var waveIndex = 0; waveIndex < waves.Length; waveIndex++)
            {
                var wave = waves[waveIndex];
                sum += wave.Amplitude * Math.Sin(
                    Math.Tau * (wave.AlongU * mapU + wave.AlongV * mapV) / period + phases[waveIndex]);
            }

            return 0.5 + 0.5 * sum / totalAmplitude;
        }
    }
}
