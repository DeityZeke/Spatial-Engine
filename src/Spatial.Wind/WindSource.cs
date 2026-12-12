using System.Numerics;

namespace SpatialLab.Wind;

public enum WindRepresentation { Constant, Procedural, Texture }

/// <summary>Spatial and temporal frequencies are cycles per domain unit and cycles per second.</summary>
public readonly record struct WindWaves(Vector3 Mean, Vector3 Amplitude, double SpatialFrequency, double TemporalFrequency, int Seed);

/// <summary>An immutable source. Time is supplied in seconds to each sampling call.</summary>
public sealed class WindSource
{
    private readonly WindWaves _waves;
    private readonly WindTextureMapping _mapping;
    private readonly WindInterpolation _interpolation;
    private readonly double _phase;

    private WindSource(WindRepresentation representation, WindWaves waves, WindTexture? texture = null,
        WindTextureMapping mapping = default, WindInterpolation interpolation = default)
    {
        Representation = representation;
        _waves = waves;
        TextureBacking = texture;
        _mapping = mapping;
        _interpolation = interpolation;
        _phase = unchecked((uint)waves.Seed * 2654435761u) * (1.0 / 4294967296.0);
    }

    public WindRepresentation Representation { get; }
    public WindTexture? TextureBacking { get; }
    internal bool IsHeightIndependent => Representation is WindRepresentation.Constant or WindRepresentation.Procedural or WindRepresentation.Texture;

    public static WindSource Constant(Vector3 velocity)
    {
        ValidateVector(velocity, nameof(velocity));
        return new(WindRepresentation.Constant, new(velocity, default, 0, 0, 0));
    }

    public static WindSource Procedural(WindWaves waves)
    {
        ValidateVector(waves.Mean, nameof(waves));
        ValidateVector(waves.Amplitude, nameof(waves));
        if (!double.IsFinite(waves.SpatialFrequency) || waves.SpatialFrequency < 0 ||
            !double.IsFinite(waves.TemporalFrequency) || waves.TemporalFrequency < 0 ||
            !Fits(waves.Mean.X, waves.Amplitude.X) || !Fits(waves.Mean.Y, waves.Amplitude.Y) || !Fits(waves.Mean.Z, waves.Amplitude.Z))
            throw new ArgumentOutOfRangeException(nameof(waves), "Frequencies and the complete velocity range must be finite.");
        return new(WindRepresentation.Procedural, waves);

        static bool Fits(float mean, float amplitude) => Math.Abs((double)mean) + Math.Abs((double)amplitude) <= float.MaxValue;
    }

    public static WindSource FromTexture(WindTexture texture, WindTextureMapping mapping, WindInterpolation interpolation)
    {
        ArgumentNullException.ThrowIfNull(texture);
        if (!(double.IsFinite(mapping.PeriodX) && mapping.PeriodX > 0 &&
              double.IsFinite(mapping.PeriodZ) && mapping.PeriodZ > 0 &&
              float.IsFinite(mapping.Drift.X) && float.IsFinite(mapping.Drift.Y)))
            throw new ArgumentOutOfRangeException(nameof(mapping), "Periods must be positive and all mapping values finite.");
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)interpolation, (uint)WindInterpolation.Bilinear, nameof(interpolation));
        return new(WindRepresentation.Texture, default, texture, mapping, interpolation);
    }

    public Vector3 Sample(DomainPoint position, double time)
    {
        ValidateTime(time);
        return Read(position, time);
    }

    internal Vector3 Read(DomainPoint position, double time)
    {
        if (!(double.IsFinite(position.X) && double.IsFinite(position.Y) && double.IsFinite(position.Z)))
            throw new ArgumentOutOfRangeException(nameof(position), "Domain positions must be finite.");

        return Representation switch
        {
            WindRepresentation.Constant => _waves.Mean,
            WindRepresentation.Procedural => ReadWaves(position, time),
            _ => TextureBacking!.Read(position, time, _mapping, _interpolation)
        };
    }

    private Vector3 ReadWaves(DomainPoint position, double time)
    {
        double x = Cycle(position.X * _waves.SpatialFrequency);
        double z = Cycle(position.Z * _waves.SpatialFrequency);
        double t = Cycle(time * _waves.TemporalFrequency);
        double first = Math.Sin(Math.Tau * (x + z - t + _phase));
        double second = Math.Cos(Math.Tau * (z - x + t + _phase));
        return new((float)(_waves.Mean.X + _waves.Amplitude.X * first),
            (float)(_waves.Mean.Y + _waves.Amplitude.Y * second),
            (float)(_waves.Mean.Z + _waves.Amplitude.Z * second));
    }

    private static double Cycle(double value)
    {
        if (!double.IsFinite(value))
            throw new ArgumentOutOfRangeException(nameof(value), "Spatial or temporal phase exceeds the finite numerical range.");
        return value % 1;
    }

    internal static void ValidateTime(double time)
    {
        if (!double.IsFinite(time))
            throw new ArgumentOutOfRangeException(nameof(time));
    }

    private static void ValidateVector(Vector3 velocity, string parameter)
    {
        if (!(float.IsFinite(velocity.X) && float.IsFinite(velocity.Y) && float.IsFinite(velocity.Z)))
            throw new ArgumentOutOfRangeException(parameter, "Velocity components must be finite.");
    }
}
