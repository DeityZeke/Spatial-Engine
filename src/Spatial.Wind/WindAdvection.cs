using System.Numerics;

namespace SpatialLab.Wind;

/// <summary>Deterministic tracer initialization and explicit Euler advection in a periodic domain box.</summary>
public static class WindAdvection
{
    public static void Initialize(Span<DomainPoint> particles, DomainBounds bounds, uint seed)
    {
        var extent = ValidateBounds(bounds);
        for (int i = 0; i < particles.Length; i++)
        {
            particles[i] = new(At(bounds.Min.X, bounds.Max.X, extent.X),
                At(bounds.Min.Y, bounds.Max.Y, extent.Y), At(bounds.Min.Z, bounds.Max.Z, extent.Z));
        }

        double At(double min, double max, double width)
        {
            seed = unchecked(seed * 1664525 + 1013904223);
            return Math.Min(min + width * (seed * (1.0 / 4294967296.0)), Math.BitDecrement(max));
        }
    }

    public static void Advance(Span<DomainPoint> particles, WindField field, DomainBounds bounds,
        double time, double elapsedSeconds, WindSampling sampling = WindSampling.Direct)
    {
        var source = field.Source;
        var extent = ValidateStep(bounds, elapsedSeconds);
        WindField.ValidateBatch(0, 0, time, sampling);
        for (int i = 0; i < particles.Length; i++)
        {
            var p = particles[i];
            var velocity = field.Read(source, p, time, sampling);
            particles[i] = Step(p, velocity, bounds, extent, elapsedSeconds);
        }
    }

    /// <summary>Direct uniform-velocity control for the same integration and wrapping policy.</summary>
    public static void AdvanceUniform(Span<DomainPoint> particles, Vector3 velocity, DomainBounds bounds, double elapsedSeconds)
    {
        var extent = ValidateStep(bounds, elapsedSeconds);
        if (!(float.IsFinite(velocity.X) && float.IsFinite(velocity.Y) && float.IsFinite(velocity.Z)))
            throw new ArgumentOutOfRangeException(nameof(velocity));
        for (int i = 0; i < particles.Length; i++)
            particles[i] = Step(particles[i], velocity, bounds, extent, elapsedSeconds);
    }

    private static DomainPoint Step(DomainPoint p, Vector3 velocity, DomainBounds bounds, DomainPoint extent, double elapsed) => new(
        Wrap(Math.FusedMultiplyAdd(velocity.X, elapsed, p.X), bounds.Min.X, bounds.Max.X, extent.X),
        Wrap(Math.FusedMultiplyAdd(velocity.Y, elapsed, p.Y), bounds.Min.Y, bounds.Max.Y, extent.Y),
        Wrap(Math.FusedMultiplyAdd(velocity.Z, elapsed, p.Z), bounds.Min.Z, bounds.Max.Z, extent.Z));

    private static double Wrap(double value, double min, double max, double width)
    {
        if (value >= min && value < max) return value;
        double offset = value - min;
        if (!double.IsFinite(offset))
            throw new ArgumentOutOfRangeException(nameof(value), "Particle displacement exceeds the finite numerical range.");
        offset %= width;
        double wrapped = offset < 0 ? max + offset : min + offset;
        return wrapped < max ? wrapped : min;
    }

    private static DomainPoint ValidateStep(DomainBounds bounds, double elapsed)
    {
        if (!double.IsFinite(elapsed) || elapsed < 0)
            throw new ArgumentOutOfRangeException(nameof(elapsed));
        return ValidateBounds(bounds);
    }

    private static DomainPoint ValidateBounds(DomainBounds bounds)
    {
        DomainPoint area = new(bounds.Max.X - bounds.Min.X, bounds.Max.Y - bounds.Min.Y, bounds.Max.Z - bounds.Min.Z);
        if (!(area.X > 0 && area.Y > 0 && area.Z > 0 &&
              double.IsFinite(area.X) && double.IsFinite(area.Y) && double.IsFinite(area.Z)))
            throw new ArgumentOutOfRangeException(nameof(bounds), "Each particle period must be finite and positive.");
        return area;
    }
}
