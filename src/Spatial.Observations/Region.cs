using System.Runtime.CompilerServices;
using Spatial.Objects;

namespace Spatial.Observations;

/// <summary>One immutable centre-sampled page. The owner chooses coverage, budget and retirement.</summary>
public sealed class Region<T> where T : unmanaged
{
    private readonly Reading<T>[] samples;
    private readonly int width, height;
    public Observation<T> Source { get; }
    public Box Bounds { get; }
    public int StepMm { get; }
    public bool Approximate { get; }
    public int Count => samples.Length;
    public long PayloadBytes => (long)Count * Unsafe.SizeOf<Reading<T>>();

    public Region(Observation<T> source, Box bounds, int stepMm, int maxSamples, bool allowApproximation = false)
    {
        bounds.Validate();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepMm);
        var box = source.Volume.Bounds;
        if (bounds.X < box.X || bounds.Y < box.Y || bounds.Z < box.Z ||
            bounds.EndX > box.EndX || bounds.EndY > box.EndY || bounds.EndZ > box.EndZ)
            throw new ArgumentOutOfRangeException(nameof(bounds));
        if (bounds.X % stepMm != 0 || bounds.Y % stepMm != 0 || bounds.Z % stepMm != 0 ||
            bounds.EndX % stepMm != 0 || bounds.EndY % stepMm != 0 || bounds.EndZ % stepMm != 0)
            throw new ArgumentException("Require whole aligned cells");
        Approximate = source.CellMm == 0 || source.CellMm % stepMm != 0;
        if (Approximate && !allowApproximation) throw new ArgumentException("Centre sampling may lose detail");
        (Source, Bounds, StepMm) = (source, bounds, stepMm);
        checked
        {
            width = (int)((bounds.EndX - bounds.X) / stepMm);
            height = (int)((bounds.EndY - bounds.Y) / stepMm);
            int depth = (int)((bounds.EndZ - bounds.Z) / stepMm);
            int n = width * height * depth;
            if (n > maxSamples) throw new ArgumentOutOfRangeException(nameof(maxSamples));
            samples = new Reading<T>[n];
        }
        int i = 0;
        for (long z = bounds.Z; z < bounds.EndZ; z += stepMm)
        for (long y = bounds.Y; y < bounds.EndY; y += stepMm)
        for (long x = bounds.X; x < bounds.EndX; x += stepMm)
            samples[i++] = source.Read(new Point(x + stepMm / 2, y + stepMm / 2, z + stepMm / 2));
    }

    /// <summary>Read this retained page. For current use validate Source first.
    /// Refining a coarse source cannot improve its effective resolution.</summary>
    public Reading<T> Read(Point p, int maxCellMm = int.MaxValue, bool allowApproximation = false)
    {
        if (maxCellMm < StepMm || maxCellMm < Source.CellMm || (Approximate && !allowApproximation))
            return Reading<T>.Absent(Status.Incompatible);
        if (!p.In(Bounds)) return Reading<T>.Absent(Status.Outside);
        int x = (int)((p.X - Bounds.X) / StepMm);
        int y = (int)((p.Y - Bounds.Y) / StepMm);
        int z = (int)((p.Z - Bounds.Z) / StepMm);
        return samples[x + width * (y + height * z)];
    }
}
