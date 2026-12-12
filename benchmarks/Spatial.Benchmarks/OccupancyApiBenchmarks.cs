using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private delegate OccupiedCells CopyOperation(Span<GridPoint> output);

    private static void MeasureOccupancyApi(List<AppMeasurement> rows, string profile, int size, string scene)
    {
        var parts = profile.Split('-');
        var selection = Enum.Parse<OccupancyProfile>(parts[0], ignoreCase: true);
        if (scene == "integrated")
        {
            MeasureOccupancyIntegration(rows, selection, size);
            return;
        }

        bool usePublic = parts[1] == "public";
        if (scene == "analytical")
        {
            var lattice = new DomainLattice(30, 30, 30, 30);
            CellAddress root = lattice.ResolveFinest(default, 0);
            long start = Stopwatch.GetTimestamp(), allocated = GC.GetAllocatedBytesForCurrentThread();
            var world = new OccupancyWorld(lattice, OccupancyProfile.Uniform);
            world.StageRegion(root, OccupancyAuthority.Occupied);
            var view = world.Publish();
            var native = (UniformSnapshot)view.Backing;
            var memory = new { SetupNs = ToNs(Stopwatch.GetTimestamp() - start), SetupAllocation = GC.GetAllocatedBytesForCurrentThread() - allocated,
                ViewBytes = Unsafe.SizeOf<OccupancyView>(), RayResultBytes = Unsafe.SizeOf<OccupancyRayResult>() };
            var ray = Ray(-2.5, .5, .5, 4);
            ulong expected = Hash(new(RayProof.Hit, QueryStop.Complete, new(default, new(2.5, 3.5))));
            Func<ulong> operation = usePublic ? () => Proof(view.Cast(ray, RayQuery.Closest)) : () => Hash(native.Query(ray, RayQuery.Closest));
            MeasureApp(rows, "API", "native-full-closest", 1, 8192, _ => operation(), _ => expected, memory: memory);
            return;
        }

        if (scene != "boundary") throw new ArgumentException("Unknown occupancy API scene.", nameof(scene));
        DomainLattice grid = new(5, 5, 5, 5);
        long setupStart = Stopwatch.GetTimestamp(), setupAllocated = GC.GetAllocatedBytesForCurrentThread();
        // The direct worker uses a matched backing writer without the public facade.
        object writer = (selection, usePublic) switch
        {
            (_, true) => new OccupancyWorld(grid, selection),
            (OccupancyProfile.Lean, _) => new SparseBrickGrid(grid),
            (OccupancyProfile.Compact, _) => new HierarchicalBrickGrid(grid, TreeLayout.Wide64,
                pages: TreePageMode.TwoLevels, directory: RootDirectoryMode.Hash256),
            _ => new BatchedUniformBrickGrid(grid, UniformLayout.Overlay, maskSummaries: true, backing: UniformBacking.PackedTerminals,
                directPoints: true, directory: RootDirectoryMode.Hash256)
        };
        (Action<GridPoint, bool>, Func<long>, Func<long>, Func<object>) writes = writer switch
        {
            OccupancyWorld world => (world.StageCell, () => world.Publish().Revision, () => world.Acquire().Revision, () => world.Acquire().Backing),
            SparseBrickGrid lean => (lean.SetCell, () => lean.Publish().Revision, () => lean.Published.Revision, () => lean.Published),
            HierarchicalBrickGrid compact => (compact.SetCell, () => compact.Publish().Revision, () => compact.Published.Revision, () => compact.Published),
            BatchedUniformBrickGrid uniform => (uniform.SetCell, () => uniform.Publish().Revision, () => uniform.Published.Revision, () => uniform.Published),
            _ => throw new InvalidOperationException()
        };
        var (stage, publish, acquire, snapshot) = writes;
        GridPoint door = new(0, 1, 1), distant = new(1024, 1, 1), missing = new(1792, 1, 1);
        GridPoint[] coherent = [door, new(1, 1, 1), new(2, 1, 1), new(3, 1, 1), new(3, 2, 1), new(2, 2, 1), new(1, 2, 1), new(0, 2, 1)];
        GridPoint[] scattered = new GridPoint[size];
        for (int i = 0; i < size; i++)
        {
            scattered[i] = new(((i * 37) % size - size / 2) * 32L, 256, 0);
            stage(scattered[i], true);
        }
        for (int i = 0; i < 4; i++) stage(coherent[i], true);
        stage(distant, true);
        Check(publish() == 1, "initial API revision");
        double setupNs = ToNs(Stopwatch.GetTimestamp() - setupStart);
        long setupAllocation = GC.GetAllocatedBytesForCurrentThread() - setupAllocated;
        var backing = snapshot();
        var tile = grid.ResolveFinest(door, 3);
        var viewHeld = writer is OccupancyWorld w ? w.Acquire() : default;
        (Func<GridPoint, PointOccupancy>, Func<VoxelRay, RayQuery, ulong>) reads = (writer, backing) switch
        {
            (OccupancyWorld, _) => (viewHeld.GetCell, (ray, query) => Proof(viewHeld.Cast(ray, query))),
            (_, TreeSnapshot compact) => (compact.GetCell, (ray, query) => Hash(TreeRayTraversal.Query(compact, ray, query))),
            (_, UniformSnapshot uniform) => (uniform.GetCell, (ray, query) => Hash(uniform.Query(ray, query))),
            (_, BrickGridSnapshot lean) => (lean.GetCell, (ray, query) => Hash(BrickRayTraversal.Query(lean, ray, query))),
            _ => throw new InvalidOperationException()
        };
        var (point, rayHash) = reads;
        var info = new { SetupNs = setupNs, SetupAllocation = setupAllocation,
            ViewBytes = Unsafe.SizeOf<OccupancyView>(), RayResultBytes = Unsafe.SizeOf<OccupancyRayResult>(),
            RegionalCountBytes = Unsafe.SizeOf<OccupiedCount>(), RegionalOutputBytes = Unsafe.SizeOf<OccupiedCells>(),
            QueryScratchHeapBytes = 0 };
        MeasureApp(rows, "API", "point-local", 1, 32768, _ => (ulong)point(door), _ => (ulong)PointOccupancy.Occupied, memory: info);
        MeasureApp(rows, "API", "point-coherent", 8, 32768, i => (ulong)point(coherent[i & 7]),
            i => (ulong)((i & 7) < 4 ? PointOccupancy.Occupied : PointOccupancy.Empty));
        MeasureApp(rows, "API", "point-shuffled", size, 32768, i => (ulong)point(scattered[i % size]), _ => (ulong)PointOccupancy.Occupied);
        MeasureApp(rows, "API", "point-missing-root", 1, 32768, _ => (ulong)point(missing), _ => (ulong)PointOccupancy.Empty);
        MeasureApp(rows, "API", "snapshot-acquire", 1, 32768, _ => (ulong)acquire(), _ => 1);
        MeasureRay("any-short", Ray(-2.5, 1.5, 1.5, 6), RayQuery.Any, new(RayProof.Hit, QueryStop.Complete));
        MeasureRay("closest-short", Ray(-2.5, 1.5, 1.5, 6), RayQuery.Closest,
            new(RayProof.Hit, QueryStop.Complete, new(door, new(2.5, 3.5))));
        MeasureRay("closest-long-sparse", Ray(128, 1.5, 1.5, 900), RayQuery.Closest,
            new(RayProof.Hit, QueryStop.Complete, new(distant, new(896, 897))));

        if (selection != OccupancyProfile.Lean)
        {
            Func<UInt128> count;
            CopyOperation copy;
            if (usePublic)
            {
                count = () => viewHeld.CountOccupied(tile).KnownOccupied;
                copy = output => viewHeld.CopyOccupied(tile, output);
            }
            else
            {
                var bounds = grid.GetFinestBounds(tile);
                count = () =>
                {
                    RegionCount sink = default;
                    ReadDirect(backing, bounds, ref sink);
                    return sink.Cells;
                };
                copy = output =>
                {
                    RegionCells sink = new(output);
                    var read = ReadDirect(backing, bounds, ref sink);
                    return new(sink.Written, (OccupancyRegionStop)read.Stop, read.HasUnavailable);
                };
            }
            MeasureApp(rows, "API", "regional-count", 4, 8192, _ => (ulong)count(), _ => 4);
            MeasureApp(rows, "API", "regional-copy-bounded", 4, 8192, _ =>
            {
                Span<GridPoint> output = stackalloc GridPoint[2];
                var result = copy(output);
                return Mix((ulong)result.Stop, (uint)result.Written);
            }, _ => Mix((ulong)OccupancyRegionStop.OutputCapacity, 2));
            Span<GridPoint> all = stackalloc GridPoint[4];
            Check(copy(all).IsExact && all.ToArray().ToHashSet().SetEquals(coherent.Take(4)), "regional output oracle");
        }

        GridPoint edit = new(0, 2, 1);
        MeasureApp(rows, "API", "stage-local", 1, 8192, i =>
        {
            stage(edit, (i & 1) == 0);
            return (ulong)(i & 1);
        }, i => (ulong)(i & 1));
        MeasureApp(rows, "API", "stage-grouped-16", 16, 1024, i =>
        {
            for (int x = -8; x < 8; x++) stage(new(x, 3, 1), (i & 1) == 0);
            return (ulong)(i & 1);
        }, i => (ulong)(i & 1));
        publish();
        MeasurePreparedPublication(rows, edit, stage, publish, acquire);
        MeasureApp(rows, "API", "edit-publish-query", 1, 256, i =>
        {
            bool occupied = (i & 1) == 0;
            stage(edit, occupied);
            long revision = publish();
            PointOccupancy state = writer is OccupancyWorld world ? world.Acquire().GetCell(edit) : snapshot() switch
            {
                TreeSnapshot compact => compact.GetCell(edit),
                UniformSnapshot uniform => uniform.GetCell(edit),
                BrickGridSnapshot lean => lean.GetCell(edit),
                _ => throw new InvalidOperationException()
            };
            return Mix((ulong)(revision == acquire() ? 1 : 0), (ulong)state);
        }, i => Mix(1, (ulong)((i & 1) == 0 ? PointOccupancy.Occupied : PointOccupancy.Empty)));

        void MeasureRay(string name, VoxelRay ray, RayQuery query, BrickRayResult expected) =>
            MeasureApp(rows, "API", name, 1, name == "closest-long-sparse" ? 1024 : 8192, _ => rayHash(ray, query), _ => Hash(expected));
    }

    private static RegionReadResult ReadDirect<TVisitor>(object snapshot, GridBounds bounds, ref TVisitor visitor)
        where TVisitor : IRegionVisitor, allows ref struct => snapshot is TreeSnapshot compact
        ? compact.ReadRegion(bounds, ref visitor, new RegionBox()) : ((UniformSnapshot)snapshot).ReadRegion(bounds, ref visitor, new RegionBox());

    private static ulong Proof(OccupancyRayResult value) => Hash(value.Proof, value.Stop, value.EarlierGap, value.Candidate);

    private static void MeasurePreparedPublication(List<AppMeasurement> rows, GridPoint edit, Action<GridPoint, bool> stage,
        Func<long> publish, Func<long> acquire)
    {
        const int operations = 256;
        var samples = new double[5];
        var allocations = new double[samples.Length];
        var cpu = new double[samples.Length];
        var individual = new double[operations * samples.Length];
        using var process = Process.GetCurrentProcess();
        for (int sample = -2; sample < samples.Length; sample++)
        {
            var cpuStart = process.TotalProcessorTime;
            long ticks = 0, allocation = 0;
            for (int i = 0; i < operations; i++)
            {
                long before = acquire();
                stage(edit, (i & 1) == 0);
                long used = GC.GetAllocatedBytesForCurrentThread();
                long start = Stopwatch.GetTimestamp();
                long revision = publish();
                long elapsed = Stopwatch.GetTimestamp() - start;
                allocation += GC.GetAllocatedBytesForCurrentThread() - used;
                Check(revision == before + 1, "isolated publication advanced by one");
                ticks += elapsed;
                if (sample >= 0)
                    individual[sample * operations + i] = ToNs(elapsed);
            }
            if (sample < 0) continue;
            samples[sample] = ToNs(ticks) / operations;
            allocations[sample] = (double)allocation / operations;
            cpu[sample] = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
        }
        Array.Sort(individual);
        rows.Add(new("API", "publish-staged", 1, operations, Hex((ulong)operations), samples, allocations,
            individual[(int)Math.Ceiling(individual.Length * .95) - 1], individual[(int)Math.Ceiling(individual.Length * .99) - 1],
            1e9 / samples.Order().ElementAt(2), cpu, new { CpuIncludesSetup = true }, null));
    }
}
