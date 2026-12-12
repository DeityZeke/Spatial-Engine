using System.Numerics;

namespace SpatialLab.Wind;

public enum WindSampling { Direct, Discrete }

public readonly record struct WindSliceResult(int Written, long Total);

/// <summary>A value configuration over shared immutable wind and lattice backing.</summary>
public readonly struct WindField
{
    private readonly WindSource? _source;
    public WindSource Source => _source ?? throw new InvalidOperationException("Construct a wind field before sampling.");
    public DomainLattice Lattice { get; }
    public int EvaluationDepth { get; }

    public WindField(DomainLattice lattice, WindSource source, int evaluationDepth)
    {
        ArgumentNullException.ThrowIfNull(lattice);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)evaluationDepth, (uint)lattice.MaxDepth, nameof(evaluationDepth));
        Lattice = lattice;
        _source = source;
        EvaluationDepth = evaluationDepth;
    }

    public WindField WithEvaluationDepth(int depth) => new(Lattice, Source, depth);
    public WindField WithSource(WindSource source) => new(Lattice, source, EvaluationDepth);

    public Vector3 SampleSource(DomainPoint position, double time) => Source.Sample(position, time);
    public Vector3 SampleAtCenter(CellAddress address, double time) => Source.Sample(Lattice.GetCenter(address), time);
    public Vector3 Evaluate(DomainPoint position, double time) => Source.Sample(Center(position), time);
    public Vector3 EvaluateAtCenter(CellAddress address, double time) => Source.Sample(Center(address), time);

    internal static Vector3 ReadQuantized(WindSource source, LatticeQuantizer quantizer, DomainPoint position, double time)
    {
        if (source.Representation == WindRepresentation.Constant)
        {
            quantizer.ValidatePosition(position);
            return source.Read(default, time);
        }
        var center = source.IsHeightIndependent
            ? quantizer.QuantizeHorizontalToCenter(position) : quantizer.QuantizeToCenter(position);
        return source.Read(center, time);
    }

    /// <summary>Writes one result per input position in input order. The buffer must fit all inputs.</summary>
    public void SamplePositions(ReadOnlySpan<DomainPoint> input, double time, Span<Vector3> output, WindSampling sampling = WindSampling.Direct)
    {
        var source = Source;
        ValidateBatch(input.Length, output.Length, time, sampling);
        if (sampling == WindSampling.Direct)
        {
            for (int i = 0; i < input.Length; i++) output[i] = source.Read(input[i], time);
        }
        else
        {
            var quantizer = Lattice.PrepareQuantization(EvaluationDepth);
            for (int i = 0; i < input.Length; i++) output[i] = ReadQuantized(source, quantizer, input[i], time);
        }
    }

    /// <summary>Writes one result per logical address in input order. Direct samples the addressed center.</summary>
    public void SampleAddresses(ReadOnlySpan<CellAddress> input, double time, Span<Vector3> output, WindSampling sampling = WindSampling.Direct)
    {
        var source = Source;
        ValidateBatch(input.Length, output.Length, time, sampling);
        if (sampling == WindSampling.Direct)
        {
            for (int i = 0; i < input.Length; i++) output[i] = source.Read(Lattice.GetCenter(input[i]), time);
        }
        else
        {
            for (int i = 0; i < input.Length; i++) output[i] = source.Read(Center(input[i]), time);
        }
    }

    /// <summary>Fills a bounded slice of logical centers in X-fastest order. The output length caps the work.</summary>
    public WindSliceResult SampleRootSlice(GridPoint root, int depth, long localY, long start, double time,
        Span<Vector3> output, WindSampling sampling = WindSampling.Direct)
    {
        var source = Source;
        ValidateBatch(0, output.Length, time, sampling);
        Lattice.GetFinestBounds(new(root, new(0, localY, 0), depth));
        long edge = 1L << depth, total = edge * edge;
        if ((ulong)start > (ulong)total)
            throw new ArgumentOutOfRangeException(nameof(start));
        int count = (int)Math.Min(output.Length, total - start);
        for (int i = 0; i < count; i++)
        {
            long index = start + i;
            CellAddress address = new(root, new(index & (edge - 1), localY, index >> depth), depth);
            output[i] = source.Read(sampling == WindSampling.Direct ? Lattice.GetCenter(address) : Center(address), time);
        }
        return new(count, total);
    }

    private DomainPoint Center(DomainPoint position) => Lattice.QuantizeToCenter(position, EvaluationDepth);

    private DomainPoint Center(CellAddress address)
    {
        // Validate caller-supplied address before calculating the containing evaluation cell.
        if (address.Depth <= EvaluationDepth) return Center(Lattice.GetCenter(address));
        var min = Lattice.GetFinestBounds(address).Min;
        return Lattice.GetCenter(Lattice.ResolveFinest(min, EvaluationDepth));
    }

    internal static void ValidateBatch(int count, int capacity, double time, WindSampling sampling)
    {
        WindSource.ValidateTime(time);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)sampling, (uint)WindSampling.Discrete, nameof(sampling));
        if (capacity < count)
            throw new ArgumentException("Output must fit all samples.", "output");
    }
}
