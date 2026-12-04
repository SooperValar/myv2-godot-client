using System;

namespace TheLastGate.World;

// How far the edge between two grounds wanders, as a shift of the map position, for the ground shader: soft sine
// waves with whole-number frequencies over 8 and 16 tiles, in several directions, so the edges don't line up with the
// tile grid. It repeats every 16 tiles, so it is worked out once into a table.
public static class GroundWarp
{
    public const int StepsPerTile = 32;
    public const int Side = LargePeriod * StepsPerTile;

    private const int LargePeriod = 16;
    private const int SmallPeriod = 8;
    private const double LargeWarp = 0.08;
    private const double SmallWarp = 0.18;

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

    private static readonly WaveSet SmallU = new(SmallWaves, SmallPeriod, 91);
    private static readonly WaveSet LargeU = new(LargeWaves, LargePeriod, 93);
    private static readonly WaveSet SmallV = new(SmallWaves, SmallPeriod, 97);
    private static readonly WaveSet LargeV = new(LargeWaves, LargePeriod, 95);
    private static readonly Lazy<(float[] U, float[] V)> Table = new(Build);

    public static (float[] U, float[] V) Shifts => Table.Value;

    private static (float[] U, float[] V) Build()
    {
        var shiftsU = new float[Side * Side];
        var shiftsV = new float[Side * Side];
        for (var row = 0; row < Side; row++)
        {
            for (var column = 0; column < Side; column++)
            {
                var (mapU, mapV) = ((column + 0.5) / StepsPerTile, (row + 0.5) / StepsPerTile);
                var offset = row * Side + column;
                shiftsU[offset] = (float)(SmallWarp * (SmallU.At(mapU, mapV) - 0.5)
                    + LargeWarp * (LargeU.At(mapU, mapV) - 0.5));
                shiftsV[offset] = (float)(SmallWarp * (SmallV.At(mapU, mapV) - 0.5)
                    + LargeWarp * (LargeV.At(mapU, mapV) - 0.5));
            }
        }

        return (shiftsU, shiftsV);
    }

    private readonly record struct Wave(int AlongU, int AlongV, double Amplitude);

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
