using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SpatialLab;

internal sealed partial class Campaign(ComparedBackend backend, long memoryLimit, bool incremental, bool publicationStudy, TreePageMode pages,
    RootDirectoryMode directory, bool directoryStudy, bool compress, bool pathStudy, RootAccelerationMode acceleration, bool rootStudy,
    UniformLayout? uniform, RayOptions rayOptions, bool directColumnRoots, CompressionAwareness awareness)
{
    private const int Samples = 5;
    private const int Warmups = 2;
    private static readonly DomainLattice Lattice = KickoffFixture.CreateLattice();
    private readonly List<Result> _results = [];
    private readonly List<object> _skips = [];

    public static void Run(string group, ComparedBackend backend, int memoryMiB, int maxResident, bool incremental = false, bool publicationStudy = false, TreePageMode pages = TreePageMode.None,
        RootDirectoryMode directory = RootDirectoryMode.Flat, bool directoryStudy = false, bool compress = false, bool pathStudy = false,
        RootAccelerationMode acceleration = RootAccelerationMode.None, bool rootStudy = false, UniformLayout? uniform = null,
        RayOptions rayOptions = RayOptions.Scalar, bool directColumnRoots = false, CompressionAwareness awareness = CompressionAwareness.Disabled)
    {
        var worker = new Campaign(backend, memoryMiB * 1024L * 1024, incremental, publicationStudy, pages, directory, directoryStudy, compress, pathStudy,
            acceleration, rootStudy, uniform, rayOptions, directColumnRoots, awareness);
        switch (group)
        {
            case "A": worker.Spacing(); break;
            case "B": worker.Residency(maxResident); break;
            case "C": worker.Density(); break;
            case "D": worker.Resolution(); break;
            case "E": worker.Edits(false); break;
            case "F": worker.Edits(true); break;
            case "G": worker.MutationScale(); break;
            case "H": worker.Precompute(); break;
            case "I": worker.LargeResidency(maxResident); break;
            case "J": worker.DirectoryMutations(); break;
            case "K": worker.DirectoryReads(); break;
            case "L": worker.PathReads(); break;
            case "M": worker.PathMutations(); break;
            case "N": worker.RootSpacing(); break;
            case "O": worker.RootPopulations(); break;
            case "P": worker.RootMembershipEdits(); break;
            case "Q": worker.UniformReads(); break;
            case "R": worker.UniformEdits(); break;
            case "S": worker.UniformExtreme(); break;
            case "U": worker.TraversalBlocks(); break;
            case "V": worker.TraversalWorlds(); break;
            case "X": worker.TraversalPhases(); break;
            case "AC": worker.ParentRecordScans(); break;
            case "AD": worker.PreparedBlocks(); break;
            case "AE": worker.ParentRecordWorkloads(); break;
            case "AF": worker.CompositionGrowth(); break;
            case "AG": worker.CompositionAggregate(); break;
            case "AH": worker.CompositionFirstUse(); break;
            case "AI": worker.CompositionEditMix(); break;
            case "AO": worker.CompressedColumnDepths(); break;
            case "AP": worker.CompressedColumnFanout(); break;
            case "AQ": worker.PageBoundaryWorkloads(); break;
            case "AR": worker.BoundPageScans(); break;
            case "AT": worker.CompressionDistribution(); break;
            case "AU": worker.TraversalReuse(); break;
            default: throw new ArgumentException("Unknown campaign group.", nameof(group));
        }

        using var process = Process.GetCurrentProcess();
        var json = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Group = group, Backend = backend, Incremental = incremental, Pages = pages, Directory = directory, Compress = compress,
            Acceleration = acceleration, UniformLayout = uniform, RayOptions = rayOptions, DirectColumnRoots = directColumnRoots, Awareness = awareness,
            Samples, Warmups, Seed = KickoffFixture.Seed,
            Runtime = RuntimeInformation.FrameworkDescription, Architecture = RuntimeInformation.ProcessArchitecture,
            ProcessPeakWorkingSetBytes = process.PeakWorkingSet64, ProcessPeakPagedBytes = process.PeakPagedMemorySize64,
            DescriptorSizes = group == "H" ? new
            {
                PackedNode = System.Runtime.CompilerServices.Unsafe.SizeOf<TreeNode>(),
                UpperNode = System.Runtime.CompilerServices.Unsafe.SizeOf<SiblingNode>(),
                PageBranchView = System.Runtime.CompilerServices.Unsafe.SizeOf<PageBranch>(),
                Entry = System.Runtime.CompilerServices.Unsafe.SizeOf<BrickEntry>(),
                Occupancy = System.Runtime.CompilerServices.Unsafe.SizeOf<SpatialBlock64>(),
                LocalOffset = sizeof(ushort)
            } : null,
            Cases = worker._results, Skips = worker._skips
        }, json));
    }

    private ComparisonWorld World(DomainLattice? lattice = null) =>
        new(lattice ?? Lattice, backend, incremental, pages, directory, compress, acceleration, directColumnRoots, awareness);

    private sealed record Result(string Case, int Axis, int Operations, string Checksum,
        double[] NsPerOp, double[] AllocatedBytesPerOp, object? Work, object? Memory);

    private void Measure(string name, int axis, int operations, Func<int, ulong> operation,
        object? work = null, object? memory = null)
    {
        ulong checksum = 0;
        var ns = new double[Samples];
        var bytes = new double[Samples];
        for (int sample = -Warmups; sample < Samples; sample++)
        {
            var allocated = GC.GetAllocatedBytesForCurrentThread();
            var start = Stopwatch.GetTimestamp();
            ulong hash = 14695981039346656037UL;
            for (int i = 0; i < operations; i++)
                hash = Mix(hash, operation(i));
            var elapsed = Stopwatch.GetTimestamp() - start;
            var delta = GC.GetAllocatedBytesForCurrentThread() - allocated;

            if (sample == -Warmups)
                checksum = hash;
            else if (hash != checksum)
                throw new InvalidOperationException($"Unstable query checksum for {name}/{axis}.");

            if (sample >= 0)
            {
                ns[sample] = ToNs(elapsed) / operations;
                bytes[sample] = (double)delta / operations;
            }
        }

        _results.Add(new Result(name, axis, operations, Hex(checksum), ns, bytes, work, memory));
    }

    private static double ToNs(long ticks) => ticks * (1_000_000_000.0 / Stopwatch.Frequency);
    private static ulong Mix(ulong hash, ulong value) => unchecked((hash ^ value) * 1099511628211UL);
    private static string Hex(ulong hash) => hash.ToString("X16", CultureInfo.InvariantCulture);

    private static ulong Hash(BrickRayResult result) => Hash(result.Proof, result.Stop, result.EarlierGap, result.Candidate);

    private static ulong Hash(RayProof proof, QueryStop stop, QueryStop gap, WorldVoxelHit? candidate)
    {
        ulong hash = Mix((ulong)proof, (ulong)stop);
        hash = Mix(hash, (ulong)gap);
        if (candidate is not { } hit)
            return hash;

        hash = Mix(hash, unchecked((ulong)hit.Cell.X));
        hash = Mix(hash, unchecked((ulong)hit.Cell.Y));
        hash = Mix(hash, unchecked((ulong)hit.Cell.Z));
        hash = Mix(hash, BitConverter.DoubleToUInt64Bits(hit.Interval.Enter));
        return Mix(hash, BitConverter.DoubleToUInt64Bits(hit.Interval.Exit));
    }

    private static VoxelRay Ray(double x, double y, double z, double end) =>
        new(new DomainPoint(x, y, z), new DomainPoint(1, 0, 0), end);

    private static LabEdit Occupy(long x, long y, long z) => new(LabEditKind.Occupy, new GridPoint(x, y, z));

    private static void Apply(ComparisonWorld world, ReadOnlySpan<LabEdit> edits)
    {
        foreach (var edit in edits)
            if (edit.Kind == LabEditKind.NonresidentBrick)
                world.SetNonresident(edit.Position);
            else if (edit.Kind == LabEditKind.EmptyBrick)
                world.SetBrick(edit.Position, default);
            else
                world.SetCell(edit.Position, edit.Kind == LabEditKind.Occupy);
    }

    private static void Check(bool condition, string context)
    {
        if (!condition)
            throw new InvalidOperationException($"Independent reference mismatch: {context}");
    }

    private static void CheckRay(BrickRayResult expected, BrickRayResult actual, RayQuery mode, string context)
    {
        Check(expected.Proof == actual.Proof && expected.Stop == actual.Stop
            && (mode == RayQuery.Any || expected.Candidate == actual.Candidate), $"{context}, {mode}, {expected} vs {actual}");
    }

    private static void Account(ComparedSnapshot snapshot, SnapshotAccounting accounting)
    {
        if (snapshot.Flat is { } flat)
            flat.Account(accounting);
        else
            snapshot.Tree!.Account(accounting);
    }

    private object Memory(ComparedSnapshot snapshot, long managedBaseline)
    {
        using var process = Process.GetCurrentProcess();
        long managedLive = GC.GetTotalMemory(true) - managedBaseline;
        var accounting = new SnapshotAccounting();
        Account(snapshot, accounting);
        int unavailable = snapshot.Flat?.Memory.NonresidentBricks ?? snapshot.Tree!.Memory.NonresidentBricks;
        int nodes = snapshot.Tree?.Memory.Nodes ?? 0;
        int bricks = snapshot.ResidentBricks;
        long occupied = snapshot.OccupiedVoxels;
        return new
        {
            ResidentBricks = bricks, NonresidentBricks = unavailable, OccupiedVoxels = occupied, Nodes = nodes,
            Roots = snapshot.Tree?.Memory.Roots, DirectoryOccupancy = snapshot.Tree?.DirectoryOccupancy(),
            FlatDirectoryCapacity = snapshot.Flat?.Memory.DirectoryCapacity,
            DomainAddressableCells = "2^156", OmittedNodes = snapshot.Tree?.Memory.OmittedNodes,
            CompressedPaths = snapshot.Tree?.Memory.CompressedPaths, PathLogicalLevels = snapshot.Tree?.Memory.PathLogicalLevels,
            PathDescriptorBytes = snapshot.Tree?.Memory.CompressedPaths * 24L,
            Chains = pathStudy ? snapshot.Tree?.Chains() : null,
            RepresentedSlots = 64L * (bricks + unavailable),
            TerminalOccupancyPayloadBytes = bricks * 8L, InternalSlots = accounting,
            ReservedBytesPerVoxel = occupied == 0 ? (double?)null : (double)accounting.ReservedBytes / occupied,
            ReservedBytesPerResidentBrick = bricks == 0 ? (double?)null : (double)accounting.ReservedBytes / bricks,
            DescriptorBytesPerNode = nodes == 0 ? (double?)null : (double)accounting.NodeBytes / nodes,
            ManagedLiveDeltaBytes = managedLive, SiblingGroups = snapshot.Tree?.Memory.Groups,
            Pages = snapshot.Tree?.Memory.Pages, PageBranches = snapshot.Tree?.Memory.PageBranches,
            CompactTerminals = snapshot.Tree?.Memory.CompactTerminals, AvailabilityBytes = snapshot.Tree?.Memory.AvailabilityBytes,
            WorkingSetBytes = process.WorkingSet64, PrivateBytes = process.PrivateMemorySize64
        };
    }

    private object Trace(ComparedSnapshot snapshot, VoxelRay ray, RayQuery mode,
        int? cap = null, int budget = int.MaxValue, bool captureEmptyDistance = false)
    {
        if (snapshot.Flat is { } flat)
        {
            var steps = captureEmptyDistance ? new BrickStep[65_536] : [];
            var trace = new BrickRayTrace(steps, []);
            var result = BrickRayTraversal.Query(flat, ray, mode, ref trace, cap, budget, rayOptions);
            double empty = 0;
            for (int i = 0; i < trace.BrickCount; i++)
                if (steps[i].Kind == BrickKind.Empty)
                    empty += steps[i].Interval.Exit - steps[i].Interval.Enter;
            Check(!captureEmptyDistance || trace.BrickCount == trace.Counters.DirectoryProbes, "empty interval trace truncation");
            return new { Result = result, Grid = trace.Counters, EmptyParameter = captureEmptyDistance ? empty : (double?)null };
        }

        var tree = new TreeRayTrace(0, 0, expandUniformAny: false, measureRootLookup: rootStudy);
        var hit = TreeRayTraversal.Query(snapshot.Tree!, ray, mode, cap, budget, tree, rayOptions);
        return new
        {
            Result = hit, Tree = new { tree.RootProbes, tree.NodeVisits, tree.MasksUsed, tree.ChildTests, tree.ChildIndices,
                tree.Descents, tree.Ascents, tree.Terminals, tree.TerminalLoads, tree.LocalSteps, tree.Deepest, tree.Paths, tree.LogicalPathSteps, tree.ClipTests,
                tree.PrefixMisses, tree.ReplayedPathSteps, tree.PathEndpoints,
                tree.AwarePageRoots, tree.OrdinaryPageRoots, tree.AwarePageVisits, tree.OrdinaryPageVisits,
                tree.SubtreeHandoffs, tree.HandoffChecks,
                tree.RootTests, tree.MissingRoots, tree.IndexVisits, tree.IndexCandidates, tree.SkippedRoots, tree.SkippedParameter, tree.UsedRootIndex,
                RootLookupDiagnosticNs = rootStudy ? (double?)ToNs(tree.RootLookupTicks) : null }, tree.EmptyParameter
        };
    }
}
