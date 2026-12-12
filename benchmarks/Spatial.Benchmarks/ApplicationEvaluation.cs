using System.Diagnostics;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static void MeasureEvaluation(List<AppMeasurement> rows, string profile, int size, string scene)
    {
        switch (scene)
        {
            case "selectivity": MeasureSelectivity(rows, profile, size); return;
            case "payload-capacity": MeasurePayloadCapacity(rows, profile, size); return;
            case "occupancy-ownership": MeasureOccupancyOwnership(rows, profile, size); return;
            case "regional-ownership": MeasureRegionalOwnership(rows, profile, size); return;
            case "native-sparse": case "native-full": MeasureNativeDiscovery(rows, profile, size, scene == "native-full"); return;
            default: throw new ArgumentException("Unknown H5 evaluation scene.", nameof(scene));
        }
    }

    private static void MeasureSelectivity(List<AppMeasurement> rows, string profile, int size)
    {
        var items = ItemWorkload.Scene(size, "objects");
        var index = ItemIndex(profile, items);
        long start = Stopwatch.GetTimestamp();
        BuildIndex(index, size);
        double setup = ToNs(Stopwatch.GetTimestamp() - start);
        var lab = new ItemWorkload(items, index);
        var byPosition = items.GroupBy(item => item.Center);
        var unique = byPosition.First(group => group.Count() == 1).Key;
        var memory = new { StructuralBytes = index.BackingBytes(), ExactPayloadBytes = 24 + items.Length * 32L, SetupNs = setup };
        var boxes = new (string Name, GridBounds Bounds)[]
        {
            ("absent", WorkloadGeometry.Around(new(3800, 3800, 3800), 32)),
            ("one", WorkloadGeometry.Around(unique, 0)),
            ("small", WorkloadGeometry.Around(default, 96)),
            ("medium", WorkloadGeometry.Around(default, 512)),
            ("large", WorkloadGeometry.Around(default, 1024)),
            ("all", WorkloadGeometry.Around(default, 4096))
        };
        foreach (var (name, box) in boxes)
        {
            int[] expected = Enumerable.Range(0, size).Where(id => WorkloadGeometry.Contains(box, items[id].Center)).ToArray();
            lab.Range(box, points: true);
            Check(lab.Results.SequenceEqual(expected), "H5 selectivity oracle");
            ulong proof = HashItems(expected);
            var counters = lab.Work;
            MeasureApp(rows, "E05", $"box-{name}", size, expected.Length >= 20_000 ? 8 : 32, _ =>
            {
                lab.Range(box, points: true);
                return HashItems(lab.Results);
            }, _ => proof, new { Results = expected.Length, counters.Regions, counters.Candidates, counters.PayloadReads }, memory);
        }
    }

    private static void MeasurePayloadCapacity(List<AppMeasurement> rows, string profile, int size)
    {
        int pageSize = profile switch { "cow32" => 32, "cow128" => 128, _ => throw new ArgumentException("Unknown payload profile.") };
        var writer = new CoherentObjectWriter(size, pageSize);
        var item = new WorkloadItem(new(-8, 0, 0), 0);
        var same = item with { Center = new(-7, 0, 0) };
        var first = writer.Create(0, item);
        writer.Create(size - 1, new(new(-6, 0, 0), 0));
        writer.Publish();
        var scratch = new ObjectQueryScratch();
        var ids = new List<int>();
        var prepared = new PreparedObjectBin(AssociationQueries.Bin(item.Center));
        long tableBytes = ((size - 1L) / pageSize + 1) * IntPtr.Size;
        foreach (int depth in new[] { 0, 8, 32 })
        {
            var held = new CoherentObjectView?[depth];
            int sequence = 0;
            for (int i = 0; i < Math.Max(depth, 2); i++)
                Move(i);
            var work = writer.LastWork;
            Check(work.PayloadCopiedBytes > tableBytes && work.PayloadPages == 1 && work.Terminals == 0,
                "same-bin H5 capacity copy");
            var account = new ObjectBackingAccount();
            writer.Acquire().Account(account);
            long current = account.Total;
            foreach (var previous in held)
                previous?.Account(account);
            MeasureApp(rows, "E05", $"payload-local-history-{depth}", size, 32, Move,
                i => MixPoint(2, (i & 1) == 0 ? same.Center : item.Center),
                new { Capacity = size, PageSize = pageSize, TableReferenceBytes = tableBytes, work.PayloadCopiedBytes,
                    ChangedPageBytes = work.PayloadCopiedBytes - tableBytes, work.PayloadPages, work.Terminals, work.PresenceWrites },
                new { StructuralBytes = current, AdditionalHistoryBytes = account.Total - current, Held = depth });

            ulong Move(int i)
            {
                var previous = writer.Acquire();
                if (held.Length > 0) held[sequence++ % held.Length] = previous;
                writer.Move(first, (i & 1) == 0 ? same : item);
                var view = writer.Publish();
                Check(ReferenceEquals(previous.Associations, view.Associations) && view.TryGet(first, out _), "same membership identity");
                view.TryGet(first, out var next);
                return MixPoint((ulong)view.Count, next.Center);
            }
        }

        if (size == 10_000)
            foreach (int repeat in new[] { 1, 16, 128 })
            {
                foreach (string mode in new[] { "prepared", "range", "direct" })
                    MeasureApp(rows, "E05", $"bulk-{mode}-{repeat}", size, 32, i => Cycle(i, mode, repeat), i =>
                    {
                        ulong hash = 0;
                        var firstPoint = (i & 1) == 0 ? same.Center : item.Center;
                        for (int j = 0; j < repeat; j++)
                            hash = Mix(MixPoint(hash, firstPoint), unchecked((ulong)-6));
                        return hash;
                    }, new { Repetitions = repeat, PreparedBackingBytes = prepared.BackingBytes, MatchedRecords = 2 });
            }

        ulong Cycle(int i, string mode, int repeat)
        {
            writer.Move(first, (i & 1) == 0 ? same : item);
            var view = writer.Publish();
            var bin = AssociationQueries.Bin(item.Center);
            if (mode == "prepared") prepared.Refresh(view);
            ulong hash = 0;
            for (int j = 0; j < repeat; j++)
            {
                // Keep the matched repeated consumer work in the timed loop for all three modes.
                if (mode == "prepared")
                {
                    hash = MixPoint(hash, prepared.Positions[0]);
                    hash = Mix(hash, unchecked((ulong)prepared.Positions[1].X));
                }
                else if (mode == "direct")
                {
                    var members = view.Members(bin);
                    hash = MixPoint(hash, view.Payload.Entry(members[0]).Item.Center);
                    hash = Mix(hash, unchecked((ulong)view.Payload.Entry(members[1]).Item.Center.X));
                }
                else
                {
                    ids.Clear();
                    ItemQueryWork search = default;
                    view.Range(TreeCoordinates.Box(item.Center, 8), ids, scratch, ref search, points: true);
                    hash = MixPoint(hash, view.Payload.Entry(ids[0]).Item.Center);
                    hash = Mix(hash, unchecked((ulong)view.Payload.Entry(ids[1]).Item.Center.X));
                }
            }
            return hash;
        }
    }

    private static void MeasureOccupancyOwnership(List<AppMeasurement> rows, string profile, int size)
    {
        var lattice = new DomainLattice(NativeDepth, NativeDepth, NativeDepth, NativeDepth);
        var writer = new VoxelWorkloadWorld(profile, lattice);
        var root = new GridPoint(-16384, 0, 0);
        var cell = new GridPoint(61, 61, 61);
        VoxelPatch[] initial = [.. VoxelWorkload.Sparse(size), new(new(60, 60, 60), 2), new(new(64, 60, 60), 2)];
        VoxelPatch[][] edits = [[new(cell, 0, PointOccupancy.Empty), new(root, 2)], [new(cell, 0), new(root, 2, PointOccupancy.Empty)]];
        writer.Apply(initial);
        writer.Publish();

        var oracle = Oracle([new(new(60, 60, 60), 2), new(new(64, 60, 60), 2)]);
        ulong[] expected = new ulong[2];
        for (int i = 0; i < 2; i++)
        {
            VoxelWorkload.ApplyOracle(oracle, edits[i]);
            expected[i] = HashState(oracle.GetCell, oracle.Query);
        }
        foreach (int held in writer.Historical ? new[] { 0, 2, 8, 32 } : [0])
        foreach (bool read in new[] { false, true })
        {
            if (held > 0 && !read) continue;
            var old = new VoxelWorkloadView[held];
            int sequence = 0;
            int warmup = Math.Max(2, held);
            for (int i = 0; i < warmup; i++) Step(i);
            var memory = writer.Account(old);
            var current = writer.Current;
            var work = new { Reference = profile, Held = held, Query = read, CurrentRevision = current.Revision,
                CopiedEntries = current.Persistent?.CopiedEntries ?? current.Native?.Publication.DirectoryEntriesCopied
                    ?? current.Explicit.Tree?.Publication.Directory.EntriesCopied,
                TouchedPartitions = current.Persistent?.TouchedPartitions ?? current.Native?.Publication.Directory.PartitionsChanged
                    ?? current.Explicit.Tree?.Publication.Directory.PartitionsChanged };
            MeasureApp(rows, "E05", read ? $"occupancy-query-history-{held}" : "occupancy-mutation-only", size, 32,
                Step, i => read ? expected[i & 1] : 0, work,
                new { StructuralBytes = memory.Backing, AdditionalHistoryBytes = memory.History, memory.Roots, Held = held });

            ulong Step(int i)
            {
                if (held > 0)
                    old[sequence++ % held] = writer.Current;
                writer.Apply(edits[i & 1]);
                writer.Publish();
                if (!read) return 0;
                var view = writer.Current;
                int historical = held == 0 ? -1 : (sequence - 1) % held;
                if (historical >= 0)
                    Check(old[historical].GetCell(cell) == ((i & 1) == 0 ? PointOccupancy.Occupied : PointOccupancy.Empty), "retained point");
                return HashState(view.GetCell, view.Query);
            }
        }

        ulong HashState(Func<GridPoint, PointOccupancy> read, Func<VoxelRay, RayQuery, BrickRayResult> ray) =>
            Mix(Mix((ulong)read(cell), (ulong)read(root)), Hash(ray(NativeRay, RayQuery.Closest)));
    }

    private static void MeasureRegionalOwnership(List<AppMeasurement> rows, string profile, int size)
    {
        var lattice = new DomainLattice(NativeDepth, NativeDepth, NativeDepth, NativeDepth);
        var writer = new VoxelWorkloadWorld(profile, lattice);
        var origin = new GridPoint(60, 60, 60);
        var local = TreeCoordinates.Box(origin, 4);
        var stable = TreeCoordinates.Box(default, 4);
        writer.Apply(VoxelWorkload.Sparse(size));
        writer.Apply([new(origin, 2)]);
        writer.Publish();
        var reader = new AggregateReader(AggregateIdentity.Backing, 1024);
        var history = new VoxelWorkloadView[8];
        int sequence = 0;
        for (int i = 0; i < history.Length; i++) Run(i);
        var backing = writer.Account(history);
        ulong stableProof = AggregateHash(new RegionAggregate(1, 0, 0, 0, 0, 0));
        var full = RegionAggregate.Uniform(CoverageKind.Full, 2, AggregateKind.Moments);
        var carved = full - new RegionAggregate(1, 0, 0, 1, 1, 1);
        MeasureApp(rows, "E05", "regional-count-moments-history-8", size, 32, Run, i =>
        {
            var state = (i & 1) == 0 ? carved : full;
            return Mix(Mix((ulong)state.Occupied, stableProof), AggregateHash(state));
        }, new { Held = history.Length, reader.Storage }, new { StructuralBytes = backing.Backing, AdditionalHistoryBytes = backing.History });

        ulong Run(int i)
        {
            history[sequence++ % history.Length] = writer.Current;
            writer.Apply([new(NativeEdit, 0, Expected(i))]);
            writer.Publish();
            var current = writer.Current;
            var count = new RegionCount();
            Check(current.ReadRegion(local, ref count).IsExact, "H5 regional ownership count");
            var before = history[(sequence - 1) % history.Length];
            Check(before.GetCell(NativeEdit) != Expected(i), "H5 regional old state");
            return Mix(Mix((ulong)count.Cells, AggregateHash(Moments(current, stable))), AggregateHash(Moments(current, local)));
        }

        RegionAggregate Moments(VoxelWorkloadView view, GridBounds box)
        {
            if (view.Native is { } native)
                return reader.Read(new(native), lattice.ResolveFinest(box.Min, NativeDepth - 2), AggregateKind.Moments, out _);
            var visitor = new WorkloadMoments();
            Check(view.ReadRegion(box, ref visitor).IsExact, "H5 explicit regional moments");
            var value = visitor.Value;
            return new((UInt128)value.Count, 0, 0, (UInt128)(value.Moments.X - value.Count * box.Min.X),
                (UInt128)(value.Moments.Y - value.Count * box.Min.Y), (UInt128)(value.Moments.Z - value.Count * box.Min.Z));
        }
    }

    private static void MeasureNativeDiscovery(List<AppMeasurement> rows, string profile, int size, bool full)
    {
        var lattice = new DomainLattice(NativeDepth, NativeDepth, NativeDepth, NativeDepth);
        var writer = NativeWriter(profile, lattice);
        for (int i = 0; i < size; i++)
        {
            var origin = new GridPoint(i * 128L, 0, 0);
            if (full || i == 0)
                writer.SetRegion(lattice.ResolveFinest(origin, 0), CoverageKind.Full);
            else
                writer.SetCell(origin, true);
        }
        writer.SetCell(NativeEdit, false);
        writer.SetRegion(lattice.ResolveFinest(new(61, 60, 61), NativeDepth), CoverageKind.Unavailable);
        var view = writer.Publish();
        var memory = new UniformAccounting();
        view.Account(memory);
        var backing = new { StructuralBytes = memory.AccountedBytes, memory.DirectoryBytes, memory.DictionaryCapacity,
            memory.BranchSummaryBytes, memory.BackingBytes, memory.Branches, memory.Terminals, memory.PackedWordBytes,
            memory.RootDescriptors, memory.PartitionTableBytes, memory.PartitionSummaryBytes, Occupied = view.OccupiedCells.ToString() };
        var trace = new DistanceTrace();
        var proof = view.FindNearestOccupied(NativeEdit, out var neighbor, trace: trace);
        Check(neighbor.Cell == new GridPoint(60, 61, 61) && proof.RelevantUnavailable, "native root seed proof");
        MeasureApp(rows, "E05", "nearest-complete", size, 32, _ => NearestHash(view),
            _ => Mix(MixPoint(1, new(60, 61, 61)), 1), new { trace.RootProbes, trace.ResidentRoots, trace.Branches, trace.Terminals, trace.ChildBounds }, backing);
        // Match the seed's known cutoff. Isolate the exact lower-bound screen over resident keys.
        var metric = new LatticeDistance(NativeEdit, 0, view.Bounds);
        MeasureApp(rows, "E05", "resident-root-bound-screen", size, 32, _ =>
        {
            int examined = 0, eligible = 0;
            foreach (var (key, _) in view.RootEntries())
            {
                if (key == default) continue;
                examined++;
                if (metric.Lower(TreeCoordinates.RootMin(key, NativeDepth), NativeDepth) <= 1) eligible++;
            }
            return Mix((ulong)examined, (ulong)eligible);
        }, _ => Mix((ulong)(size - 1), 0), new { Examined = size - 1, Eligible = 0 }, backing);
        var box = TreeCoordinates.Box(new(60, 60, 60), 4);
        var output = new GridPoint[64];
        MeasureApp(rows, "E05", "native-count-62-cells", size, 256, _ => Count(view, box, RegionRoots.Adaptive), _ => Mix(62, 1), memory: backing);
        MeasureApp(rows, "E05", "native-materialize-62-cells", size, 256, _ =>
        {
            var visitor = new RegionCells(output);
            var evidence = view.ReadRegion(box, ref visitor, default(RegionBox));
            Check(evidence.Stop == RegionStop.Complete, "materialization completes");
            return Mix((ulong)visitor.Written, evidence.HasUnavailable ? 1UL : 0);
        }, _ => Mix(62, 1), memory: backing);
    }
}
