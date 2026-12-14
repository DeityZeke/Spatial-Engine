using System.Diagnostics;
using SpatialLab;
using SpatialLab.Flow;

internal sealed class SandboxHostDiagnostic : IDisposable
{
    private readonly string _mode;
    private readonly SandboxWindowsTiming.TimerPeriod _timer;
    private readonly SandboxRuntimeTrace _trace;
    private readonly List<Surface> _surfaces = new(192);
    private ActiveFlowWork? _completedWork;
    private long _start;
    private long _advanceBytes, _publishBytes;
    private int _advanceCalls, _publishCalls;
    private bool _active;
    private SandboxWindowsTiming.MemorySample _heapStart, _heapEnd;
    private object? _backing;

    public ActiveFlowWork? Work { get; private set; }
    public bool ObserveSurface => _mode != "allocation";
    private readonly record struct Surface(string Stage, GridPoint Region, RegionOccupancy Occupancy, int CellsVisited,
        int NeighborTests, int Faces, double BeginMs, double EndMs, double WallMs, double? CpuMs, ulong? CpuCycles);

    public SandboxHostDiagnostic(string mode)
    {
        _mode = mode;
        _timer = new(mode == "surface-timer1" ? 1u : 0u);
        try
        {
            _ = SandboxWindowsTiming.ReadThread();
            _trace = new(mode == "allocation", mode != "allocation");
        }
        catch
        {
            _timer.Dispose();
            throw;
        }
    }

    public void Begin(long start, DateTime utc)
    {
        _start = start;
        _active = true;
        if (_mode == "allocation") Work = new() { CaptureAllocations = true };
        _heapStart = SandboxWindowsTiming.Memory();
        _trace.Begin(utc);
    }

    public void End(SandboxEnvironment environment)
    {
        if (!_active) return;
        _active = false;
        _completedWork = Work;
        Work = null;
        _trace.End(DateTime.UtcNow);
        _heapEnd = SandboxWindowsTiming.Memory();
        if (_completedWork is not null) _backing = environment.DiagnosticBacking();
    }

    public void WriterAllocation(bool update, long bytes)
    {
        if (update) { _advanceCalls++; _advanceBytes += bytes; }
        else { _publishCalls++; _publishBytes += bytes; }
    }

    public void RecordSurface(SandboxSurfaceSample sample, string stage)
    {
        if (!_active) return;
        _surfaces.Add(new(stage, sample.Region, sample.Occupancy, sample.CellsVisited, sample.NeighborTests, sample.Faces,
            Ms(sample.Started - _start), Ms(sample.Finished - _start), Ms(sample.Finished - sample.Started), sample.CpuMs, sample.CpuCycles));
    }

    public object Finish()
    {
        _timer.Dispose();
        using var process = Process.GetCurrentProcess();
        var work = _completedWork;
        return new
        {
            Mode = _mode, Timer = new { _timer.Before, _timer.During, _timer.After },
            Priority = process.PriorityClass.ToString(), WriterThread = SandboxWindowsTiming.ThreadId(),
            HeapStart = _heapStart, HeapEnd = _heapEnd, Trace = _trace.Summary(), Backing = _backing,
            Allocation = work is null ? null : new
            {
                AdvanceCalls = _advanceCalls, PublishCalls = _publishCalls, work.Publications,
                AdvanceThreadBytes = _advanceBytes, PublishThreadBytes = _publishBytes,
                work.ContributorBytes, work.WriterAuthorityBytes,
                OtherAdvanceBytes = _advanceBytes - work.ContributorBytes - work.WriterAuthorityBytes,
                work.PreparationBytes, work.HierarchyBytes, work.ValidationBytes, work.DirectoryBytes,
                OtherReconstructionBytes = work.MutationBytes - work.HierarchyBytes - work.ValidationBytes - work.DirectoryBytes,
                work.CompositionBytes, work.VisibilityBytes,
                OtherPublishBytes = _publishBytes - work.PreparationBytes - work.MutationBytes - work.CompositionBytes - work.VisibilityBytes
            },
            SurfacePhases = _surfaces
        };
    }

    public void Dispose()
    {
        try { _trace.Dispose(); }
        finally { _timer.Dispose(); }
    }

    private static double Ms(long ticks) => ticks * 1000d / Stopwatch.Frequency;
}
