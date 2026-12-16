namespace SpatialLab.Thermal;

public readonly record struct ThermalBalance(double InitialJ, double InjectedJ, double BoundaryJ, double CurrentJ,
    double MinCelsius, double MaxCelsius)
{
    public double ImportedJ { get; init; }
    public double ExportedJ { get; init; }
    public double ExpectedJ => InitialJ + InjectedJ + ImportedJ - ExportedJ + BoundaryJ;
    public double ResidualJ => CurrentJ - ExpectedJ;
    public double AbsoluteErrorJ => Math.Abs(ResidualJ);
    public double? RelativeError => ExpectedJ == 0 ? null : AbsoluteErrorJ / Math.Abs(ExpectedJ);
}

/// <summary>A complete immutable publication. Temperatures in Celsius, energy relative to 20 °C.</summary>
public sealed class ThermalView
{
    private readonly double[] _energy;
    private readonly double _boundaryJ;
    private readonly double[]? _capacity;
    public long? GeometryRevision { get; }
    public ThermalPartition? Partition { get; }
    public double ImportedJ { get; }
    public double ExportedJ { get; }
    public ThermalGrid Grid { get; }
    public long Revision { get; }
    public double SimulationSeconds { get; }
    public long Substeps { get; }
    public double InitialJ { get; }
    public double InjectedJ { get; }

    internal ThermalView(ThermalGrid grid, double[] energy, long revision, double seconds, long steps, double initial, double injected,
        ThermalMap? map, double imported, double exported, double boundaryJ = 0)
    {
        Grid = grid;
        _boundaryJ = boundaryJ;
        _capacity = map?.Capacity;
        GeometryRevision = map?.Geometry.Revision;
        Partition = map?.Partition;
        ImportedJ = imported;
        ExportedJ = exported;
        _energy = (double[])energy.Clone();
        Revision = revision;
        SimulationSeconds = seconds;
        Substeps = steps;
        InitialJ = initial;
        InjectedJ = injected;
    }

    private double Offset(int i) => _energy[i] / (_capacity?[i] ?? Grid.Capacity);
    public double Sample(DomainPoint position) => ThermalGrid.ReferenceCelsius + Offset(Grid.Locate(position));
    public double CapacityAt(DomainPoint position)
    {
        int i = Grid.Locate(position);
        return _capacity?[i] ?? Grid.Capacity;
    }

    public void SamplePositions(ReadOnlySpan<DomainPoint> positions, Span<double> results)
    {
        if (positions.Length > results.Length) throw new ArgumentException("Output too short.", nameof(results));
        for (int i = 0; i < positions.Length; i++) results[i] = Sample(positions[i]);
    }

    /// <summary>Volume-weighted mean over a nonempty contained half-open box, including fractional cells.</summary>
    public double Average(DomainBounds region)
    {
        var a = region.Min;
        var b = region.Max;
        var origin = Grid.Origin;
        var max = Grid.Bounds.Max;
        if (!(a.X < b.X && a.Y < b.Y && a.Z < b.Z && a.X >= origin.X && a.Y >= origin.Y && a.Z >= origin.Z &&
            b.X <= max.X && b.Y <= max.Y && b.Z <= max.Z))
            throw new ArgumentOutOfRangeException(nameof(region));
        int x0 = Grid.Cell(a.X,origin.X), x1 = Grid.Cell(Math.BitDecrement(b.X),origin.X);
        int y0 = Grid.Cell(a.Y,origin.Y), y1 = Grid.Cell(Math.BitDecrement(b.Y),origin.Y);
        int z0 = Grid.Cell(a.Z,origin.Z), z1 = Grid.Cell(Math.BitDecrement(b.Z),origin.Z);
        int h = Grid.CellMetres;
        double sum = 0, weight = 0;
        for (int z = z0; z <= z1; z++)
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            double w = Fraction(origin.X + (long)x*h, a.X,b.X) * Fraction(origin.Y + (long)y*h, a.Y,b.Y)
                * Fraction(origin.Z + (long)z*h, a.Z,b.Z);
            sum += Offset(Grid.Index(x,y,z)) * w;
            weight += w;
        }
        return ThermalGrid.ReferenceCelsius + sum/weight;

        double Fraction(double start, double low, double high) =>
            (Math.Min(start + h,high) - Math.Max(start,low)) / (high-low);
    }

    /// <summary>Explicit full-volume diagnostic, outside publication and ordinary reads.</summary>
    public ThermalBalance Measure()
    {
        double total = 0, correction = 0, min = double.PositiveInfinity, max = double.NegativeInfinity;
        for (int i = 0; i < _energy.Length; i++)
        {
            double energy = _energy[i];
            double t = ThermalGrid.ReferenceCelsius + Offset(i);
            double term = energy - correction;
            double next = total + term;
            correction = (next - total) - term;
            total = next;
            min = Math.Min(min,t);
            max = Math.Max(max,t);
        }
        return new(InitialJ, InjectedJ, _boundaryJ, total, min, max)
            { ImportedJ = ImportedJ, ExportedJ = ExportedJ };
    }
}
