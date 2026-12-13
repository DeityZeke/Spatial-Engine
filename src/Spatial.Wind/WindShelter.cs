using System.Numerics;

namespace SpatialLab.Wind;

/// <summary>Upstream ray settings in domain-local units. Null depths select the continuous origin and finest inspection.</summary>
public readonly record struct WindShelterGeometry(double Distance, int? EvaluationDepth = null,
    int? InspectionDepth = null, RayQuery Query = RayQuery.Any, int MaxWork = 16_384);

public enum WindShelterFalloff { Binary, Linear }

/// <summary>Horizontal velocity multipliers for proved shelter and unresolved influence, each in [0, 1].</summary>
public readonly record struct WindShelterPolicy(float ShelteredMultiplier, WindShelterFalloff Falloff = WindShelterFalloff.Binary,
    float UnresolvedMultiplier = 1, double MinimumHorizontalSpeed = 0);

public enum WindShelterState { Disabled, Calm, Queried }

/// <summary>Compact proof summary. For an any-hit query, an obstacle's distance is unavailable.</summary>
public readonly struct WindShelterEvidence
{
    private readonly double _closestDistance;
    internal byte Code { get; }

    internal WindShelterEvidence(byte code, double closestDistance)
    {
        Code = code;
        _closestDistance = closestDistance;
    }

    internal WindShelterEvidence(OccupancyRayResult result, RayQuery mode, bool occupiedAtOrigin = false)
    {
        var candidate = result.Candidate;
        Code = (byte)((int)result.Proof | ((int)result.Stop << 2) | ((int)result.EarlierGap << 4) |
            (result.Proof == RayProof.Hit || candidate.HasValue ? 64 : 0) |
            (occupiedAtOrigin || candidate is { Interval.Enter: 0 } ? 128 : 0));
        _closestDistance = mode == RayQuery.Closest && result.Proof == RayProof.Hit ? candidate!.Value.Interval.Enter : double.NaN;
    }

    public RayProof Proof => (RayProof)(Code & 3);
    public QueryStop Stop => (QueryStop)((Code >> 2) & 3);
    public QueryStop EarlierGap => (QueryStop)((Code >> 4) & 3);
    public bool HasObstacle => (Code & 64) != 0;
    /// <summary>Positive evidence of solid immediately along the ray at zero. False also covers origins the query did not establish.</summary>
    public bool OccupiedAtOrigin => (Code & 128) != 0;
    public double? ClosestDistance => Proof == RayProof.Hit && HasObstacle && double.IsFinite(_closestDistance) ? _closestDistance : null;
    public bool HasUnresolvedGeometry => Proof == RayProof.Unresolved || Stop != QueryStop.Complete || EarlierGap != QueryStop.Complete;
}

public readonly record struct WindShelterSample(Vector3 BaseVelocity, Vector3 Velocity, float Multiplier,
    WindShelterState State, WindShelterEvidence Evidence);

/// <summary>Diagnostic ray in domain units and the original occupancy proof. Ray and occupancy are absent when bypassed.</summary>
public readonly record struct WindShelterInspection(WindShelterSample Sample, VoxelRay? DomainRay, OccupancyRayResult? Occupancy);

/// <summary>Optional horizontal shelter over an explicitly acquired, immutable occupancy publication.</summary>
public sealed class WindShelter
{
    private readonly LatticeQuantizer _shelterQuantizer, _windQuantizer;

    public WindShelter(WindField wind, OccupancyView occupancy, WindShelterGeometry geometry, WindShelterPolicy policy,
        WindSampling baseSampling = WindSampling.Discrete)
    {
        var lattice = occupancy.Lattice;
        if (!ReferenceEquals(wind.Lattice, lattice))
            throw new ArgumentException("Wind and occupancy must share a domain lattice.", nameof(occupancy));
        _ = wind.Source;
        if (!double.IsFinite(geometry.Distance) || geometry.Distance < 0 || geometry.MaxWork < 0 ||
            (uint)geometry.Query > (uint)RayQuery.Closest ||
            (uint)(geometry.InspectionDepth ?? 0) > (uint)lattice.MaxDepth)
            throw new ArgumentOutOfRangeException(nameof(geometry));
        if (!(policy.ShelteredMultiplier is >= 0 and <= 1 && policy.UnresolvedMultiplier is >= 0 and <= 1) ||
            !double.IsFinite(policy.MinimumHorizontalSpeed) || policy.MinimumHorizontalSpeed < 0 ||
            (uint)policy.Falloff > (uint)WindShelterFalloff.Linear ||
            (policy.Falloff == WindShelterFalloff.Linear && geometry.Query != RayQuery.Closest))
            throw new ArgumentOutOfRangeException(nameof(policy));
        WindField.ValidateBatch(0, 0, 0, baseSampling);
        Wind = wind;
        Occupancy = occupancy;
        Geometry = geometry;
        Policy = policy;
        BaseSampling = baseSampling;
        _shelterQuantizer = lattice.PrepareQuantization(geometry.EvaluationDepth ?? lattice.MaxDepth);
        _windQuantizer = lattice.PrepareQuantization(wind.EvaluationDepth);
    }

    public WindField Wind { get; }
    public OccupancyView Occupancy { get; }
    public WindShelterGeometry Geometry { get; }
    public WindShelterPolicy Policy { get; }
    public WindSampling BaseSampling { get; }

    public WindShelterSample Sample(DomainPoint position, double time)
    {
        WindSource.ValidateTime(time);
        return SampleAtTime(position, time);
    }

    public Vector3 SampleVelocity(DomainPoint position, double time) => Sample(position, time).Velocity;

    public WindShelterInspection Inspect(DomainPoint position, double time)
    {
        WindSource.ValidateTime(time);
        var velocity = ReadWind(position, time);
        var state = GetDirection(velocity, out var direction);
        if (state != WindShelterState.Queried) return new(Bypass(velocity, state), null, null);
        var ray = new VoxelRay(Origin(position), direction, Geometry.Distance);
        var evidence = Cast(ray, out var occupancy, out _);
        return new(Apply(velocity, evidence), ray, occupancy);
    }

    internal WindShelterSample SampleAtTime(DomainPoint position, double time)
    {
        var velocity = ReadWind(position, time);
        var state = GetDirection(velocity, out var direction);
        return state == WindShelterState.Queried ? Apply(velocity, Observe(Origin(position), direction)) : Bypass(velocity, state);
    }

    internal WindShelterSample SampleAtTimeTracked(DomainPoint position, double time, ref WindShelterWork work)
    {
        work.WindSamples++;
        var velocity = ReadWind(position, time);
        var state = GetDirection(velocity, out var direction);
        if (state != WindShelterState.Queried) return Bypass(velocity, state);
        work.RayQueries++;
        var evidence = WindShelterLayer.Observe<WindShelterLayer.Tracked>(this, Origin(position), direction, ref work);
        WindShelterLayer.Count(evidence, ref work);
        return Apply(velocity, evidence);
    }

    internal Vector3 ReadWind(DomainPoint position, double time) => BaseSampling == WindSampling.Direct
        ? Wind.Source.Read(position, time)
        : WindField.ReadQuantized(Wind.Source, _windQuantizer, position, time);

    internal DomainPoint Origin(DomainPoint position) => Geometry.EvaluationDepth.HasValue
        ? _shelterQuantizer.QuantizeToCenter(position) : position;

    internal WindShelterState GetDirection(Vector3 velocity, out DomainPoint upstream)
    {
        upstream = default;
        if (Geometry.Distance == 0 || Policy.ShelteredMultiplier == 1 && Policy.UnresolvedMultiplier == 1)
            return WindShelterState.Disabled;
        double x = velocity.X, z = velocity.Z;
        // Normalize a direction ratio so exact positive rescalings of the float components share one key.
        double scale = Math.Max(Math.Abs(x), Math.Abs(z));
        if (scale == 0) return WindShelterState.Calm;
        x /= scale;
        z /= scale;
        double length = Math.Sqrt(x * x + z * z);
        if (scale * length <= Policy.MinimumHorizontalSpeed) return WindShelterState.Calm;
        upstream = new(x == 0 ? 0 : -x / length, 0, z == 0 ? 0 : -z / length);
        return WindShelterState.Queried;
    }

    internal WindShelterEvidence Observe(DomainPoint origin, DomainPoint upstream) =>
        Cast(new(origin, upstream, Geometry.Distance), out _, out _);

    internal WindShelterEvidence Observe(DomainPoint origin, DomainPoint upstream, out bool pointProbe) =>
        Cast(new(origin, upstream, Geometry.Distance), out _, out pointProbe);

    internal WindShelterSample Apply(Vector3 velocity, WindShelterEvidence evidence)
    {
        float multiplier = 1;
        if (Policy.Falloff == WindShelterFalloff.Binary && evidence.HasObstacle)
            multiplier = Policy.ShelteredMultiplier;
        else if (evidence.ClosestDistance is { } distance)
            multiplier = (float)(Policy.ShelteredMultiplier + (1.0 - Policy.ShelteredMultiplier) * Math.Clamp(distance / Geometry.Distance, 0, 1));
        else if (evidence.HasUnresolvedGeometry)
            multiplier = Policy.UnresolvedMultiplier;
        return new(velocity, new(velocity.X * multiplier, velocity.Y, velocity.Z * multiplier), multiplier, WindShelterState.Queried, evidence);
    }

    internal static WindShelterSample Bypass(Vector3 velocity, WindShelterState state) => new(velocity, velocity, 1, state, default);

    private WindShelterEvidence Cast(VoxelRay domainRay, out OccupancyRayResult result, out bool pointProbe)
    {
        var ray = Wind.Lattice.ToFinestRay(domainRay);
        result = Occupancy.Cast(ray, Geometry.Query, Geometry.InspectionDepth, Geometry.MaxWork);
        pointProbe = false;
        bool occupiedAtOrigin = false;
        // Some any-hit kernels omit their witness. A single point probe establishes the origin
        // condition when finest inspection was permitted, without changing the ray proof or budget.
        if (Geometry.Query == RayQuery.Any && result.Proof == RayProof.Hit && !result.Candidate.HasValue &&
            (Geometry.InspectionDepth ?? Wind.Lattice.MaxDepth) == Wind.Lattice.MaxDepth)
        {
            GridPoint cell = new(StartingCell(ray.Origin.X, ray.Direction.X), StartingCell(ray.Origin.Y, ray.Direction.Y),
                StartingCell(ray.Origin.Z, ray.Direction.Z));
            pointProbe = InRange(cell.X) && InRange(cell.Y) && InRange(cell.Z);
            occupiedAtOrigin = pointProbe && Occupancy.GetCell(cell) == PointOccupancy.Occupied;
        }
        return new(result, Geometry.Query, occupiedAtOrigin);

        static long StartingCell(double origin, double direction)
        {
            long cell = (long)Math.Floor(origin);
            return origin == cell && direction < 0 ? cell - 1 : cell;
        }

        static bool InRange(long value) => value is >= DomainLattice.MinFinestCoordinate and < DomainLattice.MaxFinestCoordinateExclusive;
    }
}
