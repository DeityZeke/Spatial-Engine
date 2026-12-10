using System.Diagnostics;
using System.Numerics;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private readonly record struct CoverageEdit(GridPoint Cell, int Depth, CoverageKind Kind);

    private sealed class UniformWorld(DomainLattice lattice, UniformLayout? layout)
    {
        private readonly UniformBrickGrid? _native = layout.HasValue ? new UniformBrickGrid(lattice, layout.Value) : null;
        private readonly HierarchicalBrickGrid? _explicit = layout.HasValue ? null : new HierarchicalBrickGrid(lattice, TreeLayout.Octree, incremental: true);
        public UniformView Published => new(_native?.Published, _explicit?.Published);
        public UniformView Publish() => new(_native?.Publish(), _explicit?.Publish());

        public void Brick(GridPoint brick, SpatialBlock64 block)
        {
            if (_native is not null)
                _native.SetBrick(brick, block);
            else
                _explicit!.SetBrick(brick, block);
        }

        public void Apply(ReadOnlySpan<CoverageEdit> edits)
        {
            foreach (var edit in edits)
            {
                var address = lattice.ResolveFinest(edit.Cell, edit.Depth);
                if (_native is not null)
                {
                    _native.SetRegion(address, edit.Kind);
                    continue;
                }
                var bounds = lattice.GetFinestBounds(address);
                int shift = lattice.MaxDepth - edit.Depth;
                long stride = shift >= 2 ? 4 : 1;
                for (long z = bounds.Min.Z; z < bounds.Max.Z; z += stride)
                for (long y = bounds.Min.Y; y < bounds.Max.Y; y += stride)
                for (long x = bounds.Min.X; x < bounds.Max.X; x += stride)
                {
                    var cell = new GridPoint(x, y, z);
                    if (shift < 2)
                        _explicit!.SetCell(cell, edit.Kind == CoverageKind.Full);
                    else if (edit.Kind == CoverageKind.Unavailable)
                        _explicit!.SetNonresident(BrickCoordinates.OfCell(cell));
                    else
                        _explicit!.SetBrick(BrickCoordinates.OfCell(cell), new SpatialBlock64(edit.Kind == CoverageKind.Full ? ulong.MaxValue : 0));
                }
            }
        }
    }

    private readonly record struct UniformView(UniformSnapshot? Native, TreeSnapshot? Explicit)
    {
        public BigInteger Occupied => Native?.OccupiedCells ?? new BigInteger(Explicit!.Memory.OccupiedVoxels);
        public BigInteger Unavailable => Native?.UnavailableCells ?? new BigInteger((long)Explicit!.Memory.NonresidentBricks * 64);
        public int Roots => Native?.RootCount ?? Explicit!.Memory.Roots;
        public PointOccupancy Point(GridPoint cell) => Native?.GetCell(cell) ?? Explicit!.GetCell(cell);
        public RegionResult Classify(CellAddress cell, int? cap = null, int work = int.MaxValue) =>
            Native?.Classify(cell, cap, work) ?? Explicit!.Classify(cell, cap, work);
        public BrickRayResult Query(VoxelRay ray, RayQuery mode, int? cap = null, int work = int.MaxValue, TreeRayTrace? trace = null) =>
            Native?.Query(ray, mode, cap, work, trace) ?? TreeRayTraversal.Query(Explicit!, ray, mode, cap, work, trace);
    }

    private void UniformReads()
    {
        var lattice = new DomainLattice(7, 7, 7, 7);
        foreach (int width in new[] { 8, 16, 32, 64, 128 })
        {
            int level = lattice.MaxDepth - BitOperations.Log2((uint)width);
            CoverageEdit[] solid = [new(default, level, CoverageKind.Full)];
            var snapshot = UniformBuild("solid-build", width, lattice, solid, (long)width * width * width);
            var point = new GridPoint(width - 1, width - 1, width - 1);
            Measure("solid-point", width, 32768, _ => (ulong)snapshot.Point(point));
            var footprint = lattice.ResolveFinest(point, Math.Min(level + 1, lattice.MaxDepth));
            MeasureUniformClassification("solid-classification", width, snapshot, footprint, expected: RegionOccupancy.Full);
            MeasureUniformClassification("solid-capped-classification", width, snapshot, footprint, level, level + 1);
            var span = Ray(-1, .5, .5, width + 2);
            var expected = new BrickRayResult(RayProof.Hit, QueryStop.Complete, new WorldVoxelHit(default, new RayInterval(1, 2)));
            MeasureUniformRay("solid-closest", width, snapshot, span, RayQuery.Closest, expected);
            MeasureUniformRay("solid-any", width, snapshot, span, RayQuery.Any, new BrickRayResult(RayProof.Hit, QueryStop.Complete));
            MeasureUniformRay("solid-inside", width, snapshot, Ray(.25, .5, .5, width), RayQuery.Closest,
                new BrickRayResult(RayProof.Hit, QueryStop.Complete, new WorldVoxelHit(default, new RayInterval(0, .75))));
            MeasureUniformRay("solid-miss", width, snapshot, Ray(-1, width, .5, width + 2), RayQuery.Closest, new BrickRayResult(RayProof.Miss, QueryStop.Complete));
            foreach (var (name, cap, limit) in new[] { ("capped-inspection", level, int.MaxValue), ("capped-work", lattice.MaxDepth, level + 1) })
            foreach (var mode in Enum.GetValues<RayQuery>())
                MeasureUniformRay($"solid-{name}-{mode}", width, snapshot, span, mode, cap: cap, budget: limit);
        }

        var empty = UniformBuild("empty-build", 64, lattice, [], 0);
        MeasureUniformRay("empty-miss", 64, empty, Ray(-1, .5, .5, 66), RayQuery.Closest, new BrickRayResult(RayProof.Miss, QueryStop.Complete));

        const int small = 16, level16 = 3;
        foreach (string shape in new[] { "checkerboard", "sparse" })
        {
            var cells = new List<CoverageEdit>();
            for (int z = 0; z < small; z++)
            for (int y = 0; y < small; y++)
            for (int x = 0; x < small; x++)
                if (shape == "checkerboard" ? ((x + y + z) & 1) == 0 : x == small - 1 && (y & 3) == 0 && (z & 3) == 0)
                    cells.Add(new(new GridPoint(x, y, z), 7, CoverageKind.Full));
            var snapshot = UniformBuild(shape + "-build", small, lattice, cells.ToArray(), cells.Count);
            var oracle = new LabReference();
            oracle.Apply(cells.Select(c => new LabEdit(LabEditKind.Occupy, c.Cell)).ToArray());
            foreach (int line in new[] { 0, 1 })
            {
                var ray = Ray(-1, line + .5, .5, 18);
                MeasureUniformRay(shape + (line == 0 ? "-ray" : "-off-line"), small, snapshot, ray, RayQuery.Closest, oracle.Query(ray, RayQuery.Closest));
            }
            var footprint = lattice.ResolveFinest(default, level16);
            MeasureUniformClassification(shape + "-classification", small, snapshot, footprint, expected: RegionOccupancy.Mixed);
            Measure(shape + "-point", small, 32768, i => (ulong)snapshot.Point(new GridPoint(i & 15, (i >> 4) & 15, (i >> 8) & 15)));
        }

        ulong checkers = 0;
        for (int z = 0; z < 4; z++)
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
            if (((x + y + z) & 1) == 0)
                checkers |= 1UL << SpatialBlock64.Index(x, y, z);
        UniformBuild("checkerboard-brick-build", small, lattice, world =>
        {
            for (int z = 0; z < small / 4; z++)
            for (int y = 0; y < small / 4; y++)
            for (int x = 0; x < small / 4; x++)
                world.Brick(new GridPoint(x, y, z), new SpatialBlock64(checkers));
        }, small * small * small / 2);

        var adjacent = UniformBuild("adjacent-build", small, lattice,
            [new(new(-16, 0, 0), level16, CoverageKind.Full), new(default, level16, CoverageKind.Full)], 2 * small * small * small);
        MeasureUniformRay("adjacent-seam", small, adjacent, new VoxelRay(new(0, .5, .5), new(-1, 0, 0), 3), RayQuery.Closest,
            new BrickRayResult(RayProof.Hit, QueryStop.Complete, new WorldVoxelHit(new(-1, 0, 0), new RayInterval(0, 1))));
        var unavailable = UniformBuild("unavailable-build", small, lattice,
            [new(new(-16, 0, 0), level16, CoverageKind.Unavailable), new(default, level16, CoverageKind.Full)], small * small * small);
        MeasureUniformRay("unavailable-then-hit", small, unavailable, Ray(-17, .5, .5, 34), RayQuery.Closest,
            new BrickRayResult(RayProof.Unresolved, QueryStop.Nonresident, new WorldVoxelHit(default, new RayInterval(17, 18))));
    }

    private void UniformExtreme()
    {
        if (!uniform.HasValue)
            throw new InvalidOperationException("Extreme volumes require a native representation.");
        foreach (int depth in new[] { 10, 20, 30 })
        {
            var lattice = new DomainLattice(depth, depth, depth, depth);
            long width = 1L << depth;
            var volume = BigInteger.One << (3 * depth);
            var snapshot = UniformBuild("large-build", depth, lattice, [new(default, 0, CoverageKind.Full)], volume);
            var hit = new GridPoint(width - 1, 1, 0);
            var ray = new VoxelRay(new(width + 1, 1.5, .5), new(-1, 0, 0), 8);
            MeasureUniformRay("large-closest", depth, snapshot, ray, RayQuery.Closest,
                new BrickRayResult(RayProof.Hit, QueryStop.Complete, new WorldVoxelHit(hit, new RayInterval(1, 2))));
            Measure("large-point", depth, 16384, _ => (ulong)snapshot.Point(hit));
            var carve = new[] { new CoverageEdit(hit, depth, CoverageKind.Empty) };
            UniformEditCase("large-single-carve", depth, lattice, [new(default, 0, CoverageKind.Full)], carve,
                [ray, Ray(-2, 1.5, .5, 8), Ray(.25, .5, .5, 4), Ray(-2, -1, .5, 10)], 0, 8);
        }
    }

    private void UniformEdits()
    {
        const int depth = 6, width = 1 << depth;
        var lattice = new DomainLattice(depth, depth, depth, depth);
        CoverageEdit[] initial = [new(default, 0, CoverageKind.Full)];
        var rays = new[] { Ray(-1, .5, .5, width + 2), Ray(-1, 3.5, .5, width + 2),
            Ray(31.25, .5, .5, 8), new VoxelRay(new(-1, .5, .5), new(1, .125, 0), width + 2) };
        foreach (int batch in new[] { 1, 16, 128 })
        foreach (bool scattered in new[] { false, true })
        {
            var edits = Enumerable.Range(0, batch).Select(i => new CoverageEdit(scattered
                ? new GridPoint((i * 19) & 63, (i * 37) & 63, ((i >> 6) * 31 + i * 17) & 63)
                : new GridPoint(i & 63, (i >> 6) & 3, 0), depth, CoverageKind.Empty)).ToArray();
            UniformEditCase(scattered ? "scattered-excavation" : "local-excavation", batch, lattice, initial, edits, rays, 0, 8);
        }
        var tunnel = Enumerable.Range(0, width).Select(x => new CoverageEdit(new GridPoint(x, 0, 0), depth, CoverageKind.Empty)).ToArray();
        UniformEditCase("thin-tunnel", width, lattice, initial, tunnel, rays, 0, 8);
        foreach (int history in new[] { 0, 2, 8 })
            UniformEditCase("thin-tunnel-retained", history, lattice, initial, tunnel, rays, 0, history);
        foreach (int queries in new[] { 1, 16, 128 })
            UniformEditCase("tunnel-mixed", queries, lattice, initial, tunnel, rays, queries, 0);
        CoverageEdit[] cavity = [new(new(24, 0, 0), 3, CoverageKind.Empty)];
        UniformEditCase("aligned-cavity", 8, lattice, initial, cavity, rays, 0, 8);
        foreach (int queries in new[] { 1, 16, 128 })
            UniformEditCase("cavity-mixed", queries, lattice, initial, cavity, rays, queries, 0);
        UniformEditCase("availability-override", 8, lattice, initial, [new(new(0, 0, 0), 3, CoverageKind.Unavailable)], rays, 0, 8);
        UniformEditCase("root-retirement", width, lattice, initial, [new(default, 0, CoverageKind.Empty)], rays, 0, 8);
    }

    private UniformView UniformBuild(string label, int axis, DomainLattice lattice, CoverageEdit[] edits, BigInteger occupied) =>
        UniformBuild(label, axis, lattice, world => world.Apply(edits), occupied);

    private UniformView UniformBuild(string label, int axis, DomainLattice lattice, Action<UniformWorld> apply, BigInteger occupied)
    {
        var ns = new double[Samples];
        var bytes = new double[Samples];
        var stageNs = new double[Samples];
        var publishNs = new double[Samples];
        double firstNs = 0;
        for (int sample = -Warmups; sample < Samples; sample++)
        {
            long startBytes = GC.GetAllocatedBytesForCurrentThread();
            long begin = Stopwatch.GetTimestamp();
            var world = new UniformWorld(lattice, uniform);
            apply(world);
            long visible = Stopwatch.GetTimestamp();
            var snapshot = world.Publish();
            long end = Stopwatch.GetTimestamp();
            long traffic = GC.GetAllocatedBytesForCurrentThread() - startBytes;
            Check(snapshot.Occupied == occupied, label);
            if (sample == -Warmups)
                firstNs = ToNs(end - begin);
            if (sample >= 0)
            {
                ns[sample] = ToNs(end - begin);
                bytes[sample] = traffic;
                stageNs[sample] = ToNs(visible - begin);
                publishNs[sample] = ToNs(end - visible);
            }
        }
        long baseline = GC.GetTotalMemory(true);
        var retained = new UniformWorld(lattice, uniform);
        apply(retained);
        var view = retained.Publish();
        long live = GC.GetTotalMemory(true) - baseline;
        var memory = CoverageMemory(view, lattice, live);
        _results.Add(new Result(label, axis, 1, Hex(Fold(occupied)), ns, bytes,
            new { StageNs = stageNs, PublishNs = publishNs, FirstNs = firstNs }, memory));
        return view;
    }

    private void MeasureUniformRay(string label, int axis, UniformView snapshot, VoxelRay ray, RayQuery mode,
        BrickRayResult? expected = null, int? cap = null, int budget = int.MaxValue)
    {
        var result = snapshot.Query(ray, mode, cap, budget);
        if (expected.HasValue)
            CheckRay(expected.Value, result, mode, label);
        var trace = new TreeRayTrace(0, 0, expandUniformAny: false);
        Check(snapshot.Query(ray, mode, cap, budget, trace) == result, label + " trace");
        Measure(label, axis, 8192, _ => Hash(snapshot.Query(ray, mode, cap, budget)), new { Result = result,
            trace.RootTests, trace.NodeVisits, trace.ChildTests, trace.ClipTests, trace.TerminalLoads, trace.LocalSteps });
    }

    private void MeasureUniformClassification(string label, int axis, UniformView snapshot, CellAddress address, int? cap = null,
        int budget = int.MaxValue, RegionOccupancy? expected = null)
    {
        var result = snapshot.Classify(address, cap, budget);
        if (expected.HasValue)
            Check(result.Occupancy == expected && result.Stop == QueryStop.Complete, label);
        Measure(label, axis, 4096, _ =>
        {
            var measured = snapshot.Classify(address, cap, budget);
            return Mix((ulong)measured.Occupancy, (ulong)measured.Stop);
        }, new { Proof = result.Occupancy, result.Stop });
    }

    private void UniformEditCase(string label, int axis, DomainLattice lattice, CoverageEdit[] initial, CoverageEdit[] edits, VoxelRay[] rays,
        int queries, int retain)
    {
        const int publications = 16;
        var world = new UniformWorld(lattice, uniform);
        world.Apply(initial);
        world.Publish();
        var refill = edits.Select(e => e with { Kind = CoverageKind.Full }).ToArray();
        var ns = new double[Samples];
        var bytes = new double[Samples];
        var phase = new PhaseSamples(new double[Samples], new double[Samples], new double[Samples],
            new double[Samples], new double[Samples], new double[Samples], new double[Samples], new double[Samples]);
        var removal = new double[Samples];
        var restoration = new double[Samples];
        var ring = new UniformView[retain];
        ulong checksum = 0;
        for (int sample = -Warmups; sample < Samples; sample++)
        {
            Array.Clear(ring);
            long stage = 0, publish = 0, query = 0, remove = 0, stageBytes = 0, publishBytes = 0, queryBytes = 0;
            long alloc = GC.GetAllocatedBytesForCurrentThread();
            long begin = Stopwatch.GetTimestamp();
            ulong hash = 14695981039346656037UL;
            for (int i = 0; i < publications; i++)
            {
                if (retain != 0)
                    ring[i % retain] = world.Published;
                bool fill = (i & 1) == 1;
                long start = Stopwatch.GetTimestamp();
                long a0 = GC.GetAllocatedBytesForCurrentThread();
                world.Apply(fill ? refill : edits);
                long staged = Stopwatch.GetTimestamp();
                long a1 = GC.GetAllocatedBytesForCurrentThread();
                var snapshot = world.Publish();
                long visible = Stopwatch.GetTimestamp();
                long a2 = GC.GetAllocatedBytesForCurrentThread();
                for (int q = 0; q < queries; q++)
                    hash = Mix(hash, Hash(snapshot.Query(rays[(i * queries + q) & 3], RayQuery.Closest)));
                long end = Stopwatch.GetTimestamp();
                long a3 = GC.GetAllocatedBytesForCurrentThread();
                stage += staged - start;
                publish += visible - staged;
                query += end - visible;
                stageBytes += a1 - a0;
                publishBytes += a2 - a1;
                queryBytes += a3 - a2;
                if (!fill)
                    remove += visible - start;
            }
            long elapsed = Stopwatch.GetTimestamp() - begin;
            long allocated = GC.GetAllocatedBytesForCurrentThread() - alloc;
            GC.KeepAlive(ring);
            if (sample == -Warmups)
                checksum = hash;
            Check(checksum == hash, label + " stable timing checksum");
            if (sample < 0)
                continue;
            ns[sample] = ToNs(elapsed) / publications;
            bytes[sample] = (double)allocated / publications;
            phase.StageNs[sample] = ToNs(stage) / publications;
            phase.PublishNs[sample] = ToNs(publish) / publications;
            phase.EditToVisibleNs[sample] = ToNs(stage + publish) / publications;
            phase.QueryNsPerRay[sample] = queries == 0 ? 0 : ToNs(query) / (publications * queries);
            phase.QueryNs[sample] = ToNs(query) / publications;
            phase.StageBytes[sample] = (double)stageBytes / publications;
            phase.PublishBytes[sample] = (double)publishBytes / publications;
            phase.QueryBytes[sample] = (double)queryBytes / publications;
            removal[sample] = ToNs(remove) / (publications / 2);
            restoration[sample] = ToNs(stage + publish - remove) / (publications / 2);
        }

        Array.Clear(ring);
        long baseline = GC.GetTotalMemory(true), peak = 0, stagingPeak = 0;
        UniformView firstCarve = default;
        UniformEditWork carveWork = default, refillWork = default;
        ulong parity = 0;
        for (int i = 0; i < 2 * (retain + 1); i++)
        {
            if (retain > 0)
                ring[i % retain] = world.Published;
            world.Apply((i & 1) == 0 ? edits : refill);
            stagingPeak = Math.Max(stagingPeak, GC.GetTotalMemory(false) - baseline);
            var snapshot = world.Publish();
            peak = Math.Max(peak, GC.GetTotalMemory(false) - baseline);
            if (i == 0)
            {
                firstCarve = snapshot;
                carveWork = snapshot.Native?.Publication ?? default;
            }
            if (i == 1)
                refillWork = snapshot.Native?.Publication ?? default;
            parity = Mix(parity, Fold(snapshot.Occupied));
            parity = Mix(parity, Fold(snapshot.Unavailable));
            foreach (var ray in rays)
                parity = Mix(parity, Hash(snapshot.Query(ray, RayQuery.Closest)));
        }

        long live = GC.GetTotalMemory(true) - baseline;
        object carvedMemory = CoverageMemory(firstCarve, lattice, live);
        var (current, history) = CoverageHistory(world.Published, ring);
        long held = GC.GetTotalMemory(true);
        Array.Clear(ring);
        firstCarve = default;
        long reclaimed = held - GC.GetTotalMemory(true);
        _results.Add(new Result(label, axis, publications, Hex(Mix(checksum, parity)), ns, bytes,
            new { Retained = retain, Queries = queries, Edits = edits.Length, Phases = phase, RemovalNs = removal, RestorationNs = restoration,
                Carve = Work(carveWork), Refill = Work(refillWork), HistoricalBytes = history, CurrentBytes = current, StagingPeakBytes = stagingPeak,
                PostPublishPeakBytes = peak, ReclaimedBytes = reclaimed }, carvedMemory));
    }

    private static object Work(UniformEditWork work) => new { work.BranchesWritten, work.SlotsWritten, work.TerminalsWritten,
        work.Splits, work.Collapses, work.RedundantOverridesRemoved, work.DirectoryEntriesCopied };

    private static (long Current, long History) CoverageHistory(UniformView view, UniformView[] versions)
    {
        if (view.Native is { } native)
        {
            var account = new UniformAccounting();
            native.Account(account);
            long live = account.AccountedBytes;
            foreach (var v in versions)
                v.Native?.Account(account);
            return (live, account.AccountedBytes - live);
        }
        var explicitAccount = new SnapshotAccounting();
        view.Explicit!.Account(explicitAccount);
        long current = explicitAccount.ReservedBytes + explicitAccount.GroupHeaderEstimateBytes;
        foreach (var v in versions)
            v.Explicit?.Account(explicitAccount);
        return (current, explicitAccount.ReservedBytes + explicitAccount.GroupHeaderEstimateBytes - current);
    }

    private static object CoverageMemory(UniformView view, DomainLattice lattice, long live)
    {
        var native = new UniformAccounting();
        view.Native?.Account(native);
        var present = new SnapshotAccounting();
        view.Explicit?.Account(present);
        BigInteger represented = (BigInteger)Coverage.Volume(lattice.MaxDepth) * view.Roots;
        return new { OccupiedCells = view.Occupied.ToString(), RepresentedCells = represented.ToString(), UnavailableCells = view.Unavailable.ToString(),
            view.Roots, Descriptors = view.Explicit is { } tree ? tree.Memory.Nodes : native.Descriptors,
            Terminals = view.Explicit is { } explicitTree ? explicitTree.Memory.ResidentBricks + explicitTree.Memory.NonresidentBricks : native.Terminals,
            native.UniformSlots, native.NonemptyBases, native.Overrides,
            PhysicalBytes = view.Native is null ? present.ReservedBytes + present.GroupHeaderEstimateBytes : native.AccountedBytes,
            TheoreticalAllRootPayloadBytes = (represented / 8).ToString(), ManagedLiveDeltaBytes = live };
    }

    private static ulong Fold(BigInteger value)
    {
        ulong hash = 0;
        foreach (char digit in value.ToString(System.Globalization.CultureInfo.InvariantCulture))
            hash = Mix(hash, (ulong)digit);
        return hash;
    }
}
