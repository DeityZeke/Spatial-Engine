using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab.Wind;

public enum WindDirectionalPreparation { Evidence, Correction, FinalVelocity }

/// <summary>A bounded three-dimensional block of global logical cell indices. Height one selects a single layer.</summary>
public readonly record struct WindDirectionalCoverage(GridPoint Min, int Width, int Height, int Depth);

/// <summary>Experimental single-owner on-demand preparation. Matches one publication and exact upstream direction.</summary>
public sealed class WindDirectionalRegion
{
    private readonly byte[] _valid;
    private readonly DirectionalObservation[]? _evidence;
    private readonly DirectionalPlan[]? _correction;
    private readonly Vector3[]? _velocities;
    private WindDirectional? _context;
    private LatticeQuantizer _quantizer;
    private WindDirectionalCoverage _coverage;
    private DomainPoint _upstream;
    private WindShelterState _shelterState;
    private long _timeBits;
    private int _area;

    public WindDirectionalRegion(WindDirectionalPreparation mode, int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)mode, (uint)WindDirectionalPreparation.FinalVelocity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(capacity, Array.MaxLength);
        Mode = mode;
        _valid = new byte[capacity];
        if (mode == WindDirectionalPreparation.Evidence) _evidence = new DirectionalObservation[capacity];
        else _correction = new DirectionalPlan[capacity];
        if (mode == WindDirectionalPreparation.FinalVelocity) _velocities = new Vector3[capacity];
    }

    public WindDirectionalPreparation Mode { get; }
    public int Capacity => _valid.Length;
    public int PreparedCount { get; private set; }
    public int VelocityCount { get; private set; }
    public long BackingBytes => _valid.LongLength + Unsafe.SizeOf<DirectionalObservation>() * (_evidence?.LongLength ?? 0) +
        Unsafe.SizeOf<DirectionalPlan>() * (_correction?.LongLength ?? 0) + 12L * (_velocities?.Length ?? 0);

    /// <summary>Binds a partition fine enough for both geometric origins. Final velocity additionally partitions discrete base wind.</summary>
    public bool TryBind(WindDirectional wind, WindDirectionalCoverage coverage, int logicalDepth, Vector3 referenceVelocity,
        double time, out WindDirectionalWork work)
    {
        ArgumentNullException.ThrowIfNull(wind);
        WindSource.ValidateTime(time);
        if (!float.IsFinite(referenceVelocity.X) || !float.IsFinite(referenceVelocity.Y) || !float.IsFinite(referenceVelocity.Z))
            throw new ArgumentOutOfRangeException(nameof(referenceVelocity));
        if (coverage.Width <= 0 || coverage.Height <= 0 || coverage.Depth <= 0)
            throw new ArgumentOutOfRangeException(nameof(coverage));
        var quantizer = wind.Shelter.Wind.Lattice.PrepareQuantization(logicalDepth);
        work = default;
        var state = wind.GetDirections(referenceVelocity, out var upstream, out bool steer);
        UInt128 area = (UInt128)(uint)coverage.Width * (uint)coverage.Height * (uint)coverage.Depth;
        if (!steer || area > (uint)Capacity || wind.Geometry.EvaluationDepth is not { } directionDepth ||
            wind.Shelter.Geometry.EvaluationDepth is not { } shelterDepth || logicalDepth < Math.Max(directionDepth, shelterDepth) ||
            (_velocities is not null && !SupportsFinal(wind, logicalDepth))) return false;

        _ = quantizer.GetCenter(coverage.Min);
        _ = quantizer.GetCenter(new(checked(coverage.Min.X + coverage.Width - 1), checked(coverage.Min.Y + coverage.Height - 1),
            checked(coverage.Min.Z + coverage.Depth - 1)));
        long timeBits = BitConverter.DoubleToInt64Bits(time);
        if (MatchesGeometry(wind) && _coverage == coverage && _quantizer.Depth == logicalDepth && _upstream == upstream && _shelterState == state)
        {
            if (_velocities is not null && !MatchesFinal(wind, timeBits) && VelocityCount > 0)
            {
                for (int index = 0; index < _area; index++)
                    if (_valid[index] == 2) _valid[index] = 1;
                work.FinalInvalidated = VelocityCount;
                VelocityCount = 0;
            }
        }
        else
        {
            work.Invalidated = PreparedCount;
            work.FinalInvalidated = VelocityCount;
            PreparedCount = VelocityCount = 0;
            _valid.AsSpan(0, (int)area).Clear();
        }
        _context = wind;
        _coverage = coverage;
        _quantizer = quantizer;
        _upstream = upstream;
        _shelterState = state;
        _timeBits = timeBits;
        _area = (int)area;
        return true;
    }

    public WindDirectionalSample Sample(WindDirectional wind, DomainPoint position, double time)
    {
        WindSource.ValidateTime(time);
        WindDirectionalWork unused = default;
        return ReadSample<WindDirectional.Untracked>(wind, position, time, out _, ref unused);
    }

    public Vector3 SampleVelocity(WindDirectional wind, DomainPoint position, double time)
    {
        WindSource.ValidateTime(time);
        WindDirectionalWork unused = default;
        return ReadVelocity<WindDirectional.Untracked>(wind, position, time, ref unused);
    }

    public Vector3 SampleVelocityTracked(WindDirectional wind, DomainPoint position, double time, ref WindDirectionalWork work)
    {
        WindSource.ValidateTime(time);
        return ReadVelocity<WindDirectional.Tracked>(wind, position, time, ref work);
    }

    /// <summary>Resolves an index for the currently bound partition. Rebinding can change its meaning.</summary>
    public bool TryGetLocalIndex(DomainPoint position, out int index)
    {
        index = 0;
        if (_context is null) return false;
        var cell = _quantizer.GetCellIndices(position);
        long x = cell.X - _coverage.Min.X, y = cell.Y - _coverage.Min.Y, z = cell.Z - _coverage.Min.Z;
        if ((ulong)x >= (ulong)_coverage.Width || (ulong)y >= (ulong)_coverage.Height || (ulong)z >= (ulong)_coverage.Depth) return false;
        index = (int)((z * _coverage.Height + y) * _coverage.Width + x);
        return true;
    }

    internal Vector3 ReadVelocity<T>(WindDirectional wind, DomainPoint position, double time, ref WindDirectionalWork work) where T : struct
    {
        bool tracked = typeof(T) == typeof(WindDirectional.Tracked);
        bool final = _velocities is not null && MatchesGeometry(wind) && MatchesFinal(wind, BitConverter.DoubleToInt64Bits(time));
        if (final && TryGetLocalIndex(position, out int index) && _valid[index] == 2)
        {
            if (tracked) work.Hits++;
            return _velocities![index];
        }
        var sample = ReadSample<T>(wind, position, time, out int matched, ref work);
        if (final && matched >= 0)
        {
            _velocities![matched] = sample.Velocity;
            _valid[matched] = 2;
            VelocityCount++;
        }
        return sample.Velocity;
    }

    private WindDirectionalSample ReadSample<T>(WindDirectional wind, DomainPoint position, double time, out int matched,
        ref WindDirectionalWork work) where T : struct
    {
        bool tracked = typeof(T) == typeof(WindDirectional.Tracked);
        var velocity = wind.Shelter.ReadWind(position, time);
        if (tracked) work.WindSamples++;
        var state = wind.GetDirections(velocity, out var upstream, out bool steer);
        if (!steer || state != _shelterState || upstream != _upstream || !MatchesGeometry(wind) || !TryGetLocalIndex(position, out matched))
        {
            matched = -1;
            if (tracked) work.Fallbacks++;
            return wind.Apply(velocity, upstream, state, wind.Plan(wind.Observe<T>(position, upstream, state, steer, [], out _, ref work)));
        }

        DirectionalPlan plan;
        if (_valid[matched] == 0)
        {
            if (tracked) work.Misses++;
            var observation = wind.Observe<T>(position, upstream, state, true, [], out _, ref work);
            plan = wind.Plan(observation);
            if (_evidence is not null) _evidence[matched] = observation;
            else _correction![matched] = plan;
            _valid[matched] = 1;
            PreparedCount++;
        }
        else
        {
            if (tracked) work.Hits++;
            plan = _evidence is not null ? wind.Plan(_evidence[matched]) : _correction![matched];
        }
        return wind.Apply(velocity, upstream, state, plan);
    }

    private bool MatchesGeometry(WindDirectional wind) => _context is { } current && current.Geometry == wind.Geometry &&
        current.Shelter.Geometry == wind.Shelter.Geometry && current.Shelter.Occupancy.SharesPublicationWith(wind.Shelter.Occupancy);

    private bool MatchesFinal(WindDirectional wind, long timeBits) => _context is { } current && timeBits == _timeBits &&
        current.Policy == wind.Policy && current.Shelter.Policy == wind.Shelter.Policy && current.Shelter.BaseSampling == wind.Shelter.BaseSampling &&
        current.Shelter.Wind.EvaluationDepth == wind.Shelter.Wind.EvaluationDepth && ReferenceEquals(current.Shelter.Wind.Source, wind.Shelter.Wind.Source);

    private static bool SupportsFinal(WindDirectional wind, int depth) => wind.Shelter.Wind.Source.Representation == WindRepresentation.Constant ||
        wind.Shelter.BaseSampling == WindSampling.Discrete && depth >= wind.Shelter.Wind.EvaluationDepth;
}
