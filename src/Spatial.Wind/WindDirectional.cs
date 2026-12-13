using System.Numerics;

namespace SpatialLab.Wind;

[Flags]
public enum WindCandidate : byte { None = 0, Left = 1, Right = 2, Below = 4, Above = 8 }

public enum WindBarrier : byte { None, Bypassed, Upstream, Forward, OccupiedOrigin, Unresolved }
public enum WindProbeKind : byte { UpstreamBarrier, ForwardBarrier, OffsetClearance, ParallelClearance }

/// <summary>Physical distances and a per-ray work cap. The direction pattern tries two horizontal paths and optionally two vertical paths.</summary>
public readonly record struct WindDirectionalGeometry(double Radius, double Offset, int? EvaluationDepth = null,
    int? InspectionDepth = null, bool Vertical = false, bool Windward = true, int MaxWorkPerRay = 16_384);

public readonly record struct WindDirectionalPolicy(float Strength);

public readonly record struct WindDirectionalSample(WindShelterSample Shelter, Vector3 Velocity, WindBarrier Barrier,
    WindCandidate Clear, WindCandidate Blocked, WindCandidate Unresolved)
{
    /// <summary>Diagnostic component differences, saturated at the finite float limits.</summary>
    public Vector3 Correction => new(
        WindDirectional.ToFloat((double)Velocity.X - Shelter.Velocity.X),
        WindDirectional.ToFloat((double)Velocity.Y - Shelter.Velocity.Y),
        WindDirectional.ToFloat((double)Velocity.Z - Shelter.Velocity.Z));
}

public readonly record struct WindDirectionalProbe(WindProbeKind Kind, WindCandidate Candidate, VoxelRay Ray, OccupancyRayResult? Evidence)
{
    /// <summary>A miss beyond the supported lattice cannot establish complete directional clearance.</summary>
    public bool DomainLimited { get; init; }
}

public struct WindDirectionalWork
{
    public long WindSamples, ShelterRays, BarrierRays, ClearanceRays, PointProbes, Hits, Misses, Fallbacks, Invalidated,
        FinalInvalidated, Verified, KnownMisses, Unresolved, OutOfDomain;
    public long FinalHits, DirectionMismatches, CoverageMismatches, ContextMismatches, Bypassed, DirectionReplacements;
    public readonly long Rays => ShelterRays + BarrierRays + ClearanceRays;
}

internal readonly record struct DirectionalObservation(WindShelterEvidence Shelter, double BarrierDistance, WindBarrier Barrier,
    WindCandidate Clear, WindCandidate Blocked, WindCandidate Unresolved);

internal readonly record struct DirectionalPlan(WindShelterEvidence Shelter, double Weight, sbyte Lateral, sbyte Vertical,
    WindBarrier Barrier, WindCandidate Clear, WindCandidate Blocked, WindCandidate Unresolved);

/// <summary>Optional local directional steering over a retained shelter configuration and occupancy publication.</summary>
public sealed class WindDirectional
{
    public const int MaxDirectionalRays = 10;
    private readonly LatticeQuantizer _quantizer;
    private readonly DomainPoint _domainLimit;

    public WindDirectional(WindShelter shelter, WindDirectionalGeometry geometry, WindDirectionalPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(shelter);
        if (!double.IsFinite(geometry.Radius) || geometry.Radius < 0 || !double.IsFinite(geometry.Offset) || geometry.Offset <= 0 ||
            (geometry.Radius > 0 && geometry.Offset > geometry.Radius) || geometry.MaxWorkPerRay < 0 ||
            (uint)(geometry.InspectionDepth ?? 0) > (uint)shelter.Wind.Lattice.MaxDepth)
            throw new ArgumentOutOfRangeException(nameof(geometry));
        if (!(policy.Strength is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(policy));
        Shelter = shelter;
        Geometry = geometry;
        Policy = policy;
        var lattice = shelter.Wind.Lattice;
        _quantizer = lattice.PrepareQuantization(geometry.EvaluationDepth ?? lattice.MaxDepth);
        var finest = lattice.GetCellSize(lattice.MaxDepth);
        const double limit = DomainLattice.MaxFinestCoordinateExclusive;
        _domainLimit = new(finest.X * limit, finest.Y * limit, finest.Z * limit);
    }

    public WindShelter Shelter { get; }
    public WindDirectionalGeometry Geometry { get; }
    public WindDirectionalPolicy Policy { get; }

    public WindDirectionalSample Sample(DomainPoint position, double time)
    {
        WindSource.ValidateTime(time);
        WindDirectionalWork unused = default;
        return Read<Untracked>(position, time, [], out _, ref unused);
    }

    public Vector3 SampleVelocity(DomainPoint position, double time) => Sample(position, time).Velocity;

    public WindDirectionalSample SampleTracked(DomainPoint position, double time, ref WindDirectionalWork work)
    {
        WindSource.ValidateTime(time);
        return Read<Tracked>(position, time, [], out _, ref work);
    }

    /// <summary>Writes each directional observation to caller storage in query order. Shelter has its own inspection API.</summary>
    public WindDirectionalSample Inspect(DomainPoint position, double time, Span<WindDirectionalProbe> probes, out int written)
    {
        if (probes.Length < MaxDirectionalRays) throw new ArgumentException("Reserve the full directional pattern.", nameof(probes));
        WindSource.ValidateTime(time);
        WindDirectionalWork unused = default;
        return Read<Untracked>(position, time, probes, out written, ref unused);
    }

    internal WindDirectionalSample Read<T>(DomainPoint position, double time, Span<WindDirectionalProbe> probes, out int written,
        ref WindDirectionalWork work) where T : struct
    {
        var velocity = Shelter.ReadWind(position, time);
        if (typeof(T) == typeof(Tracked)) work.WindSamples++;
        var state = GetDirections(velocity, out var upstream, out bool steer);
        var observation = Observe<T>(position, upstream, state, steer, probes, out written, ref work);
        return Apply(velocity, upstream, state, Plan(observation));
    }

    internal WindShelterState GetDirections(Vector3 velocity, out DomainPoint upstream, out bool steer)
    {
        var shelterState = Shelter.GetDirection(velocity, out upstream);
        steer = Policy.Strength > 0 && Geometry.Radius > 0 && shelterState != WindShelterState.Calm;
        if (steer && shelterState == WindShelterState.Disabled)
        {
            double x = velocity.X, z = velocity.Z;
            double scale = Math.Max(Math.Abs(x), Math.Abs(z));
            if (scale == 0) { steer = false; return shelterState; }
            x /= scale;
            z /= scale;
            double length = Math.Sqrt(x * x + z * z);
            steer = scale * length > Shelter.Policy.MinimumHorizontalSpeed;
            upstream = new(x == 0 ? 0 : -x / length, 0, z == 0 ? 0 : -z / length);
        }
        return shelterState;
    }

    internal DirectionalObservation Observe<T>(DomainPoint position, DomainPoint upstream, WindShelterState state, bool steer,
        Span<WindDirectionalProbe> probes, out int written, ref WindDirectionalWork work) where T : struct
    {
        written = 0;
        WindShelterEvidence shelter = default;
        if (state == WindShelterState.Queried)
        {
            if (typeof(T) == typeof(Tracked))
            {
                work.ShelterRays++;
                shelter = Shelter.Observe(Shelter.Origin(position), upstream, out bool pointProbe);
                if (pointProbe) work.PointProbes++;
            }
            else shelter = Shelter.Observe(Shelter.Origin(position), upstream);
        }
        if (!steer) return new(shelter, 0, WindBarrier.Bypassed, 0, 0, 0);

        var origin = Geometry.EvaluationDepth.HasValue ? _quantizer.QuantizeToCenter(position) : position;
        var parallel = upstream;
        var upstreamHit = Cast<T>(new(origin, upstream, Geometry.Radius), RayQuery.Closest, WindProbeKind.UpstreamBarrier,
            WindCandidate.None, probes, ref written, ref work);
        WindBarrier barrier = WindBarrier.Upstream;
        if (IsClear(upstreamHit))
        {
            if (!Geometry.Windward) return new(shelter, 0, WindBarrier.None, 0, 0, 0);
            barrier = WindBarrier.Forward;
            parallel = Negate(upstream);
            upstreamHit = Cast<T>(new(origin, parallel, Geometry.Radius), RayQuery.Closest, WindProbeKind.ForwardBarrier,
                WindCandidate.None, probes, ref written, ref work);
            if (IsClear(upstreamHit)) return new(shelter, 0, WindBarrier.None, 0, 0, 0);
        }
        if (upstreamHit is not { Proof: RayProof.Hit, Candidate: { } obstruction })
            return new(shelter, 0, WindBarrier.Unresolved, 0, 0, 0);
        if (obstruction.Interval.Enter == 0)
            return new(shelter, 0, WindBarrier.OccupiedOrigin, 0, 0, 0);

        DomainPoint right = new(upstream.Z, 0, -upstream.X);
        WindCandidate clear = 0, blocked = 0, unresolved = 0;
        ObserveCandidate<T>(origin, Negate(right), parallel, WindCandidate.Left, probes, ref written, ref work, ref clear, ref blocked, ref unresolved);
        ObserveCandidate<T>(origin, right, parallel, WindCandidate.Right, probes, ref written, ref work, ref clear, ref blocked, ref unresolved);
        if (Geometry.Vertical)
        {
            ObserveCandidate<T>(origin, new(0, -1, 0), parallel, WindCandidate.Below, probes, ref written, ref work, ref clear, ref blocked, ref unresolved);
            ObserveCandidate<T>(origin, new(0, 1, 0), parallel, WindCandidate.Above, probes, ref written, ref work, ref clear, ref blocked, ref unresolved);
        }
        return new(shelter, obstruction.Interval.Enter, barrier, clear, blocked, unresolved);
    }

    private void ObserveCandidate<T>(DomainPoint origin, DomainPoint across, DomainPoint parallel, WindCandidate candidate,
        Span<WindDirectionalProbe> probes, ref int written, ref WindDirectionalWork work,
        ref WindCandidate clear, ref WindCandidate blocked, ref WindCandidate unresolved) where T : struct
    {
        var ray = new VoxelRay(origin, across, Geometry.Offset);
        var result = Cast<T>(ray, RayQuery.Any, WindProbeKind.OffsetClearance, candidate, probes, ref written, ref work);
        if (IsClear(result))
        {
            var offset = ray.At(Geometry.Offset);
            if (offset == origin) result = null;
            else result = Cast<T>(new(offset, parallel, Geometry.Radius), RayQuery.Any, WindProbeKind.ParallelClearance,
                candidate, probes, ref written, ref work);
        }
        if (IsClear(result)) clear |= candidate;
        else if (result is { Proof: RayProof.Hit } or { Candidate: not null }) blocked |= candidate;
        else unresolved |= candidate;
    }

    private OccupancyRayResult? Cast<T>(VoxelRay ray, RayQuery query, WindProbeKind kind, WindCandidate candidate,
        Span<WindDirectionalProbe> probes, ref int written, ref WindDirectionalWork work) where T : struct
    {
        bool supported = WithinClosedDomain(ray.Origin);
        OccupancyRayResult? result = supported ? Shelter.Occupancy.Cast(Shelter.Wind.Lattice.ToFinestRay(ray),
            query, Geometry.InspectionDepth, Geometry.MaxWorkPerRay) : null;
        // A positive witness still proves obstruction within the lattice, even when the proposed endpoint is outside.
        bool domainLimited = !supported || IsClear(result) && (!WithinClosedDomain(ray.At(ray.MaxParameter)) || StartsAlongUpperFace(ray));
        if (typeof(T) == typeof(Tracked))
        {
            if (domainLimited) work.OutOfDomain++;
            if (supported)
            {
                if (candidate == WindCandidate.None) work.BarrierRays++;
                else work.ClearanceRays++;
            }
            if (result is { Proof: RayProof.Hit }) work.Verified++;
            else if (!domainLimited && IsClear(result)) work.KnownMisses++;
            else work.Unresolved++;
        }
        if (!probes.IsEmpty) probes[written++] = new(kind, candidate, ray, result) { DomainLimited = domainLimited };
        return domainLimited ? null : result;
    }

    private bool WithinClosedDomain(DomainPoint p) =>
        Math.Abs(p.X) <= _domainLimit.X && Math.Abs(p.Y) <= _domainLimit.Y && Math.Abs(p.Z) <= _domainLimit.Z;

    private bool StartsAlongUpperFace(VoxelRay ray) =>
        ray.Origin.X == _domainLimit.X && ray.Direction.X >= 0 ||
        ray.Origin.Y == _domainLimit.Y && ray.Direction.Y >= 0 ||
        ray.Origin.Z == _domainLimit.Z && ray.Direction.Z >= 0;

    internal DirectionalPlan Plan(DirectionalObservation observation)
    {
        var (shelter, distance, barrier, clear, blocked, unresolved) = observation;
        sbyte lateral = Difference(clear, unresolved, WindCandidate.Right, WindCandidate.Left);
        sbyte vertical = Difference(clear, unresolved, WindCandidate.Above, WindCandidate.Below);
        double weight = 0;
        if (lateral != 0 || vertical != 0)
        {
            weight = (1 - distance / Geometry.Radius) * (barrier == WindBarrier.Upstream ? -1 : 1);
            if (lateral != 0 && vertical != 0) weight *= 0.7071067811865475244;
        }
        return new(shelter, weight, lateral, vertical, barrier, clear, blocked, unresolved);

        static sbyte Difference(WindCandidate clear, WindCandidate unresolved, WindCandidate positive, WindCandidate negative) =>
            (sbyte)((unresolved & (positive | negative)) != 0 ? 0 : ((clear & positive) != 0 ? 1 : 0) - ((clear & negative) != 0 ? 1 : 0));
    }

    internal WindDirectionalSample Apply(Vector3 velocity, DomainPoint upstream, WindShelterState state, DirectionalPlan plan)
    {
        var sheltered = state == WindShelterState.Queried ? Shelter.Apply(velocity, plan.Shelter) : WindShelter.Bypass(velocity, state);
        var final = sheltered.Velocity;
        if (Policy.Strength > 0 && (plan.Lateral != 0 || plan.Vertical != 0))
        {
            double x = velocity.X, y = velocity.Y, z = velocity.Z;
            double horizontalSquared = x * x + z * z;
            double horizontal = Math.Sqrt(horizontalSquared);
            double allowance = horizontal * Policy.Strength;
            double verticalAllowance = horizontalSquared / (Math.Sqrt(horizontalSquared + y * y) + Math.Abs(y));
            double dy = Math.Clamp((plan.Vertical * plan.Weight) * allowance, -verticalAllowance, verticalAllowance);
            float finalY = ToFloat(y + dy);
            dy = finalY - y;
            double horizontalBudget = Math.Max(0, horizontalSquared - dy * (2 * y + dy));
            double lateralBudget = Math.Sqrt(horizontalBudget);
            double lateral = Math.Clamp((plan.Lateral * plan.Weight) * allowance, -lateralBudget, lateralBudget);
            double forward = Math.Min(horizontal * sheltered.Multiplier, Math.Sqrt(Math.Max(0, horizontalBudget - lateral * lateral)));
            final = new(ToFloat(-upstream.X * forward + upstream.Z * lateral), finalY,
                ToFloat(-upstream.Z * forward - upstream.X * lateral));
        }
        return new(sheltered, final, plan.Barrier, plan.Clear, plan.Blocked, plan.Unresolved);
    }

    internal readonly struct Tracked;
    internal readonly struct Untracked;

    private static bool IsClear(OccupancyRayResult? result) => result is { Proof: RayProof.Miss, Stop: QueryStop.Complete, EarlierGap: QueryStop.Complete };
    private static DomainPoint Negate(DomainPoint direction) => new(-direction.X, -direction.Y, -direction.Z);
    internal static float ToFloat(double value) => (float)Math.Clamp(value, -(double)float.MaxValue, float.MaxValue);
}
