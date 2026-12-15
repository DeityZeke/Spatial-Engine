using System.Numerics;

namespace SpatialLab.Flow;

/// <summary>Unresolved velocities preserve the composed flow without attenuation.</summary>
public readonly record struct FlowSample(Vector3 Velocity, bool Resolved);

public readonly record struct FlowInspection(Vector3 Input, VoxelRay? DomainRay, OccupancyRayResult? Evidence,
    float Multiplier, FlowSample Result);

/// <summary>Direct binary upstream shelter at continuous positions, evaluated at Flow.SimulationSeconds.
/// Holds only the two supplied immutable publications. Rebind for a later read.</summary>
public readonly struct ResponsiveFlow
{
    public OccupancyView Geometry { get; }
    public ActiveFlowObservation Flow { get; }
    public double Distance { get; }
    public float ShelteredMultiplier { get; }
    public int MaxWork { get; }

    public ResponsiveFlow(OccupancyView geometry, ActiveFlowObservation flow, double distance = 8,
        float shelteredMultiplier = .25f, int maxWork = 16_384)
    {
        ArgumentNullException.ThrowIfNull(flow);
        if (!ReferenceEquals(geometry.Lattice, flow.Authored.Prevailing.Source.Lattice))
            throw new ArgumentException("Flow and geometry must use the same domain lattice.", nameof(geometry));
        if (!double.IsFinite(distance) || distance < 0) throw new ArgumentOutOfRangeException(nameof(distance));
        if (!(shelteredMultiplier is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(shelteredMultiplier));
        ArgumentOutOfRangeException.ThrowIfNegative(maxWork);
        Geometry = geometry;
        Flow = flow;
        Distance = distance;
        ShelteredMultiplier = shelteredMultiplier;
        MaxWork = maxWork;
    }

    public FlowSample Sample(DomainPoint position) => Evaluate(position, out _, out _, out _, out _);

    /// <summary>Returns the number of geometry queries. Each result carries its own resolution flag.</summary>
    public int SamplePositions(ReadOnlySpan<DomainPoint> positions, Span<FlowSample> results)
    {
        if (results.Length < positions.Length) throw new ArgumentException("Output must fit all samples.", nameof(results));
        int rays = 0;
        for (int i = 0; i < positions.Length; i++)
        {
            results[i] = Evaluate(positions[i], out _, out var ray, out _, out _);
            if (ray.HasValue) rays++;
        }
        return rays;
    }

    public FlowInspection Inspect(DomainPoint position)
    {
        var result = Evaluate(position, out var input, out var ray, out var evidence, out float multiplier);
        return new(input, ray, evidence, multiplier, result);
    }

    private FlowSample Evaluate(DomainPoint position, out Vector3 input, out VoxelRay? ray,
        out OccupancyRayResult? evidence, out float multiplier)
    {
        input = Flow.Sample(position);
        multiplier = 1;
        ray = null;
        evidence = null;
        if (Distance == 0 || ShelteredMultiplier == 1 || !HorizontalShelter.TryUpstream(input, 0, out var upstream))
            return new(input, true);

        var domainRay = new VoxelRay(position, upstream, Distance);
        ray = domainRay;
        var proof = Geometry.Cast(Geometry.Lattice.ToFinestRay(domainRay), RayQuery.Any, maxWork: MaxWork);
        evidence = proof;
        if (proof.Proof != RayProof.Hit) return new(input, proof.Proof == RayProof.Miss);
        multiplier = ShelteredMultiplier;
        return new(HorizontalShelter.Attenuate(input, multiplier), true);
    }
}
