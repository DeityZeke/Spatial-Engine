using System.Numerics;

namespace SpatialLab.Flow;

/// <summary>A coherent immutable observation of authored flow and transient additive flow.</summary>
public sealed class ActiveFlowObservation
{
    internal ActiveFlowObservation(LocalFlowField authored, LocalFlowField dynamic, long revision, double simulationSeconds)
        => (Authored, Dynamic, Revision, SimulationSeconds) = (authored, dynamic, revision, simulationSeconds);

    public LocalFlowField Authored { get; }
    internal LocalFlowField Dynamic { get; }
    public long Revision { get; }
    public double SimulationSeconds { get; }
    public int DynamicOwners => Dynamic.OwnerCount;

    public Vector3 Sample(DomainPoint position)
    {
        var authored = Authored.Sample(position);
        return Dynamic.OwnerCount == 0 ? authored : Combine(authored, Dynamic.Sample(position));
    }

    /// <summary>Evaluates the consumer-cell center after checking coverage of the original position.</summary>
    public Vector3 Evaluate(DomainPoint position, int samplingDepth)
    {
        var config = Authored.Prevailing;
        var source = config.Source;
        if (source.Region is not null) _ = config.ResolveOwnership(position);
        return Sample(source.Lattice.QuantizeToCenter(position, samplingDepth));
    }

    public Vector3 Evaluate(DomainPoint position) => Evaluate(position, Authored.Prevailing.SamplingDepth);

    public void SamplePositions(ReadOnlySpan<DomainPoint> input, Span<Vector3> output)
    {
        if (output.Length < input.Length) throw new ArgumentException("Output must fit all samples.", nameof(output));
        if (Dynamic.OwnerCount == 0) { Authored.SamplePositions(input, output); return; }
        for (int i = 0; i < input.Length; i++) output[i] = Sample(input[i]);
    }

    /// <summary>Counts immutable hierarchy payload with shared backing counted once.</summary>
    public static LocalFlowStorage MeasureStorage(ReadOnlySpan<ActiveFlowObservation> observations)
    {
        var views = new LocalFlowField[checked(observations.Length * 2)];
        for (int i = 0; i < observations.Length; i++)
        {
            views[2 * i] = observations[i].Authored;
            views[2 * i + 1] = observations[i].Dynamic;
        }
        return LocalFlowField.MeasureStorage(views);
    }

    internal static Vector3 Combine(Vector3 authored, Vector3 disturbance) =>
        disturbance == Vector3.Zero ? authored : authored + disturbance;
}
