using System;
using System.Collections.Generic;

namespace TheLastGate.World;

public enum GroundShade
{
    Plain,
    Lip,
    Lifted,
}

public readonly record struct GroundPixel(int PixelX, int PixelY, GroundKind Kind, GroundShade Shade);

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
    private const double LargeWarp = 0.25;
    private const double SmallWarp = 0.55;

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
            pixels.Add(
                new GroundPixel(pixelX, pixelY, kind, ShadeAt(mapX, mapY, mapU, mapV, kind, centre, neighbourhood)));
        }

        return pixels;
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

    private static GroundKind GroundAt(
        int mapX,
        int mapY,
        double mapU,
        double mapV,
        GroundKind centre,
        ReadOnlySpan<GroundKind?> neighbourhood)
    {
        var (warpedU, warpedV) = Warp(mapU, mapV);
        var stepX = Math.Clamp((int)Math.Floor(warpedU) - mapX, -1, 1);
        var stepY = Math.Clamp((int)Math.Floor(warpedV) - mapY, -1, 1);
        return neighbourhood[Cell(stepX, stepY)] ?? centre;
    }

    private static (double U, double V) Warp(double mapU, double mapV) =>
        (mapU + SmallWarp * (WarpSmallU.At(mapU, mapV) - 0.5) + LargeWarp * (WarpLargeU.At(mapU, mapV) - 0.5),
            mapV + SmallWarp * (WarpSmallV.At(mapU, mapV) - 0.5) + LargeWarp * (WarpLargeV.At(mapU, mapV) - 0.5));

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
