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
    private const double LipReach = 0.07;
    private const int LargePeriod = 16;
    private const int SmallPeriod = 8;
    private const double LargeWarp = 0.08;
    private const double SmallWarp = 0.18;
    private const int WarpStepsPerTile = 32;
    private const double PullRadius = 1.0;
    private const double CornerSharpness = 4;
    private const int BankHeight = 4;
    private const int BankShadowLength = 3;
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

    private static readonly (double Across, double Down)[] LipProbes =
        [(LipReach, 0), (-LipReach, 0), (0, LipReach), (0, -LipReach)];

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
        var pixels = new List<GroundPixel>(DiamondPixels.Length);
        foreach (var (pixelX, pixelY, across, down) in DiamondPixels)
        {
            var mapU = mapX + 0.5 + (across + down) / 2;
            var mapV = mapY + 0.5 + (across - down) / 2;
            var kind = GroundAt(mapX, mapY, mapU, mapV, centre, neighbourhood);
            if (kind.Sunken && BankAbove(mapX, mapY, mapU, mapV, centre, neighbourhood) is { } bank)
            {
                pixels.Add(
                    bank.Below <= BankHeight
                        ? new GroundPixel(pixelX, pixelY, kind, GroundShade.BankWall, bank.Below - 1)
                        : new GroundPixel(pixelX, pixelY, kind, GroundShade.BankShadow));
                continue;
            }

            pixels.Add(
                new GroundPixel(pixelX, pixelY, kind, ShadeAt(mapX, mapY, mapU, mapV, kind, centre, neighbourhood)));
        }

        return pixels;
    }

    // Sunken ground (water) shows the bank's earth face on its far side, the side up the screen: the land's edge is
    // the top of the wall, and below the wall the water lies in its shadow for a few pixels.
    private static (int Below, bool Unused)? BankAbove(
        int mapX,
        int mapY,
        double mapU,
        double mapV,
        GroundKind centre,
        ReadOnlySpan<GroundKind?> neighbourhood)
    {
        for (var pixelsUp = 1; pixelsUp <= BankHeight + BankShadowLength; pixelsUp++)
        {
            var above = GroundAt(
                mapX,
                mapY,
                mapU - pixelsUp * TileStepPerScreenPixel,
                mapV + pixelsUp * TileStepPerScreenPixel,
                centre,
                neighbourhood);
            if (!above.Sunken)
            {
                return (pixelsUp, false);
            }
        }

        return null;
    }

    private static GroundShade ShadeAt(
        int mapX,
        int mapY,
        double mapU,
        double mapV,
        GroundKind kind,
        GroundKind centre,
        ReadOnlySpan<GroundKind?> neighbourhood)
    {
        var lowerNearby = false;
        foreach (var (across, down) in LipProbes)
        {
            var nearby = GroundAt(mapX, mapY, mapU + across, mapV + down, centre, neighbourhood);
            if (nearby.EdgePriority > kind.EdgePriority)
            {
                return GroundShade.Lip;
            }

            lowerNearby |= nearby.EdgePriority < kind.EdgePriority;
        }

        return lowerNearby && kind.LiftsItsEdge ? GroundShade.Lifted : GroundShade.Plain;
    }

    // Each nearby tile pulls on a pixel by how close its centre is, and the ground pulling hardest wins: borders between
    // straight runs of tiles stay straight, and the steps of a diagonal border only soften a little (distance is measured
    // squarer than a circle, so corners stay fairly sharp).
    private static GroundKind GroundAt(
        int mapX,
        int mapY,
        double mapU,
        double mapV,
        GroundKind centre,
        ReadOnlySpan<GroundKind?> neighbourhood)
    {
        var (warpedU, warpedV) = Warp(mapU, mapV);
        Span<double> pulls = stackalloc double[NeighbourhoodSize];
        for (var stepY = -1; stepY <= 1; stepY++)
        {
            for (var stepX = -1; stepX <= 1; stepX++)
            {
                var acrossU = Math.Abs(warpedU - (mapX + stepX + 0.5));
                var acrossV = Math.Abs(warpedV - (mapY + stepY + 0.5));
                var distance = Math.Pow(
                    Math.Pow(acrossU, CornerSharpness) + Math.Pow(acrossV, CornerSharpness),
                    1.0 / CornerSharpness);
                var reach = Math.Max(0, 1 - distance * distance / (PullRadius * PullRadius));
                pulls[Cell(stepX, stepY)] = reach * reach;
            }
        }

        var strongest = centre;
        var strongestPull = -1.0;
        for (var cell = 0; cell < NeighbourhoodSize; cell++)
        {
            var kind = neighbourhood[cell] ?? centre;
            double pull = 0;
            for (var other = 0; other < NeighbourhoodSize; other++)
            {
                if ((neighbourhood[other] ?? centre) == kind)
                {
                    pull += pulls[other];
                }
            }

            if (pull > strongestPull)
            {
                strongest = kind;
                strongestPull = pull;
            }
        }

        return strongest;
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
