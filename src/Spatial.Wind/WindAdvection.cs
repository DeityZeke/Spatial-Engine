using System.Numerics;

namespace SpatialLab.Wind;

/// <summary>Deterministic tracer initialization and explicit Euler advection in a periodic domain box.</summary>
public static class WindAdvection
{
    /// <summary>Advances tracers with optional local steering and one retained occupancy publication. Tracers do not collide.</summary>
    public static void AdvanceDirectional(Span<DomainPoint> particles, WindDirectional wind, DomainBounds bounds, double windTime,
        double elapsedSeconds, WindDirectionalRegion? region = null)
    {
        WindDirectionalWork unused = default;
        AdvanceDirectionalCore<WindDirectional.Untracked>(particles, wind, bounds, windTime, elapsedSeconds, region, ref unused);
    }

    public static void AdvanceDirectionalTracked(Span<DomainPoint> particles, WindDirectional wind, DomainBounds bounds, double windTime,
        double elapsedSeconds, WindDirectionalRegion? region, ref WindDirectionalWork work) =>
        AdvanceDirectionalCore<WindDirectional.Tracked>(particles, wind, bounds, windTime, elapsedSeconds, region, ref work);

    private static void AdvanceDirectionalCore<T>(Span<DomainPoint> particles, WindDirectional wind, DomainBounds bounds, double time,
        double elapsed, WindDirectionalRegion? region, ref WindDirectionalWork work) where T : struct
    {
        ArgumentNullException.ThrowIfNull(wind);
        WindSource.ValidateTime(time);
        var extent = ValidateStep(bounds, elapsed);
        if (region is not null)
        {
            var context = region.GetReadContext(wind, time);
            for (int i = 0; i < particles.Length; i++)
            {
                var p = particles[i];
                particles[i] = Step(p, region.ReadVelocity<T>(wind, p, time, context, ref work), bounds, extent, elapsed);
            }
            return;
        }
        for (int i = 0; i < particles.Length; i++)
        {
            var p = particles[i];
            var velocity = wind.Read<T>(p, time, [], out _, ref work).Velocity;
            particles[i] = Step(p, velocity, bounds, extent, elapsed);
        }
    }

    /// <summary>Advances tracers through influenced wind using one acquired occupancy view for the entire step. No collision is applied.</summary>
    public static void AdvanceSheltered(Span<DomainPoint> particles, WindShelter shelter, DomainBounds bounds, double windTime,
        double elapsedSeconds, WindShelterLayer? layer = null)
    {
        WindShelterWork ignored = default;
        AdvanceShelteredCore<WindShelterLayer.Untracked>(particles, shelter, bounds, windTime, elapsedSeconds, layer, ref ignored);
    }

    public static void AdvanceShelteredTracked(Span<DomainPoint> particles, WindShelter shelter, DomainBounds bounds, double windTime,
        double elapsedSeconds, WindShelterLayer? layer, ref WindShelterWork work) =>
        AdvanceShelteredCore<WindShelterLayer.Tracked>(particles, shelter, bounds, windTime, elapsedSeconds, layer, ref work);

    private static void AdvanceShelteredCore<T>(Span<DomainPoint> particles, WindShelter shelter, DomainBounds bounds, double windTime,
        double elapsedSeconds, WindShelterLayer? layer, ref WindShelterWork work) where T : struct
    {
        ArgumentNullException.ThrowIfNull(shelter);
        WindSource.ValidateTime(windTime);
        var extent = ValidateStep(bounds, elapsedSeconds);
        if (layer is not null)
        {
            for (int i = 0; i < particles.Length; i++)
            {
                var p = particles[i];
                particles[i] = Step(p, layer.Read<T>(shelter, p, windTime, ref work).Velocity, bounds, extent, elapsedSeconds);
            }
            return;
        }

        for (int i = 0; i < particles.Length; i++)
        {
            var p = particles[i];
            var sample = typeof(T) == typeof(WindShelterLayer.Tracked) ? shelter.SampleAtTimeTracked(p, windTime, ref work) : shelter.SampleAtTime(p, windTime);
            particles[i] = Step(p, sample.Velocity, bounds, extent, elapsedSeconds);
        }
    }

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
        if (sampling == WindSampling.Direct)
        {
            for (int i = 0; i < particles.Length; i++)
            {
                var p = particles[i];
                particles[i] = Step(p, source.Read(p, time), bounds, extent, elapsedSeconds);
            }
            return;
        }

        var quantizer = field.Lattice.PrepareQuantization(field.EvaluationDepth);
        for (int i = 0; i < particles.Length; i++)
        {
            var p = particles[i];
            particles[i] = Step(p, WindField.ReadQuantized(source, quantizer, p, time), bounds, extent, elapsedSeconds);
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

    /// <summary>Advances with a consumer-owned region at its explicitly bound sample time.</summary>
    public static void AdvancePrepared(Span<DomainPoint> particles, WindRegionSampler region, DomainBounds bounds, double elapsedSeconds)
    {
        ArgumentNullException.ThrowIfNull(region);
        _ = region.SampleTime;
        var extent = ValidateStep(bounds, elapsedSeconds);
        for (int i = 0; i < particles.Length; i++)
        {
            var p = particles[i];
            particles[i] = Step(p, region.Sample(p), bounds, extent, elapsedSeconds);
        }
    }

    /// <summary>Diagnostic prepared advection with explicit lookup and source-work counters.</summary>
    public static void AdvancePreparedTracked(Span<DomainPoint> particles, WindRegionSampler region, DomainBounds bounds,
        double elapsedSeconds, ref WindPreparationWork work)
    {
        ArgumentNullException.ThrowIfNull(region);
        _ = region.SampleTime;
        var extent = ValidateStep(bounds, elapsedSeconds);
        for (int i = 0; i < particles.Length; i++)
        {
            var p = particles[i];
            particles[i] = Step(p, region.SampleTracked(p, ref work), bounds, extent, elapsedSeconds);
        }
    }

    /// <summary>Experimental discrete processing for coherent input. Reuses the source value of consecutive positions in one XZ cell.</summary>
    public static void AdvanceCoherent(Span<DomainPoint> particles, WindField field, DomainBounds bounds, double time, double elapsedSeconds)
    {
        var source = field.Source;
        if (!source.IsHeightIndependent)
        {
            Advance(particles, field, bounds, time, elapsedSeconds, WindSampling.Discrete);
            return;
        }
        WindSource.ValidateTime(time);
        var extent = ValidateStep(bounds, elapsedSeconds);
        var quantizer = field.Lattice.PrepareQuantization(field.EvaluationDepth);
        GridPoint previous = new(long.MinValue, 0, 0);
        Vector3 velocity = default;
        for (int i = 0; i < particles.Length; i++)
        {
            var p = particles[i];
            var cell = quantizer.GetHorizontalIndices(p);
            if (cell != previous)
            {
                previous = cell;
                velocity = source.Read(quantizer.GetCenter(cell), time);
            }
            particles[i] = Step(p, velocity, bounds, extent, elapsedSeconds);
        }
    }

    internal static void AdvanceR20(Span<DomainPoint> particles, WindField field, DomainBounds bounds, double time, double elapsedSeconds)
    {
        var source = field.Source;
        var extent = ValidateStep(bounds, elapsedSeconds);
        WindSource.ValidateTime(time);
        for (int i = 0; i < particles.Length; i++)
        {
            var p = particles[i];
            var center = field.Lattice.GetCenter(field.Lattice.Resolve(p, field.EvaluationDepth));
            particles[i] = Step(p, source.Read(center, time), bounds, extent, elapsedSeconds);
        }
    }

    internal static DomainPoint Step(DomainPoint p, Vector3 velocity, DomainBounds bounds, DomainPoint extent, double elapsed) => new(
        Wrap(Math.FusedMultiplyAdd(velocity.X, elapsed, p.X), bounds.Min.X, bounds.Max.X, extent.X),
        Wrap(Math.FusedMultiplyAdd(velocity.Y, elapsed, p.Y), bounds.Min.Y, bounds.Max.Y, extent.Y),
        Wrap(Math.FusedMultiplyAdd(velocity.Z, elapsed, p.Z), bounds.Min.Z, bounds.Max.Z, extent.Z));

    private static double Wrap(double value, double min, double max, double width)
    {
        if (value >= min && value < max) return value;
        double offset = value - min;
        if (!double.IsFinite(offset))
        {
            if (!double.IsFinite(value))
                throw new ArgumentOutOfRangeException(nameof(value), "Particle displacement exceeds the finite numerical range.");
            offset = PositiveRemainder(value, width) - PositiveRemainder(min, width);
        }
        offset %= width;
        double wrapped = offset < 0 ? max + offset : min + offset;
        return wrapped < max ? Math.Max(min, wrapped) : Math.BitDecrement(max);

        static double PositiveRemainder(double input, double period)
        {
            double remainder = input % period;
            return remainder < 0 ? period + remainder : remainder;
        }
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
