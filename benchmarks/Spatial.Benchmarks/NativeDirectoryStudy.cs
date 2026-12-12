using System.Diagnostics;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private const int NativeDepth = 7;
    private static readonly GridPoint NativeEdit = new(61, 61, 61);
    private static readonly GridPoint NativeControl = new(62, 61, 61);
    private static readonly GridBounds NativeBox = new(new(56, 56, 56), new(64, 64, 64));
    private static readonly VoxelRay NativeRay = new(new(61.5, 61.5, 61.5), new(1, 0, 0), 8);

    internal static BatchedUniformBrickGrid NativeWriter(string profile, DomainLattice lattice)
    {
        bool slots = profile.EndsWith("-slots", StringComparison.Ordinal);
        string directory = slots ? profile[..^6] : profile;
        return new(lattice, UniformLayout.Overlay, maskSummaries: true,
            backing: slots ? UniformBacking.Slots : UniformBacking.PackedTerminals, directPoints: !slots,
            directory: directory switch
            {
                "flat" => RootDirectoryMode.Flat,
                "hash64" => RootDirectoryMode.Hash64,
                "hash256" => RootDirectoryMode.Hash256,
                _ => throw new ArgumentException("Unknown native directory profile.", nameof(profile))
            });
    }

    private static GridPoint[] NativeKeys(int count, string pattern)
    {
        var keys = new GridPoint[count];
        for (int i = 1, positive = 1; i < count; i++)
        {
            int rank = (i + 1) / 2;
            keys[i] = pattern switch
            {
                "concentrated" => Concentrated(ref positive),
                "grid" or "mixed" => new(i % 40 - 19, i / 1600 + 1, i / 40 % 40 - 19),
                _ => new(i % 2 == 0 ? -rank : rank, 0, 0)
            };
        }
        return keys;

        static GridPoint Concentrated(ref int positive)
        {
            GridPoint key;
            do { key = new(positive++, 0, 0); } while (RootPartitioning.Index(key, RootDirectoryMode.Hash256) != 0);
            return key;
        }
    }

    private static void MeasureNativeDirectory(List<AppMeasurement> rows, string profile, int size, string scene)
    {
        if (scene is "concurrent" or "concurrent-one" or "concurrent-two" or "sustained" or "paced")
        {
            MeasureNativeConcurrency(rows, profile, size, scene switch { "concurrent-one" => 1, "concurrent-two" => 2, _ => 4 }, sustained: scene == "sustained", paced: scene == "paced");
            return;
        }

        var lattice = new DomainLattice(NativeDepth, NativeDepth, NativeDepth, NativeDepth);
        var writer = NativeWriter(profile, lattice);
        var keys = NativeKeys(size, scene);
        long setupAllocated = GC.GetAllocatedBytesForCurrentThread();
        long setup = Stopwatch.GetTimestamp();
        for (int i = 0; i < keys.Length; i++)
        {
            var min = TreeCoordinates.RootMin(keys[i], NativeDepth);
            var root = new CellAddress(keys[i], default, 0);
            if (scene == "mixed" && i % 5 == 2)
            {
                writer.SetCell(min, true);
                writer.SetRegion(lattice.ResolveFinest(min with { X = min.X + 1 }, NativeDepth), CoverageKind.Unavailable);
            }
            else
            {
                writer.SetRegion(root, scene == "mixed" && i % 5 == 3 ? CoverageKind.Unavailable : CoverageKind.Full);
                if (scene == "mixed" && i % 5 == 4)
                    writer.SetRegion(lattice.ResolveFinest(min with { X = min.X + 1 }, NativeDepth), CoverageKind.Empty);
            }
        }
        var initial = writer.Publish();
        double setupNs = ToNs(Stopwatch.GetTimestamp() - setup);
        setupAllocated = GC.GetAllocatedBytesForCurrentThread() - setupAllocated;
        Check(initial.RootCount == size, "authored native population");
        var memory = DirectoryMemory(initial);
        int cycles = size >= 16384 ? 8 : size >= 4096 ? 16 : 32;

        switch (scene)
        {
            case "density": Density(); return;
            case "read": Reads(); return;
            case "mixed": Composed(); return;
            case "grid": Stream(); return;
        }
        foreach (int retained in new[] { 0, 2, 8, 32 })
            History(retained);
        if (scene == "scale" && size <= 16384)
        {
            MeasureApp(rows, "N04", "idle-publish", size, 1024, _ =>
            {
                Check(ReferenceEquals(writer.Published, writer.Publish()), "idle snapshot identity");
                return (ulong)writer.Published.RootCount;
            }, _ => (ulong)size, memory: memory);
            MeasureApp(rows, "N04", "canceled-local-batch", size, 128, _ =>
            {
                var before = writer.Published;
                writer.SetCell(NativeEdit, false);
                writer.SetCell(NativeEdit, true);
                Check(ReferenceEquals(writer.Publish(), before), "canceled native edit identity");
                return (ulong)writer.Published.RootCount;
            }, _ => (ulong)size, memory: memory);
        }
        return;

        void History(int depth)
        {
            var held = new UniformSnapshot?[depth];
            var oldStates = new PointOccupancy[depth];
            int sequence = 0;
            var trace = new UniformResolveTrace();
            writer.Trace = trace;
            Cycle(0);
            var work = writer.LastBatch;
            Cycle(1);
            writer.Trace = null;
            for (int i = 0; i < depth; i++)
                Check(Cycle(i) == (ulong)Expected(i), "history replay");
            MeasureApp(rows, "N04", $"fixed-local-history-{depth}", size, cycles, Cycle,
                i => (ulong)Expected(i), new { Publication = WorkRecord(work), Phases = Phases(trace, 2) },
                DirectoryMemory(writer.Published, held));

            ulong Cycle(int i)
            {
                if (depth > 0)
                {
                    int slot = sequence++ % depth;
                    var current = writer.Published;
                    held[slot] = current;
                    oldStates[slot] = current.GetCell(NativeEdit);
                }
                writer.SetCell(NativeEdit, (i & 1) != 0);
                var post = writer.Publish();
                if (depth > 0)
                {
                    int slot = sequence % depth;
                    if (held[slot] is { } old)
                        Check(old.GetCell(NativeEdit) == oldStates[slot], "previous native state");
                }
                return (ulong)post.GetCell(NativeEdit);
            }
        }

        void Density()
        {
            foreach (int touched in new[] { 1, 2, 4, 16, 64, 256, 1024, size }.Distinct().Where(n => n <= size))
            {
                var addresses = Enumerable.Range(0, touched).Select(i => new CellAddress(keys[(int)((long)i * size / touched)], default, 0)).ToArray();
                Run($"distributed-{touched}", addresses);
            }
            var onePartition = keys.Where(key => RootPartitioning.Index(key, RootDirectoryMode.Hash256) == 0)
                .Select(key => new CellAddress(key, default, 0)).Take(16).ToArray();
            if (onePartition.Length > 1)
                Run($"one-partition-{onePartition.Length}", onePartition);

            void Run(string name, CellAddress[] addresses)
            {
                var trace = new UniformResolveTrace();
                writer.Trace = trace;
                Cycle(0);
                var work = writer.LastBatch;
                Cycle(1);
                writer.Trace = null;
                MeasureApp(rows, "N04", name, size, cycles, Cycle,
                    i => (ulong)((i & 1) == 0 ? addresses.Length : 0) * (ulong)Coverage.Volume(NativeDepth),
                    new { Changed = addresses.Length, Publication = WorkRecord(work), Phases = Phases(trace, 2) }, memory);

                ulong Cycle(int i)
                {
                    var target = (i & 1) == 0 ? CoverageKind.Unavailable : CoverageKind.Full;
                    foreach (var address in addresses)
                        writer.SetRegion(address, target);
                    return (ulong)writer.Publish().UnavailableCells;
                }
            }
        }

        void Stream()
        {
            StreamCase("two-outside-same-partition", CreateKeys(2, same: true));
            StreamCase("two-outside-distributed", CreateKeys(2, same: false));
            StreamCase("sixteen-outside-distributed", CreateKeys(16, same: false));
            StreamCase("two-interior", [new(0, 1, 0), new(0, 1, -1)], replace: true);

            GridPoint[] CreateKeys(int count, bool same)
            {
                var chosen = new List<GridPoint>();
                var seen = new HashSet<int>();
                for (int x = 4096; chosen.Count < count; x++)
                {
                    var key = new GridPoint(x, 1, 0);
                    int partition = RootPartitioning.Index(key, RootDirectoryMode.Hash256);
                    if (same ? partition == 0 : seen.Add(partition))
                        chosen.Add(key);
                }
                return chosen.ToArray();
            }

            void StreamCase(string name, GridPoint[] roots, bool replace = false)
            {
                var held = new UniformSnapshot?[8];
                int sequence = 0;
                var trace = new UniformResolveTrace();
                for (int i = 0; i < held.Length; i++) Step(i);
                writer.Trace = trace;
                Step(0);
                var inserted = writer.LastBatch;
                Step(1);
                var retired = writer.LastBatch;
                writer.Trace = null;
                var storage = DirectoryMemory(writer.Published, held);
                var expected = replace ? size - roots.Count(initialKey => initial.Root(initialKey).Kind != CoverageKind.Empty) : size;
                MeasureApp(rows, "N04", name, size, cycles, Step, i =>
                    Mix((ulong)((i & 1) == 0 ? expected + roots.Length : expected),
                        (ulong)((i & 1) == 0 ? PointOccupancy.Occupied : PointOccupancy.Empty)),
                    new { InsertOrReplace = WorkRecord(inserted), Retire = WorkRecord(retired), Phases = Phases(trace, 2) }, storage);
                foreach (var root in roots)
                    writer.SetRegion(new(root, default, 0), initial.Root(root).Kind);
                writer.Publish();

                ulong Step(int i)
                {
                    held[sequence++ % held.Length] = writer.Published;
                    bool insert = (i & 1) == 0;
                    foreach (var key in roots)
                        writer.SetRegion(new(key, default, 0), insert ? CoverageKind.Full : CoverageKind.Empty);
                    var view = writer.Publish();
                    return Mix((ulong)view.RootCount, (ulong)view.GetCell(TreeCoordinates.RootMin(roots[0], NativeDepth)));
                }
            }
        }

        void Reads()
        {
            var view = initial;
            var samples = keys.Select(key => TreeCoordinates.RootMin(key, NativeDepth)).ToArray();
            GridPoint miss = new(0, 128, 0);
            Probe("point-repeated", 2048, _ => (ulong)view.GetCell(NativeControl), _ => (ulong)PointOccupancy.Occupied);
            Probe("point-shuffled", 2048, i => (ulong)view.GetCell(samples[(int)(i * 31337L % samples.Length)]),
                _ => (ulong)PointOccupancy.Occupied);
            Probe("point-missing", 2048, _ => (ulong)view.GetCell(miss), _ => (ulong)PointOccupancy.Empty);

            var oracle = IndependentLocal(full: true);
            var any = Hash(oracle.Query(NativeRay, RayQuery.Any));
            var closest = Hash(oracle.Query(NativeRay, RayQuery.Closest));
            Probe("full-ray-any", 512, _ => Hash(view.Query(NativeRay, RayQuery.Any)), _ => any);
            Probe("full-ray-closest", 512, _ => Hash(view.Query(NativeRay, RayQuery.Closest)), _ => closest);
            writer.SetCell(NativeEdit, false);
            writer.SetRegion(lattice.ResolveFinest(new(61, 60, 61), NativeDepth), CoverageKind.Unavailable);
            view = writer.Publish();
            var altered = IndependentLocal(full: false);
            ulong alteredHit = Hash(altered.Query(NativeRay, RayQuery.Closest));
            Probe("heterogeneous-closest", 512, _ => Hash(view.Query(NativeRay, RayQuery.Closest)), _ => alteredHit);
            Probe("regional-local", 256, _ => Count(view, NativeBox, RegionRoots.Adaptive), _ => Mix(510, 1));
            if (size > 1)
            {
                var seam = new GridBounds(new(125, 56, 56), new(131, 64, 64));
                var roots = new RegionReadTrace();
                Count(view, seam, RegionRoots.Adaptive, roots);
                Probe("regional-seam", 256, _ => Count(view, seam, RegionRoots.Adaptive), _ => Mix(384, 0), RegionWork(roots));
            }
            var output = new GridPoint[16];
            Probe("regional-bounded-output", 256, _ =>
            {
                var visitor = new RegionCells(output);
                var stop = view.ReadRegion(NativeBox, ref visitor, default(RegionBox));
                return Mix((ulong)stop.Stop, (ulong)visitor.Written);
            }, _ => Mix((ulong)RegionStop.OutputCapacity, 16));
            var whole = new RegionReadTrace();
            Count(view, view.Bounds, RegionRoots.Adaptive, whole);
            Probe("regional-broad", 32, _ => Count(view, view.Bounds, RegionRoots.Adaptive),
                _ => Mix((ulong)Coverage.Volume(NativeDepth) * (ulong)size - 2, 1), RegionWork(whole));
            var nearestTrace = new DistanceTrace();
            var evidence = view.FindNearestOccupied(NativeEdit, out var nearest, trace: nearestTrace);
            var best = new GridPoint(60, 61, 61);
            Check(nearest.Cell == best && evidence.RelevantUnavailable, "authored exact nearest with unknown tie");
            Probe("nearest-known-unavailable", 32, _ => NearestHash(view), _ => Mix(MixPoint(1, best), 1),
                new { nearestTrace.RootProbes, nearestTrace.ResidentRoots, nearestTrace.RootsEntered, nearestTrace.Branches });

            void Probe(string name, int operations, Func<int, ulong> run, Func<int, ulong> expected, object? work = null) =>
                MeasureApp(rows, "N04", name, size, operations, run, expected, work, memory);
        }

        void Composed()
        {
            var oracle = new[] { IndependentLocal(full: false), IndependentLocal(full: true) };
            ulong[] any = oracle.Select(o => Hash(o.Query(NativeRay, RayQuery.Any))).ToArray();
            ulong[] closest = oracle.Select(o => Hash(o.Query(NativeRay, RayQuery.Closest))).ToArray();
            foreach (string family in new[] { "point", "any", "closest", "count", "nearest" })
            foreach (int queries in family == "point" ? new[] { 0, 1, 16, 128, 512 } : family == "nearest" ? new[] { 1, 16 } : new[] { 16, 128 })
                Composition(family, queries);

            foreach (string policy in new[] { "uncached", "snapshot", "backing" })
                Regional(policy);

            void Composition(string family, int queries)
            {
                MeasureApp(rows, "N04", $"{family}-per-publish-{queries}", size, cycles, i =>
                {
                    var view = Change(i);
                    ulong hash = (ulong)view.RootCount;
                    for (int j = 0; j < queries; j++)
                    {
                        ulong value = family switch
                        {
                            "point" => (ulong)view.GetCell((j & 1) == 0 ? NativeEdit : NativeControl),
                            "any" => Hash(view.Query(NativeRay, RayQuery.Any)),
                            "closest" => Hash(view.Query(NativeRay, RayQuery.Closest)),
                            "nearest" => NearestHash(view),
                            _ => Count(view, NativeBox, RegionRoots.Adaptive)
                        };
                        hash = Mix(hash, value);
                    }
                    return hash;
                }, i =>
                {
                    ulong hash = (ulong)size;
                    for (int j = 0; j < queries; j++)
                        hash = Mix(hash, family switch
                        {
                            "point" => (ulong)((j & 1) == 0 ? Expected(i) : PointOccupancy.Occupied),
                            "any" => any[i & 1],
                            "closest" => closest[i & 1],
                            "nearest" => Mix(MixPoint((ulong)((i & 1) == 0 ? 1 : 0), (i & 1) == 0 ? new(60, 61, 61) : NativeEdit), 0),
                            _ => Mix((ulong)(511 + (i & 1)), 0)
                        });
                    return hash;
                }, new { Queries = queries }, memory);
            }

            void Regional(string policy)
            {
                var reader = new AggregateReader(policy == "snapshot" ? AggregateIdentity.Snapshot : AggregateIdentity.Backing,
                    policy == "uncached" ? 0 : 1024);
                var stable = new CellAddress(keys[1], default, 0);
                var stableCell = TreeCoordinates.RootMin(keys[1], NativeDepth);
                var changed = new CellAddress(default, default, 0);
                var stableExpected = RegionAggregate.Uniform(CoverageKind.Full, NativeDepth, AggregateKind.Moments);
                var full = stableExpected;
                var missing = new RegionAggregate(1, 0, 0, 61, 61, 61);
                var box = TreeCoordinates.Box(stableCell, 8);
                var history = new UniformSnapshot?[8];
                int sequence = 0;
                Operation(0, out _);
                Operation(1, out var diagnostic);
                MeasureApp(rows, "N04", $"regional-processing-{policy}", size, cycles, i => Operation(i, out _), i =>
                {
                    var local = (i & 1) == 0 ? (full - missing) with { MixedTiles = 1 } : full;
                    return Mix(Mix(Mix(CountExpected(i), Mix(512, 0)), AggregateHash(local)), AggregateHash(stableExpected));
                }, new { Cache = reader.Storage, diagnostic.Checks, diagnostic.Hits, diagnostic.Misses, diagnostic.Computations }, memory);

                ulong Operation(int i, out AggregateWork work)
                {
                    history[sequence++ % history.Length] = writer.Published;
                    var view = Change(i);
                    var a = reader.Read(new(view), changed, AggregateKind.Moments, out work);
                    var b = reader.Read(new(view), stable, AggregateKind.Moments, out var other);
                    work.Add(other);
                    return Mix(Mix(Mix(Count(view, NativeBox, RegionRoots.Adaptive), Count(view, box, RegionRoots.Adaptive)),
                        AggregateHash(a)), AggregateHash(b));
                }
            }

            UniformSnapshot Change(int i)
            {
                writer.SetCell(NativeEdit, (i & 1) != 0);
                return writer.Publish();
            }
        }

        object DirectoryMemory(UniformSnapshot view, UniformSnapshot?[]? history = null)
        {
            var storage = new UniformAccounting();
            view.Account(storage);
            var current = storage.AccountedBytes;
            var directory = storage.DirectoryBytes;
            var payload = storage.BackingBytes;
            int[] populations = new int[view.PartitionedRoots?.Partitions ?? 1];
            if (view.PartitionedRoots is { } parts) parts.Populations(populations);
            else populations[0] = view.RootCount;
            var partitionTable = storage.PartitionTableBytes;
            var partitionSummaries = storage.PartitionSummaryBytes;
            var capacity = storage.DictionaryCapacity;
            if (history is not null)
                foreach (var old in history) old?.Account(storage);
            var sorted = populations.Where(count => count > 0).Order().ToArray();
            return new
            {
                StructuralBytes = current, DirectoryBytes = directory, KernelBackingBytes = payload,
                AdditionalHistoryBytes = storage.AccountedBytes - current, AdditionalHistoryDirectoryBytes = storage.DirectoryBytes - directory,
                AdditionalHistoryKernelBytes = storage.BackingBytes - payload, Held = history?.Length ?? 0,
                view.RootCount, PartitionTableBytes = partitionTable, PartitionSummaryBytes = partitionSummaries, Capacity = capacity,
                ActivePartitions = sorted.Length, MinPartition = sorted[0], MedianPartition = sorted[sorted.Length / 2], MaxPartition = sorted[^1],
                PartitionOccupants = populations, SetupNs = setupNs, SetupAllocatedBytes = setupAllocated,
                view.OccupiedCells, view.UnavailableCells, view.RepresentedCells
            };
        }
    }

    private static PointOccupancy Expected(int i) => (i & 1) == 0 ? PointOccupancy.Empty : PointOccupancy.Occupied;
    private static ulong CountExpected(int i) => Mix((ulong)(511 + (i & 1)), 0);

    private static ulong Count(UniformSnapshot view, GridBounds box, RegionRoots roots, RegionReadTrace? trace = null)
    {
        var counter = new RegionCount();
        var result = view.ReadRegion(box, ref counter, default(RegionBox), roots: roots, trace: trace);
        Check(result.Stop == RegionStop.Complete, "regional count complete");
        return Mix((ulong)counter.Cells, result.HasUnavailable ? 1UL : 0);
    }

    private static ulong AggregateHash(RegionAggregate aggregate) =>
        Mix(Mix(Mix(Mix((ulong)aggregate.Occupied, (ulong)aggregate.Unavailable), (ulong)aggregate.X), (ulong)aggregate.Y), (ulong)aggregate.Z);

    private static LabReference IndependentLocal(bool full)
    {
        var patches = new List<VoxelPatch> { new(new(60, 60, 60), 2), new(new(64, 60, 60), 2) };
        if (!full)
            patches.Add(new(NativeEdit, 0, PointOccupancy.Empty));
        return Oracle([.. patches]);
    }

    private static ulong NearestHash(UniformSnapshot view)
    {
        var proof = view.FindNearestOccupied(NativeEdit, out var match);
        Check(proof.Stop == DistanceStop.Complete && match.Cell is not null, "nearest completeness");
        return Mix(MixPoint((ulong)match.Cutoff, match.Cell!.Value), proof.RelevantUnavailable ? 1UL : 0);
    }

    private static object RegionWork(RegionReadTrace trace) =>
        new { trace.ScannedResidents, trace.DirectoryProbes, trace.ResidentRoots, trace.RootsEntered, trace.Branches, trace.Terminals };

    private static object WorkRecord(UniformBatchWork work) => new
    {
        work.Authored, work.ReusedChildren, work.DirtyBranches, work.DirtyTerminals, work.Summaries, work.RootsChanged,
        work.PeakScratchBytes, work.RetainedScratchBytes, work.Writes.RootsInserted, work.Writes.RootsRetired, work.Writes.DirectoryEntriesCopied,
        work.Writes.Directory, work.Writes.BranchesWritten, work.Writes.TerminalsWritten, work.Writes.CompactPayloadBytes
    };

    private static object Phases(UniformResolveTrace trace, int operations) => new
    {
        ResolveNs = ToNs(trace.ResolveTicks) / operations, CopyNs = ToNs(trace.DirectoryCopyTicks) / operations,
        ReplaceNs = ToNs(trace.RootReplaceTicks) / operations, ReductionNs = ToNs(trace.SnapshotReductionTicks) / operations,
        DirectoryInclusiveNs = ToNs(trace.DirectoryTicks) / operations, Inspected = trace.DirectoryRootsInspected / operations
    };
}
