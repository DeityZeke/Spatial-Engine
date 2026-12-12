using System.Diagnostics;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static void MeasureVoxels(List<AppMeasurement> rows, string profile, int size)
    {
        bool compactObjects = profile.EndsWith("-assoc", StringComparison.Ordinal);
        bool coordinateObjects = profile.EndsWith("-coord", StringComparison.Ordinal);
        if (compactObjects || coordinateObjects)
            profile = profile[..^6];
        bool retained = profile.EndsWith("-regions", StringComparison.Ordinal);
        if (retained)
            profile = profile[..^8];
        var lattice = new DomainLattice(7, 7, 7, 7);
        var building = VoxelWorkload.Building();
        var sparse = VoxelWorkload.Sparse(size);
        var terrain = VoxelWorkload.Terrain();
        var application = new VoxelWorkload();
        var room = Create(building);
        var roomView = room.World.Current;
        var roomOracle = Oracle(building);
        GridPoint[] points = [new(0, 1, 1), new(-9, 1, -3), new(-7, 1, 0), new(7, 0, 2), new(100, 23, 24), new(127, 0, 0)];
        MeasureApp(rows, "H01", "building-point", building.Length, 512, i => (ulong)roomView.GetCell(points[i % points.Length]),
            i => (ulong)roomOracle.GetCell(points[i % points.Length]), memory: room.Memory);

        var islands = Create(sparse);
        var sparseView = islands.World.Current;
        var sparseOracle = Oracle(sparse);
        MeasureApp(rows, "H01", "sparse-point", size, 1024, i => (ulong)sparseView.GetCell(SparsePoint(i)),
            i => (ulong)sparseOracle.GetCell(SparsePoint(i)), memory: islands.Memory);

        var sight = MixedVoxelFixture.Sight.ToArray();
        foreach (var mode in Enum.GetValues<RayQuery>())
        {
            var checks = sight.Select(ray => Hash(roomOracle.Query(ray, mode))).ToArray();
            MeasureApp(rows, "H05", $"building-{mode}", building.Length, 384, i => Hash(roomView.Query(sight[i % sight.Length], mode)),
                i => checks[i % sight.Length], RayWork(roomView, sight[0], mode), room.Memory);
        }
        var sparseRays = new[] { Ray(-1, .5, .5, 8194), Ray(-1, 1.5, .5, 8194),
            new VoxelRay(new(-1, 127.5, .5), new(1, 1.0 / 128, 0), 8194),
            new VoxelRay(new(8194, .5, .5), new(-1, 0, 0), 8195) };
        var expectedSparse = sparseRays.Select(ray => Hash(sparseOracle.Query(ray, RayQuery.Closest))).ToArray();
        MeasureApp(rows, "H05", "sparse-Closest", size, 128, i => Hash(sparseView.Query(sparseRays[i & 3], RayQuery.Closest)),
            i => expectedSparse[i & 3], RayWork(sparseView, sparseRays[3], RayQuery.Closest), islands.Memory);
        var visibility = sight.Select(ray => roomOracle.Query(ray, RayQuery.Any)).ToArray();
        MeasureApp(rows, "H06", "line-of-sight-48", building.Length, 16, _ => Sight(roomView.Query),
            _ => Sight((ray, _) => visibility[Array.IndexOf(sight, ray)]), new { Rays = 48 }, room.Memory);

        var ground = Create(terrain);
        var groundView = ground.World.Current;
        var groundOracle = Oracle(terrain);
        var lodChecks = new ulong[3];
        int[] levels = [1, 2, 3];
        GridPoint tile = default;
        for (int i = 0; i < levels.Length; i++)
        {
            application.Select(address => groundOracle.Classify(lattice.GetFinestBounds(address)), lattice, tile, 5, levels[i]);
            lodChecks[i] = HashLod(application.Lod);
        }
        Select(levels[0]);
        var lodWork = new { application.Visited, Results = application.Lod.Count, Extent = 32, SelectedFinestShift = 1 };
        MeasureApp(rows, "H10", "camera-tile-selected-coverage", terrain.Length, 36, i =>
        {
            Select(levels[i % levels.Length]);
            return HashLod(application.Lod);
        }, i => lodChecks[i % levels.Length], lodWork, ground.Memory);

        foreach (var data in new[] { (Name: "terrain-construct", Edits: terrain, Memory: ground.Memory),
            (Name: "sparse-construct", Edits: sparse, Memory: islands.Memory), (Name: "building-construct", Edits: building, Memory: room.Memory) })
        {
            MeasureApp(rows, "H11", data.Name, data.Edits.Length, 4, _ =>
            {
                var fresh = new VoxelWorkloadWorld(profile, lattice);
                fresh.Apply(data.Edits);
                fresh.Publish();
                return (ulong)fresh.Current.GetCell(data.Edits[0].Min);
            }, _ => (ulong)PointOccupancy.Occupied, memory: data.Memory);
        }

        VoxelPatch[] tunnel = [new(new(-16, 8, 8), 2, PointOccupancy.Empty), new(new(-12, 8, 8), 2, PointOccupancy.Empty),
            new(new(-8, 8, 8), 2, PointOccupancy.Empty), new(new(-4, 8, 8), 2, PointOccupancy.Empty),
            new(new(0, 8, 8), 2, PointOccupancy.Empty), new(new(4, 8, 8), 2, PointOccupancy.Empty)];
        VoxelPatch[] restoration = [new(new(-16, 0, 0), 4), new(new(0, 0, 0), 4), new(new(-16, 4, 4), 2, PointOccupancy.Empty)];
        var tunnelRay = Ray(-20, 8.5, 8.5, 40);
        MeasureMutation("H12", "carve-tunnel-restore-regions", ground.World, terrain, tunnel, restoration,
            view => Hash(view.Query(tunnelRay, RayQuery.Closest)), reference => Hash(reference.Query(tunnelRay, RayQuery.Closest)), ground.Memory);

        VoxelPatch[] sensorClear = [.. Enumerable.Range(0, 20).Select(x => new VoxelPatch(new(x, 1, 1), 0, PointOccupancy.Empty)), new(new(20, 1, 1), 0)];
        VoxelPatch[] sensorRestore = [new(new(0, 0, 0), 4), new(new(16, 0, 0), 2, PointOccupancy.Empty),
            new(new(20, 0, 0), 2, PointOccupancy.Nonresident)];
        var sensorRay = Ray(-.5, 1.5, 1.5, 40);
        var initialSensor = Create(sensorRestore);
        VoxelPatch[] sensorLoaded = [new(new(20, 0, 0), 2, PointOccupancy.Empty), .. sensorClear];
        MeasureMutation("H13", "binary-clear-endpoint-unavailable", initialSensor.World, sensorRestore, sensorLoaded, sensorRestore,
            view => MaskedSensor(view.GetCell, view.Query(sensorRay, RayQuery.Closest)),
            reference => MaskedSensor(reference.GetCell, reference.Query(sensorRay, RayQuery.Closest)), initialSensor.Memory);

        var aggregate = AggregateOracle(groundOracle, TreeCoordinates.Box(new(-16, 0, 0), 16));
        MeasureApp(rows, "H15", "regional-count-bounds-moments", terrain.Length, 24,
            _ => HashAggregate(retained ? application.Summarize(ground.World.Current, new(-16, 0, 0), 4)
                : application.Summarize(ground.World.Current.Classify, lattice, new(-16, 0, 0), 4)), _ => HashAggregate(aggregate),
            new { aggregate.Count, aggregate.Min, aggregate.Max, aggregate.Moments }, ground.Memory);

        var streamIn = MixedVoxelFixture.Stream(true);
        var streamOut = MixedVoxelFixture.Stream(false);
        var streamProbe = MixedVoxelFixture.StreamProbe;
        MeasureMutation("H16", "stream-in-retire-two-roots", islands.World, sparse, streamIn, streamOut,
            view => (ulong)view.GetCell(streamProbe), reference => (ulong)reference.GetCell(streamProbe), islands.Memory);

        var nav = new GridBounds(new(-6, 0, -1), new(7, 4, 5));
        var seed = new GridPoint(-4, 0, 0);
        int connected = NavigationOracle(roomOracle, nav, seed);
        MeasureApp(rows, "H17", "local-six-neighbor-free-space", building.Length, 24,
            _ => (ulong)(retained ? application.Connected(roomView, nav, seed) : application.Connected(roomView.GetCell, nav, seed)), _ => (ulong)connected,
            new { Results = connected, Extent = nav }, room.Memory);

        var localOpen = MixedVoxelFixture.Edit(true, building);
        var localClose = MixedVoxelFixture.Edit(false, building);
        var active = Create(building);
        var activeItems = ItemWorkload.Scene(100, "objects");
        var original = activeItems[0];
        var moved = original with { Center = MixedVoxelFixture.Relocated };
        var objectIndex = ItemIndex(coordinateObjects ? "assoc-coord" : compactObjects ? "assoc-terminal" : profile is "mutable" or "pruned" or "pruned-cow" ? "loose" : retained ? "region-columns" : "item-bins", activeItems);
        BuildIndex(objectIndex, activeItems.Length);
        var objectQueries = new ItemWorkload(activeItems, objectIndex);
        var activeBox = MixedVoxelFixture.ActiveBox;
        MeasureMutation("H18", "active-edit-stream-objects-and-queries", active.World, building, localOpen, localClose,
            view =>
            {
                var next = activeItems[0] == original ? moved : original;
                if (objectIndex is AssociationItemIndex compact)
                    compact.Move(0, next);
                else
                {
                    objectIndex.Remove(0);
                    activeItems[0] = next;
                    objectIndex.Add(0);
                }
                objectIndex.Finish();
                objectQueries.Range(activeBox);
                return Mix(Active(view.GetCell, view.Query), HashItems(objectQueries.Results));
            }, reference =>
            {
                // The currently loaded streamed root determines the authored object position for this state.
                bool movedState = reference.GetCell(streamProbe) == PointOccupancy.Occupied;
                return Mix(Active(reference.GetCell, reference.Query), HashItems(Enumerable.Range(0, activeItems.Length)
                    .Where(id => WorkloadGeometry.Intersects(activeBox, (id == 0 ? (movedState ? moved : original) : activeItems[id]).Bounds))));
            }, new { active.Memory, AdapterBytes = objectIndex.BackingBytes(), ItemPayloadBytes = activeItems.Length * 32L });

        void Select(int level)
        {
            if (retained)
                application.Select(groundView, tile, 5, level);
            else
                application.Select(groundView.Classify, lattice, tile, 5, level);
        }

        (VoxelWorkloadWorld World, object Memory) Create(VoxelPatch[] edits)
        {
            long before = GC.GetTotalMemory(true);
            var writer = new VoxelWorkloadWorld(profile, lattice);
            writer.Apply(edits);
            writer.Publish();
            long live = GC.GetTotalMemory(true) - before;
            var account = writer.Account([]);
            return (writer, new { StructuralBytes = account.Backing, ManagedLiveBytes = live, account.Roots, AuthoredPatches = edits.Length,
                OccupiedVoxels = Oracle(edits).OccupiedVoxels });
        }

        GridPoint SparsePoint(int i)
        {
            var original = sparse[(i * 733) % size].Min;
            return original with { Z = original.Z + (i & 1) };
        }

        ulong Sight(Func<VoxelRay, RayQuery, BrickRayResult> cast)
        {
            ulong hash = 14695981039346656037UL;
            for (int i = 0; i < MixedVoxelFixture.SightRays; i++) hash = Mix(hash, (ulong)cast(sight[i % sight.Length], RayQuery.Any).Proof);
            return hash;
        }

        ulong MaskedSensor(Func<GridPoint, PointOccupancy> read, BrickRayResult result) =>
            Mix(Hash(result), (ulong)read(new(20, 1, 1)));

        ulong Active(Func<GridPoint, PointOccupancy> read, Func<VoxelRay, RayQuery, BrickRayResult> cast) =>
            Mix(Mix(Sight(cast), (ulong)read(streamProbe)), (ulong)read(new(0, 1, 1)));

        void MeasureMutation(string job, string name, VoxelWorkloadWorld writer, VoxelPatch[] initialEdits, VoxelPatch[] a, VoxelPatch[] b,
            Func<VoxelWorkloadView, ulong> read, Func<LabReference, ulong> expectation, object initialMemory)
        {
            const int cycles = 24;
            var expected = Oracle(initialEdits);
            VoxelWorkload.ApplyOracle(expected, a);
            ulong edited = expectation(expected);
            VoxelWorkload.ApplyOracle(expected, b);
            ulong restored = expectation(expected);
            var history = new VoxelWorkloadView[writer.Historical ? 8 : 0];
            long stage = 0, publish = 0;
            object? editedNative = null, restoredNative = null;
            for (int cycle = 0; cycle < 8; cycle++)
            {
                if (history.Length != 0) history[cycle] = writer.Current;
                long start = Stopwatch.GetTimestamp();
                writer.Apply((cycle & 1) == 0 ? a : b);
                long staged = Stopwatch.GetTimestamp();
                writer.Publish();
                stage += staged - start;
                publish += Stopwatch.GetTimestamp() - staged;
                var current = writer.Current;
                if (job == "H16" && current.Native is { } native && cycle < 2)
                {
                    var work = native.Publication;
                    var counts = new { work.RootsChanged, work.RootsInserted, work.RootsRetired, work.DirectoryEntriesCopied, work.Directory };
                    if (cycle == 0) editedNative = counts;
                    else restoredNative = counts;
                }
                Check(read(current) == ((cycle & 1) == 0 ? edited : restored), "mutation trace");
            }
            long held = writer.Account(history).History;
            if (history.Length != 0 && job != "H18")
                for (int i = 0; i < history.Length; i++) Check(read(history[i]) == ((i & 1) == 0 ? restored : edited), "immutable history");
            MeasureApp(rows, job, name, size, cycles, i =>
            {
                if (history.Length != 0) history[i % history.Length] = writer.Current;
                writer.Apply((i & 1) == 0 ? a : b);
                writer.Publish();
                return read(writer.Current);
            }, i => (i & 1) == 0 ? edited : restored, new { StageDiagnosticNs = ToNs(stage) / 8, PublishDiagnosticNs = ToNs(publish) / 8,
                AdditionalHistoryBytes = held, HeldViews = history.Length, Changes = new[] { a.Length, b.Length },
                EditedNative = editedNative, RestoredNative = restoredNative }, initialMemory);
        }
    }

    private static LabReference Oracle(VoxelPatch[] patches)
    {
        var oracle = new LabReference();
        VoxelWorkload.ApplyOracle(oracle, patches);
        return oracle;
    }

    private static object RayWork(VoxelWorkloadView view, VoxelRay ray, RayQuery mode)
    {
        if (view.Conventional is { } conventional)
        {
            var work = new OctreeRayWork();
            conventional.Query(ray, mode, work);
            return new { work.RootTests, work.Branches, work.ChildTests, work.TerminalLoads };
        }
        if (view.Persistent is { } persistent)
        {
            var work = new OctreeRayWork();
            persistent.Query(ray, mode, work);
            return new { work.RootTests, work.Branches, work.ChildTests, work.TerminalLoads };
        }
        var trace = new TreeRayTrace(0, 0, expandUniformAny: false);
        if (view.Native is { } native) native.Query(ray, mode, trace: trace);
        else if (view.Explicit.Tree is { } tree) TreeRayTraversal.Query(tree, ray, mode, trace: trace);
        else
        {
            var flat = new BrickRayTrace([], []);
            BrickRayTraversal.Query(view.Explicit.Flat!, ray, mode, ref flat);
            var counts = flat.Counters;
            return new { RootTests = counts.DirectoryProbes, Branches = 0, ChildTests = counts.DirectoryProbes, TerminalLoads = counts.OccupancyLoads };
        }
        return new { trace.RootTests, Branches = trace.NodeVisits, trace.ChildTests, trace.TerminalLoads, trace.Paths, trace.SubtreeHandoffs };
    }

    private static ulong HashLod(List<WorkloadRegion> regions)
    {
        ulong hash = 14695981039346656037UL;
        foreach (var r in regions)
            hash = Mix(Mix(MixPoint(hash, r.Min), (ulong)r.Shift), (ulong)r.Occupancy);
        return hash;
    }

    private static ulong MixPoint(ulong hash, GridPoint point) => Mix(Mix(Mix(hash, (ulong)point.X), (ulong)point.Y), (ulong)point.Z);
    private static ulong HashAggregate((long Count, GridPoint Min, GridPoint Max, GridPoint Moments) value) =>
        MixPoint(MixPoint(MixPoint((ulong)value.Count, value.Min), value.Max), value.Moments);

    private static (long Count, GridPoint Min, GridPoint Max, GridPoint Moments) AggregateOracle(LabReference oracle, GridBounds box)
    {
        var cells = new List<GridPoint>();
        for (long z = box.Min.Z; z < box.Max.Z; z++)
        for (long y = box.Min.Y; y < box.Max.Y; y++)
        for (long x = box.Min.X; x < box.Max.X; x++)
            if (oracle.GetCell(new(x, y, z)) == PointOccupancy.Occupied) cells.Add(new(x, y, z));
        if (cells.Count == 0) return default;
        return (cells.Count, new(cells.Min(c => c.X), cells.Min(c => c.Y), cells.Min(c => c.Z)),
            new(cells.Max(c => c.X) + 1, cells.Max(c => c.Y) + 1, cells.Max(c => c.Z) + 1),
            new(cells.Sum(c => c.X), cells.Sum(c => c.Y), cells.Sum(c => c.Z)));
    }

    private static int NavigationOracle(LabReference oracle, GridBounds box, GridPoint seed)
    {
        var free = new HashSet<GridPoint>();
        for (long z = box.Min.Z; z < box.Max.Z; z++)
        for (long y = box.Min.Y; y < box.Max.Y; y++)
        for (long x = box.Min.X; x < box.Max.X; x++)
            if (oracle.GetCell(new(x, y, z)) == PointOccupancy.Empty) free.Add(new(x, y, z));
        if (!free.Contains(seed)) return 0;
        var reached = new HashSet<GridPoint> { seed };
        int previous;
        do
        {
            previous = reached.Count;
            foreach (var point in free)
                if (!reached.Contains(point) && reached.Any(p => Math.Abs(point.X - p.X) + Math.Abs(point.Y - p.Y) + Math.Abs(point.Z - p.Z) == 1))
                    reached.Add(point);
        } while (reached.Count != previous);
        return reached.Count;
    }
}
