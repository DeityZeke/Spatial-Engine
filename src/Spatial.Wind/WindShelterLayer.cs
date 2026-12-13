using System.Numerics;

namespace SpatialLab.Wind;

public enum WindShelterPreparation { Dense, OnDemand }

public struct WindShelterWork
{
    public long WindSamples, RayQueries, Hits, Misses, Fallbacks, Invalidated, Unresolved, Obstacles, Closest, KnownMisses;
    public long PointProbes;
}

/// <summary>Experimental single-owner proof storage for a bounded XZ rectangle at one logical Y and exact upstream direction.</summary>
public sealed class WindShelterLayer
{
    // Occupancy proof enum values use two bits each. The spare code is never a valid proof.
    private const byte Unprepared = 255;
    private readonly byte[] _codes;
    private readonly double[]? _distances;
    private OccupancyView _view;
    private WindShelterGeometry _geometry;
    private LatticeQuantizer _quantizer;
    private WindRegion _region;
    private long _minX, _minZ, _y;
    private int _area;
    private DomainPoint _direction;

    public WindShelterLayer(WindShelterPreparation mode, RayQuery query, int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)mode, (uint)WindShelterPreparation.OnDemand);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)query, (uint)RayQuery.Closest);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(capacity, Array.MaxLength);
        Mode = mode;
        Query = query;
        _codes = new byte[capacity];
        if (query == RayQuery.Closest) _distances = new double[capacity];
    }

    public WindShelterPreparation Mode { get; }
    public RayQuery Query { get; }
    public int Capacity => _codes.Length;
    public int PreparedCount { get; private set; }
    public long BackingBytes => _codes.Length + 8L * (_distances?.Length ?? 0);

    /// <summary>Prepares a height cell and a single exact direction. Inapplicable requests preserve the previous binding.</summary>
    public bool TryPrepare(WindShelter shelter, WindRegion region, double height, Vector3 referenceVelocity, out WindShelterWork work)
    {
        ArgumentNullException.ThrowIfNull(shelter);
        work = default;
        if (!float.IsFinite(referenceVelocity.X) || !float.IsFinite(referenceVelocity.Y) || !float.IsFinite(referenceVelocity.Z))
            throw new ArgumentOutOfRangeException(nameof(referenceVelocity));
        if (shelter.Geometry.EvaluationDepth is not { } depth || shelter.Geometry.Query != Query ||
            shelter.GetDirection(referenceVelocity, out var direction) != WindShelterState.Queried)
            return false;
        long edge = 1L << depth;
        if (region.X < 0 || region.Z < 0 || region.Width <= 0 || region.Height <= 0 ||
            (long)region.X + region.Width > edge || (long)region.Z + region.Height > edge)
            throw new ArgumentOutOfRangeException(nameof(region));
        long area = (long)region.Width * region.Height;
        if (area > Capacity) return false;
        var quantizer = shelter.Wind.Lattice.PrepareQuantization(depth);
        long y = quantizer.GetCellIndices(new(0, height, 0)).Y;
        if (_region == region && _y == y && _direction == direction && MatchesGeometry(shelter)) return true;

        // Validate root coordinates before computing contextual indices to avoid wrapped coordinates.
        shelter.Wind.Lattice.GetFinestBounds(new(new(region.RootX, 0, region.RootZ), new(region.X, 0, region.Z), depth));
        work.Invalidated = PreparedCount;
        _area = 0;
        PreparedCount = 0;
        _region = region;
        _y = y;
        _minX = region.RootX * edge + region.X;
        _minZ = region.RootZ * edge + region.Z;
        _view = shelter.Occupancy;
        _geometry = shelter.Geometry;
        _quantizer = quantizer;
        _direction = direction;
        if (Mode == WindShelterPreparation.OnDemand)
            _codes.AsSpan(0, (int)area).Fill(Unprepared);
        else
        {
            for (int index = 0; index < area; index++)
                Store(index, Observe<Tracked>(shelter, Center(index), _direction, ref work));
            work.RayQueries = area;
        }
        _area = (int)area;
        return true;
    }

    public WindShelterSample Sample(WindShelter shelter, DomainPoint position, double time)
    {
        WindSource.ValidateTime(time);
        WindShelterWork ignored = default;
        return Read<Untracked>(shelter, position, time, ref ignored);
    }

    public WindShelterSample SampleTracked(WindShelter shelter, DomainPoint position, double time, ref WindShelterWork work)
    {
        WindSource.ValidateTime(time);
        return Read<Tracked>(shelter, position, time, ref work);
    }

    /// <summary>Resolves an index for this binding. Any rebind can change its meaning.</summary>
    public bool TryGetLocalIndex(DomainPoint position, out int index)
    {
        index = 0;
        if (_area == 0) return false;
        var cell = _quantizer.GetCellIndices(position);
        long x = cell.X - _minX, z = cell.Z - _minZ;
        if (cell.Y != _y || (ulong)x >= (ulong)_region.Width || (ulong)z >= (ulong)_region.Height) return false;
        index = (int)(z * _region.Width + x);
        return true;
    }

    /// <summary>Inspects retained evidence in the current binding without filling an empty slot.</summary>
    public bool TryReadEvidence(int index, out WindShelterEvidence evidence)
    {
        if ((uint)index < (uint)_area && _codes[index] != Unprepared)
        {
            evidence = Load(index);
            return true;
        }
        evidence = default;
        return false;
    }

    internal WindShelterSample Read<T>(WindShelter shelter, DomainPoint position, double time, ref WindShelterWork work) where T : struct
    {
        bool tracked = typeof(T) == typeof(Tracked);
        if (tracked) work.WindSamples++;
        var velocity = shelter.ReadWind(position, time);
        var state = shelter.GetDirection(velocity, out var direction);
        if (state != WindShelterState.Queried) return WindShelter.Bypass(velocity, state);
        WindShelterEvidence evidence;
        if (direction != _direction || !MatchesGeometry(shelter) || !TryGetLocalIndex(position, out int index))
        {
            if (tracked) { work.Fallbacks++; work.RayQueries++; }
            evidence = Observe<T>(shelter, shelter.Origin(position), direction, ref work);
        }
        else if (_codes[index] == Unprepared)
        {
            if (tracked) { work.Misses++; work.RayQueries++; }
            evidence = Observe<T>(shelter, Center(index), _direction, ref work);
            Store(index, evidence);
        }
        else
        {
            if (tracked) work.Hits++;
            evidence = Load(index);
        }

        if (tracked) WindShelterLayer.Count(evidence, ref work);
        return shelter.Apply(velocity, evidence);
    }

    internal static void Count(WindShelterEvidence evidence, ref WindShelterWork work)
    {
        if (evidence.HasUnresolvedGeometry) work.Unresolved++;
        if (evidence.HasObstacle) work.Obstacles++;
        if (evidence.ClosestDistance.HasValue) work.Closest++;
        if (evidence.Proof == RayProof.Miss) work.KnownMisses++;
    }

    internal readonly struct Tracked;
    internal readonly struct Untracked;

    internal static WindShelterEvidence Observe<T>(WindShelter shelter, DomainPoint origin, DomainPoint direction,
        ref WindShelterWork work) where T : struct
    {
        if (typeof(T) != typeof(Tracked)) return shelter.Observe(origin, direction);
        var evidence = shelter.Observe(origin, direction, out bool pointProbe);
        if (pointProbe) work.PointProbes++;
        return evidence;
    }

    private bool MatchesGeometry(WindShelter shelter) =>
        _area != 0 && _geometry == shelter.Geometry && _view.SharesPublicationWith(shelter.Occupancy);

    private DomainPoint Center(int index) => _quantizer.GetCenter(new(_minX + index % _region.Width, _y, _minZ + index / _region.Width));

    private WindShelterEvidence Load(int index) => new(_codes[index], _distances?[index] ?? double.NaN);

    private void Store(int index, WindShelterEvidence evidence)
    {
        if (_distances is not null) _distances[index] = evidence.ClosestDistance ?? double.NaN;
        _codes[index] = evidence.Code;
        PreparedCount++;
    }
}
