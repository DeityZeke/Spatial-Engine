using System.Diagnostics;
using System.Numerics;

namespace SpatialLab.Flow;

public enum AirState : byte { Unresolved, Solid, Still, Modified, Exposed }
public readonly record struct AirSample(Vector3 Velocity, AirState State);
public enum BeamLayout { Fine, Split, Merge }

/// <summary>Local travel is +Z. Signed permutations map the solve and input onto the same world grid.</summary>
public readonly record struct WindBox(int X, int Y, int Width, int Height, int Length, int Axis = 3)
{
    // Signed coordinate of the inlet along the travel axis. The sweep indexes planes from zero.
    public int Inlet { get; init; }
    public int Area => Width * Height;
    public Vector3 World(Vector3 p) => Axis switch
    {
        3 => p, -3 => new(p.X,p.Y,-p.Z), 1 => new(p.Z,p.Y,-p.X),
        -1 => new(-p.Z,p.Y,p.X), _ => throw new ArgumentException("Expected ±1 or ±3.")
    };
    public Vector3 Local(Vector3 p) => Axis switch
    {
        3 => p, -3 => new(p.X,p.Y,-p.Z), 1 => new(-p.Z,p.Y,p.X), _ => new(p.Z,p.Y,-p.X)
    };
    public GridPoint Cell(int x, int y, int z) => AbsoluteCell(x,y,z+Inlet);
    private GridPoint AbsoluteCell(int x, int y, int z) => Axis switch
    {
        3 => new(x,y,z), -3 => new(x,y,-1-z), 1 => new(z,y,-1-x), _ => new(-1-z,y,x)
    };
}

public readonly record struct SweepOptions(BeamLayout Layout = BeamLayout.Merge, int Reach = 6,
    int Schedule = 0, int ProofBudget = 16384, bool Audit = false, int Upstream = 0, bool BlendOnly = false, bool Detail = false,
    int Spread = 0, bool Exterior = false)
{
    public SweepOptions() : this(BeamLayout.Merge) { }
    public bool Local { get; init; }
    internal WindowMode Windows { get; init; }
    internal ScalarFilter Filter { get; init; }
    internal int ExchangeDivisor { get; init; }
}

public readonly record struct Route(int X, int Y, int Z, int Distance, double Input, double Offer,
    double Left, double Right, double Down, double Up, double Passed);

/// <summary>Optional diagnostic output. Nothing in this object is retained by the reader.</summary>
public sealed class SweepWork
{
    internal WindowStats? Windows;
    internal long CandidateTicks,PairTicks,RestoreTicks,WindowTicks,CueTicks,AccessTicks;
    internal long MaskReads,MaskWrites,Enumerated,RestoringPlanes,Negative;
    internal ulong TransitionHash;
    public long EligibleApproach, Adjusted, CueWrites, Starts, Resets, Expired, Cut, Live, Recovery;
    public long MixingPlanes, Scanned, Candidates, GeometryRejected, Inactive, Equal, Tiny, Modified, RecoveryOnly;
    public long[] Magnitudes = [];
    public List<WindEvent> Events = [];
    public long FineReads, NeighborChecks, BeamPlanes;
    public int PeakBeams, OutletBeams;
    public long Cells, Queries, Classified, Masks, Visits, Splits, Merges, Sends, Updates, Gaps, Receivers, Writes;
    public long Exchanges, Edges, MixTicks, InitializeTicks, WriteTicks;
    public double Supplied, Damped, Transferred, ExchangeResidual, Expanded;
    public List<WindPlane> Planes = [];
    public long Lookups, EarlySends;
    public double EarlyRejected, EarlySent;
    public double Prescribed, Outlet, Inaccessible, Capacity, Unresolved, TangentClip, Cancellation, AreaError;
    public long EvidenceTicks, FrontTicks, ClearTicks, MergeTicks, RoutingTicks, ScratchBytes;
    public long PrepareTicks, PublishTicks;
    public List<Route> Routes = [];
    public string? Failure;
}

public sealed class DownstreamView
{
    private readonly AirSample[] _values;
    public OccupancyView Geometry { get; }
    public ActiveFlowObservation Flow { get; }
    public WindBox Box { get; }
    public bool Resolved => _values.Length != 0;
    public long PayloadBytes => (long)_values.Length * System.Runtime.CompilerServices.Unsafe.SizeOf<AirSample>();
    internal DownstreamView(OccupancyView geometry, ActiveFlowObservation flow, WindBox box, AirSample[] values)
        => (Geometry, Flow, Box, _values) = (geometry, flow, box, values);

    public AirSample Sample(Vector3 position)
    {
        Vector3 p = Box.Local(position);
        if (!Resolved || !(p.X >= Box.X && p.X < Box.X + Box.Width && p.Y >= Box.Y &&
            p.Y < Box.Y + Box.Height && p.Z >= Box.Inlet && p.Z < Box.Inlet + Box.Length)) return default;
        return _values[(int)MathF.Floor(p.X) - Box.X + Box.Width *
            ((int)MathF.Floor(p.Y) - Box.Y + Box.Height * ((int)MathF.Floor(p.Z)-Box.Inlet))];
    }
    public void SamplePositions(ReadOnlySpan<Vector3> points, Span<AirSample> results)
    {
        if (results.Length < points.Length) throw new ArgumentException(nameof(results));
        for (int i = 0; i < points.Length; ++i) results[i] = Sample(points[i]);
    }
}

/// <summary>Single writer. Readers retain the returned observation, including both immutable inputs.</summary>
public sealed class DownstreamWind
{
    private DownstreamView? _current;
    private SweepOptions _options;
    public DownstreamView? Acquire() => Volatile.Read(ref _current);

    public DownstreamView Bind(OccupancyView geometry, ActiveFlowObservation flow, WindBox box,
        SweepOptions options, out SweepWork? work)
    {
        var old = Acquire();
        work = null;
        if (old != null && old.Geometry.SharesPublicationWith(geometry) && old.Flow == flow &&
            old.Box == box && _options == options) return old;
        Volatile.Write(ref _current, null);
        long start = Stopwatch.GetTimestamp();
        var source = flow.Authored.Prevailing.Source;
        if (source.Region != null || flow.Authored.OwnerCount != 0 || flow.DynamicOwners != 0 ||
            source.Lattice != geometry.Lattice || geometry.Lattice.GetCellSize(geometry.Lattice.MaxDepth) != new DomainPoint(1,1,1))
            throw new ArgumentException("A uniform input on the same metre lattice is required.");
        Vector3 p = box.Local(flow.Sample(default));
        if (options.Windows!=WindowMode.FXA && options.Filter!=ScalarFilter.FXA ||
            (options.Filter!=ScalarFilter.F0 || options.ExchangeDivisor!=0) && !options.Local ||
            options.ExchangeDivisor is not (0 or 4 or 6 or 8))
            throw new ArgumentException("Unsupported scalar experiment");
        if (box.Width is < 1 or > 64 || box.Height is < 1 or > 32 || box.Length is < 1 or > 64 ||
            box.X is < -1000000 or > 1000000 || box.Y is < -1000000 or > 1000000 ||
            Math.Abs((long)box.Axis) is not (1 or 3) || options.Reach is < 0 or > 6 ||
            (box.Inlet & 7) != 0 || box.Inlet is < -1000000 or > 1000000 ||
            options.Upstream is < 0 or > 4 || options.Spread is < 0 or > 16 ||
            (options.Upstream > 0 && (options.Reach != 6 || (options.Local || options.Layout != BeamLayout.Fine) && !options.BlendOnly)) ||
            options.ProofBudget is < 0 or > 16384 || p.X != 0 || p.Y != 0 || !(p.Z >= 0 && p.Z <= float.MaxValue/4))
            throw new ArgumentException("Unsupported solve or prevailing input.");
        work = new() { Prescribed = p.Z * (double)box.Area };
        var solver = new WindSweep(box, geometry, p.Z, options, work);
        if (options.Detail) work.InitializeTicks = Stopwatch.GetTimestamp() - start;
        AirSample[] output = solver.Build();
        long built = Stopwatch.GetTimestamp();
        var view = new DownstreamView(geometry, flow, box, output);
        _options = options;
        Volatile.Write(ref _current, view);
        work.PrepareTicks = built - start;
        work.PublishTicks = Stopwatch.GetTimestamp() - built;
        return view;
    }
}
