using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab.Wind;

public enum WindDirectionalPreparation { Evidence, Correction, FinalVelocity }
public enum WindDirectionBinding { Single, PerCell }

/// <summary>A bounded XYZ block of global logical cell indices. Height one selects a single layer.</summary>
public readonly record struct WindDirectionalCoverage(GridPoint Min, int Width, int Height, int Depth);

/// <summary>Single-owner on-demand preparation with exact direction identity and one retained publication.</summary>
public sealed class WindDirectionalRegion
{
    private const byte Observed = 1, Composed = 2, ShelterQueried = 4;
    private readonly byte[] _valid;
    private readonly DirectionalObservation[]? _evidence;
    private readonly DirectionalPlan[]? _correction;
    private readonly Vector3[]? _velocities;
    private readonly ExactDirection[]? _directions;
    private WindDirectional? _context;
    private LatticeQuantizer _quantizer;
    private WindDirectionalCoverage _coverage;
    private DomainBounds _domainCoverage;
    private DomainPoint _upstream;
    private WindShelterState _shelterState;
    private long _timeBits;
    private int _area;

    public WindDirectionalRegion(WindDirectionalPreparation mode, int capacity) : this(mode, capacity, WindDirectionBinding.Single) { }

    public WindDirectionalRegion(WindDirectionalPreparation mode, int capacity, WindDirectionBinding directionBinding)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)mode, (uint)WindDirectionalPreparation.FinalVelocity);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)directionBinding, (uint)WindDirectionBinding.PerCell);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(capacity, Array.MaxLength);
        Mode = mode;
        DirectionBinding = directionBinding;
        _valid = new byte[capacity];
        if (mode == WindDirectionalPreparation.Evidence) _evidence = new DirectionalObservation[capacity];
        else _correction = new DirectionalPlan[capacity];
        if (mode == WindDirectionalPreparation.FinalVelocity) _velocities = new Vector3[capacity];
        if (directionBinding == WindDirectionBinding.PerCell) _directions = new ExactDirection[capacity];
    }

    public WindDirectionalPreparation Mode { get; }
    public WindDirectionBinding DirectionBinding { get; }
    public int Capacity => _valid.Length;
    public int PreparedCount { get; private set; }
    public int VelocityCount { get; private set; }
    public long DirectionBytes => Unsafe.SizeOf<ExactDirection>() * (_directions?.LongLength ?? 0);
    public long BackingBytes => _valid.LongLength + Unsafe.SizeOf<DirectionalObservation>() * (_evidence?.LongLength ?? 0) +
        Unsafe.SizeOf<DirectionalPlan>() * (_correction?.LongLength ?? 0) + 12L * (_velocities?.LongLength ?? 0) + DirectionBytes;

    /// <summary>Releases the binding and its retained model, keeping the allocated capacity for reuse.</summary>
    public void Clear()
    {
        _context = null;
        _quantizer = default;
        _area = PreparedCount = VelocityCount = 0;
    }

    /// <summary>Binds a partition fine enough for both geometric origins. Final velocity also partitions discrete base wind.</summary>
    /// <remarks>Refusal or a validation failure preserves the previous binding. Indices are local to the successful binding.</remarks>
    public bool TryBind(WindDirectional wind, WindDirectionalCoverage coverage, int logicalDepth, Vector3 referenceVelocity,
        double time, out WindDirectionalWork work)
    {
        ArgumentNullException.ThrowIfNull(wind);
        if (!float.IsFinite(referenceVelocity.X) || !float.IsFinite(referenceVelocity.Y) || !float.IsFinite(referenceVelocity.Z))
            throw new ArgumentOutOfRangeException(nameof(referenceVelocity));
        var state = wind.GetDirections(referenceVelocity, out var upstream, out bool steer);
        return TryBind(wind, coverage, logicalDepth, time, upstream, state, steer, out work);
    }

    /// <summary>Binds a per-cell region without a representative wind velocity.</summary>
    public bool TryBind(WindDirectional wind, WindDirectionalCoverage coverage, int logicalDepth, double time, out WindDirectionalWork work)
    {
        ArgumentNullException.ThrowIfNull(wind);
        if (_directions is null) throw new InvalidOperationException("A single-direction region requires a reference velocity.");
        return TryBind(wind, coverage, logicalDepth, time, default, WindShelterState.Disabled, true, out work);
    }

    private bool TryBind(WindDirectional wind, WindDirectionalCoverage coverage, int logicalDepth, double time,
        DomainPoint upstream, WindShelterState state, bool steer, out WindDirectionalWork work)
    {
        WindSource.ValidateTime(time);
        if (coverage.Width <= 0 || coverage.Height <= 0 || coverage.Depth <= 0)
            throw new ArgumentOutOfRangeException(nameof(coverage));
        var lattice = wind.Shelter.Wind.Lattice;
        var quantizer = lattice.PrepareQuantization(logicalDepth);
        work = default;
        UInt128 area = (UInt128)(uint)coverage.Width * (uint)coverage.Height * (uint)coverage.Depth;
        if ((!steer && _directions is null) || area > (uint)Capacity || wind.Geometry.EvaluationDepth is not { } directionDepth ||
            wind.Shelter.Geometry.EvaluationDepth is not { } shelterDepth || logicalDepth < Math.Max(directionDepth, shelterDepth) ||
            (_velocities is not null && !SupportsFinal(wind, logicalDepth))) return false;

        _ = quantizer.GetCenter(coverage.Min);
        // Once the minimum is in the lattice range, adding positive int extents cannot overflow long.
        var end = new GridPoint(coverage.Min.X + coverage.Width, coverage.Min.Y + coverage.Height, coverage.Min.Z + coverage.Depth);
        _ = quantizer.GetCenter(new(end.X - 1, end.Y - 1, end.Z - 1));
        long timeBits = BitConverter.DoubleToInt64Bits(time);
        if (MatchesGeometry(wind) && _coverage == coverage && _quantizer.Depth == logicalDepth &&
            (_directions is not null || _upstream == upstream && _shelterState == state))
        {
            if (_velocities is not null && !MatchesFinal(wind, timeBits) && VelocityCount > 0)
            {
                for (int index = 0; index < _area; index++) _valid[index] &= unchecked((byte)~Composed);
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
            var size = lattice.GetCellSize(logicalDepth);
            _domainCoverage = new(Scale(coverage.Min, size), Scale(end, size));
        }
        _context = wind;
        _coverage = coverage;
        _quantizer = quantizer;
        _upstream = upstream;
        _shelterState = state;
        _timeBits = timeBits;
        _area = (int)area;
        return true;

        static DomainPoint Scale(GridPoint cell, DomainPoint size) => new(cell.X * size.X, cell.Y * size.Y, cell.Z * size.Z);
    }

    public WindDirectionalSample Sample(WindDirectional wind, DomainPoint position, double time)
    {
        ArgumentNullException.ThrowIfNull(wind);
        WindSource.ValidateTime(time);
        WindDirectionalWork unused = default;
        return ReadSample<WindDirectional.Untracked>(wind, position, time, MatchesGeometry(wind), -2, out _, ref unused);
    }

    public Vector3 SampleVelocity(WindDirectional wind, DomainPoint position, double time)
    {
        ArgumentNullException.ThrowIfNull(wind);
        WindSource.ValidateTime(time);
        WindDirectionalWork unused = default;
        return ReadVelocity<WindDirectional.Untracked>(wind, position, time, GetReadContext(wind, time), ref unused);
    }

    public Vector3 SampleVelocityTracked(WindDirectional wind, DomainPoint position, double time, ref WindDirectionalWork work)
    {
        ArgumentNullException.ThrowIfNull(wind);
        WindSource.ValidateTime(time);
        return ReadVelocity<WindDirectional.Tracked>(wind, position, time, GetReadContext(wind, time), ref work);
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

    internal ReadContext GetReadContext(WindDirectional wind, double time)
    {
        bool geometry = MatchesGeometry(wind);
        return new(geometry, _velocities is not null && geometry && MatchesFinal(wind, BitConverter.DoubleToInt64Bits(time)));
    }

    internal Vector3 ReadVelocity<T>(WindDirectional wind, DomainPoint position, double time, ReadContext context,
        ref WindDirectionalWork work) where T : struct
    {
        bool tracked = typeof(T) == typeof(WindDirectional.Tracked);
        int index = -2;
        if (context.Final)
        {
            index = GetSampleIndex(wind, position);
            if (index >= 0 && (_valid[index] & Composed) != 0)
            {
                if (tracked) { work.Hits++; work.FinalHits++; }
                return _velocities![index];
            }
        }
        var sample = ReadSample<T>(wind, position, time, context.Geometry, index, out int matched, ref work);
        if (context.Final && matched >= 0)
        {
            _velocities![matched] = sample.Velocity;
            _valid[matched] |= Composed;
            VelocityCount++;
        }
        return sample.Velocity;
    }

    private WindDirectionalSample ReadSample<T>(WindDirectional wind, DomainPoint position, double time, bool geometryMatches,
        int index, out int matched, ref WindDirectionalWork work) where T : struct
    {
        bool tracked = typeof(T) == typeof(WindDirectional.Tracked);
        var velocity = wind.Shelter.ReadWind(position, time);
        if (tracked) work.WindSamples++;
        var state = wind.GetDirections(velocity, out var upstream, out bool steer);
        matched = -1;
        if (!steer)
        {
            if (tracked) { work.Bypassed++; work.Fallbacks++; }
        }
        else if (!geometryMatches)
        {
            if (tracked) { work.ContextMismatches++; work.Fallbacks++; }
        }
        else
        {
            matched = index == -2 ? GetSampleIndex(wind, position) : index;
            if (matched < 0)
            {
                if (tracked) { work.CoverageMismatches++; work.Fallbacks++; }
            }
            else if (_directions is null && (state != _shelterState || upstream != _upstream))
            {
                if (tracked) { work.DirectionMismatches++; work.Fallbacks++; }
                matched = -1;
            }
        }
        if (matched < 0)
            return wind.Apply(velocity, upstream, state, wind.Plan(wind.Observe<T>(position, upstream, state, steer, [], out _, ref work)));

        byte flags = _valid[matched];
        var direction = new ExactDirection(upstream.X, upstream.Z);
        byte needsShelter = state == WindShelterState.Queried ? ShelterQueried : (byte)0;
        bool exists = (flags & Observed) != 0;
        bool replace = exists && _directions is not null && (_directions[matched] != direction || (flags & ShelterQueried) != needsShelter);
        DirectionalPlan plan;
        if (!exists || replace)
        {
            if (tracked) work.Misses++;
            var observation = wind.Observe<T>(position, upstream, state, true, [], out _, ref work);
            plan = wind.Plan(observation);
            if (_evidence is not null) _evidence[matched] = observation;
            else _correction![matched] = plan;
            if (_directions is not null) _directions[matched] = direction;
            _valid[matched] = (byte)(Observed | needsShelter);
            if (!exists) PreparedCount++;
            if (replace && tracked) { work.DirectionMismatches++; work.DirectionReplacements++; }
            if ((flags & Composed) != 0)
            {
                VelocityCount--;
                if (tracked) work.FinalInvalidated++;
            }
        }
        else
        {
            if (tracked) work.Hits++;
            plan = _evidence is not null ? wind.Plan(_evidence[matched]) : _correction![matched];
        }
        return wind.Apply(velocity, upstream, state, plan);
    }

    private int GetSampleIndex(WindDirectional wind, DomainPoint position)
    {
        // Continuous base wind can validly bypass all geometry outside the lattice. Let the direct path decide.
        if (wind.Shelter.BaseSampling == WindSampling.Direct)
        {
            var (min, max) = _domainCoverage;
            if (!(position.X >= min.X && position.X < max.X && position.Y >= min.Y && position.Y < max.Y &&
                position.Z >= min.Z && position.Z < max.Z)) return -1;
        }
        return TryGetLocalIndex(position, out int index) ? index : -1;
    }

    private bool MatchesGeometry(WindDirectional wind) => _context is { } current && current.Geometry == wind.Geometry &&
        current.Shelter.Geometry == wind.Shelter.Geometry && current.Shelter.Occupancy.SharesPublicationWith(wind.Shelter.Occupancy);

    private bool MatchesFinal(WindDirectional wind, long timeBits) => _context is { } current && timeBits == _timeBits &&
        current.Policy == wind.Policy && current.Shelter.Policy == wind.Shelter.Policy && current.Shelter.BaseSampling == wind.Shelter.BaseSampling &&
        current.Shelter.Wind.EvaluationDepth == wind.Shelter.Wind.EvaluationDepth && ReferenceEquals(current.Shelter.Wind.Source, wind.Shelter.Wind.Source);

    private static bool SupportsFinal(WindDirectional wind, int depth) => wind.Shelter.Wind.Source.Representation == WindRepresentation.Constant ||
        wind.Shelter.BaseSampling == WindSampling.Discrete && depth >= wind.Shelter.Wind.EvaluationDepth;

    internal readonly record struct ReadContext(bool Geometry, bool Final);
    private readonly record struct ExactDirection(double X, double Z);
}
