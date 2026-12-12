using System.Numerics;

namespace SpatialLab.Wind;

public enum WindInterpolation { Nearest, Bilinear }

/// <summary>Domain length of one complete repeat and independent pattern velocity, on X and Z.</summary>
public readonly record struct WindTextureMapping(double PeriodX, double PeriodZ, Vector2 Drift);

/// <summary>Immutable, periodic XZ velocity samples copied from caller storage in row-major order.</summary>
public sealed class WindTexture
{
    private readonly Vector2[] _samples;

    public WindTexture(int width, int height, ReadOnlySpan<Vector2> samples)
    {
        if (width <= 0 || height <= 0 || (long)width * height != samples.Length)
            throw new ArgumentException("Positive dimensions must match the sample count.", nameof(samples));
        _samples = samples.ToArray();
        foreach (var velocity in _samples)
            if (!float.IsFinite(velocity.X) || !float.IsFinite(velocity.Y))
                throw new ArgumentOutOfRangeException(nameof(samples), "Velocity components must be finite.");
        Width = width;
        Height = height;
    }

    public int Width { get; }
    public int Height { get; }
    public long PayloadBytes => (long)_samples.Length * 8;

    internal Vector3 Read(DomainPoint position, double time, WindTextureMapping mapping, WindInterpolation interpolation)
    {
        double x = Coordinate(position.X, mapping.Drift.X * time, mapping.PeriodX, Width);
        double z = Coordinate(position.Z, mapping.Drift.Y * time, mapping.PeriodZ, Height);
        if (interpolation == WindInterpolation.Nearest)
        {
            int column = (int)(x + .5), row = (int)(z + .5);
            var value = _samples[(row == Height ? 0 : row) * Width + (column == Width ? 0 : column)];
            return new(value.X, 0, value.Y);
        }

        int x0 = (int)x, z0 = (int)z;
        int x1 = x0 + 1 == Width ? 0 : x0 + 1;
        int z1 = z0 + 1 == Height ? 0 : z0 + 1;
        double tx = x - x0, tz = z - z0;
        var a = _samples[z0 * Width + x0];
        var b = _samples[z0 * Width + x1];
        var c = _samples[z1 * Width + x0];
        var d = _samples[z1 * Width + x1];
        return new(Blend(a.X, b.X, c.X, d.X, tx, tz), 0, Blend(a.Y, b.Y, c.Y, d.Y, tx, tz));
    }

    private static double Coordinate(double position, double travel, double period, int size)
    {
        if (!double.IsFinite(travel))
            throw new ArgumentOutOfRangeException("time", "Pattern travel exceeds the finite numerical range.");
        // Reduce position and travel separately so a small drift survives a very large domain origin.
        double normalized = position % period / period - travel % period / period;
        double sample = (normalized - Math.Floor(normalized)) * size;
        return sample < size ? sample : 0;
    }

    private static float Blend(float a, float b, float c, float d, double x, double z)
    {
        double first = a + ((double)b - a) * x, second = c + ((double)d - c) * x;
        return (float)(first + (second - first) * z);
    }
}
