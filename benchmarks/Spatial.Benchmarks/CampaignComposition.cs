using System.Diagnostics;

namespace SpatialLab;

internal sealed partial class Campaign
{
    public static RayOptions ParseTraversal(string mode) => mode switch
    {
        "Scalar" => RayOptions.Scalar,
        "Signs" => RayOptions.PreparedSigns,
        "Bits" => RayOptions.MovingMorton,
        "Rows" => RayOptions.AxisRows,
        "Octants" => RayOptions.OctantCull,
        "Tables" => RayOptions.ChildTables,
        "AxisHierarchy" => RayOptions.HierarchyAxis,
        "Analytical" => RayOptions.FullClosest,
        "Geometry" => RayOptions.HierarchyAxis | RayOptions.FullClosest,
        "CombinedGeometry" => RayOptions.PreparedSigns | RayOptions.MovingMorton | RayOptions.AxisRows | RayOptions.ChildTables |
            RayOptions.HierarchyAxis | RayOptions.FullClosest,
        "Combined" => RayOptions.PreparedSigns | RayOptions.MovingMorton | RayOptions.AxisRows | RayOptions.ChildTables,
        _ => throw new ArgumentException($"Unknown traversal candidate '{mode}'.")
    };

    public static void RunComposition(string group, string variant, int memoryMiB, int maxResident, KernelSettings? integrated = null)
    {
        var parts = variant.Split('+');
        bool directColumnRoots = parts is [_, _, _, _, _, "DirectRoots"];
        var awareness = parts switch
        {
            [_, _, _, _, _, "Track"] => CompressionAwareness.Track,
            [_, _, _, _, _, "Handoff"] => CompressionAwareness.Handoff,
            _ => CompressionAwareness.Disabled
        };
        if (parts is not [var layout, var storage, var roots, var routing, var traversal, ..] ||
            (parts.Length != 5 && !directColumnRoots && awareness == CompressionAwareness.Disabled))
            throw new ArgumentException("Use Layout+Storage+Directory+Routing+Traversal, optionally followed by DirectRoots, Track or Handoff.");
        var backend = layout switch
        {
            "Octree" => ComparedBackend.Octree,
            "Wide64" => ComparedBackend.Wide64,
            _ => throw new ArgumentException($"Unknown explicit layout '{layout}'.")
        };
        var pages = storage switch
        {
            "Packed" or "Sibling" or "Compressed" => TreePageMode.None,
            _ when storage != "None" && Enum.GetNames<TreePageMode>().Contains(storage) => Enum.Parse<TreePageMode>(storage),
            _ => throw new ArgumentException($"Unknown physical backing '{storage}'.")
        };
        if (!Enum.GetNames<RootDirectoryMode>().Contains(roots))
            throw new ArgumentException($"Unknown directory policy '{roots}'.");
        var acceleration = routing switch
        {
            "Dda" => RootAccelerationMode.None,
            "Midpoint" => RootAccelerationMode.SpatialMidpoint,
            _ => throw new ArgumentException($"Unknown root routing '{routing}'.")
        };

        var directory = Enum.Parse<RootDirectoryMode>(roots);
        var options = ParseTraversal(traversal);
        bool rootPoints = directColumnRoots || (ParentColumnWriter.UsesPaths(pages) && awareness != CompressionAwareness.Disabled);
        if (integrated is { } settings)
        {
            RunKernel(variant, settings, options, lattice => new KernelWriter(new ComparisonWorld(lattice, backend,
                storage != "Packed", pages, directory, storage == "Compressed", acceleration, rootPoints, awareness)));
            return;
        }

        Run(group, backend, memoryMiB, maxResident, incremental: storage != "Packed", publicationStudy: true,
            pages: pages, directory: directory, directoryStudy: true, compress: storage == "Compressed",
            pathStudy: group is "L" or "M" or "AO" or "AP" or "AQ" or "AR", acceleration: acceleration, rootStudy: true,
            rayOptions: options, directColumnRoots: rootPoints,
            awareness: awareness);
    }

    private void CompositionGrowth()
    {
        foreach (int roots in new[] { 1, 64, 1024, 16384 })
        {
            var anchors = new List<LabEdit>(roots) { Occupy(0, 0, 0) };
            for (int i = 1; i < roots; i++)
                anchors.Add(Occupy((i % 128 - 64) * RootWidth, (1 + i / 128) * RootWidth, 0));
            RunGrowth("growth", roots, anchors.ToArray());
        }

        var mixed = new List<LabEdit>();
        for (int root = 0; root < 64; root++)
        {
            long x = (root % 8) * RootWidth, y = (root / 8) * RootWidth;
            int bricks = root % 4 == 0 ? 256 : root % 4 == 1 ? 2 : 1;
            for (int i = 0; i < bricks; i++)
                mixed.Add(Occupy(x + 4 * (i & 15), y + 4 * (i >> 4), 0));
        }
        RunGrowth("mixed-density", 64, mixed.ToArray());

        void RunGrowth(string shape, int count, LabEdit[] anchors)
        {
            LabEdit cell = Occupy(1, 0, 0);
            var fixture = new EditFixture([.. anchors, cell], [cell with { Kind = LabEditKind.Clear }], [cell],
                [Ray(1.125, .5, .5, .75), Ray(-.25, .5, .5, 4), Ray(-.25, 1.5, .5, 4), Ray(3.75, .5, .5, 4)]);
            long baseline = GC.GetTotalMemory(true);
            var writer = World();
            Apply(writer, fixture.Initial);
            var initial = writer.Publish();
            Check(initial.Tree!.Memory.Roots == count, "fixed local growth roots");
            var memory = Memory(initial, baseline);
            Measure(shape + "-construct", count, 2, _ =>
            {
                var fresh = World();
                Apply(fresh, fixture.Initial);
                var view = fresh.Publish();
                return (ulong)view.OccupiedVoxels;
            }, memory: memory);
            RootBuild(shape + "-publish-initial", count, fixture.Initial, memory);

            GridPoint[] locations = anchors.Select(edit => edit.Position).ToArray();
            var order = Enumerable.Range(0, locations.Length).ToArray();
            uint random = KickoffFixture.Seed;
            for (int i = order.Length - 1; i > 0; i--)
            {
                random = KickoffFixture.Next(random);
                int j = (int)(random % (uint)(i + 1));
                (order[i], order[j]) = (order[j], order[i]);
            }
            foreach (var location in locations)
                Check(initial.GetCell(location) == PointOccupancy.Occupied
                    && initial.GetCell(location with { Z = 2 }) == PointOccupancy.Empty, "growth point oracle");
            Measure(shape + "-local-point", count, 32768, i => (ulong)initial.GetCell((i & 1) == 0 ? default : cell.Position));
            Measure(shape + "-coherent-point", count, 32768, i =>
                (ulong)initial.GetCell(locations[i % locations.Length] with { Z = (i / locations.Length & 1) * 2 }));
            Measure(shape + "-shuffled-point", count, 32768, i =>
                (ulong)initial.GetCell(locations[order[i % order.Length]] with { Z = (i / order.Length & 1) * 2 }));
            Measure(shape + "-local-ray", count, 16384, i => Hash(initial.Query(fixture.Rays[i & 3], RayQuery.Closest, rayOptions)),
                Trace(initial, fixture.Rays[0], RayQuery.Closest));

            foreach (int held in new[] { 2, 8 })
                MeasureEdits(fixture, count, 0, held, 16, $"{shape}-edit-hold{held}", studyDirections: true);

            var oracle = new LabReference();
            oracle.Apply(fixture.Initial);
            var ring = new ComparedSnapshot[8];
            var points = new[] { default(GridPoint), cell.Position, new GridPoint(3, 0, 0), locations[^1] };
            var expectedPoints = new PointOccupancy[2][];
            var expectedRays = new BrickRayResult[2][];
            for (int state = 0; state < 2; state++)
            {
                var edits = state == 0 ? fixture.Remove : fixture.Restore;
                Apply(writer, edits);
                oracle.Apply(edits);
                var view = writer.Publish();
                expectedPoints[state] = points.Select(oracle.GetCell).ToArray();
                expectedRays[state] = fixture.Rays.Select(ray => oracle.Query(ray, RayQuery.Closest)).ToArray();
                for (int i = 0; i < points.Length; i++)
                    Check(view.GetCell(points[i]) == expectedPoints[state][i], "mixed point oracle");
                for (int i = 0; i < fixture.Rays.Length; i++)
                    CheckRay(expectedRays[state][i], view.Query(fixture.Rays[i], RayQuery.Closest, rayOptions), RayQuery.Closest, "mixed ray oracle");
            }

            foreach (int rays in new[] { 0, 1, 16, 64 })
            {
                int pointCount = 64 - rays;
                Measure($"{shape}-mixed-p{pointCount}-r{rays}", count, 32, round =>
                {
                    ring[round & 7] = writer.Published;
                    Apply(writer, (round & 1) == 0 ? fixture.Remove : fixture.Restore);
                    var view = writer.Publish();
                    ulong hash = (ulong)view.OccupiedVoxels;
                    for (int i = 0; i < pointCount; i++)
                        hash = Mix(hash, (ulong)view.GetCell(points[i & 3]));
                    for (int i = 0; i < rays; i++)
                        hash = Mix(hash, Hash(view.Query(fixture.Rays[(round + i) & 3], RayQuery.Closest, rayOptions)));
                    return hash;
                }, new { Edits = 1, PointsPerPublication = pointCount, RaysPerPublication = rays, Retained = ring.Length });
                Check(ring[6].GetCell(cell.Position) == expectedPoints[1][1]
                    && ring[7].GetCell(cell.Position) == expectedPoints[0][1], "mixed retained point");
                Array.Clear(ring);
            }
        }
    }

    private void CompositionAggregate()
    {
        var writer = World(new DomainLattice(7, 7, 7, 7));
        for (int i = 0; i < 128; i++)
            writer.SetCell(new GridPoint(8 * (i & 15), 8 * (i >> 4), 0), true);
        var address = new CellAddress(default, default, 0);
        var historical = new AggregateView(writer.Publish().Tree!);
        var uncached = new AggregateReader(AggregateIdentity.Backing, 0);
        var expected = uncached.Read(historical, address, AggregateKind.Moments, out _);
        Check(expected.Occupied == 128 && expected.X == 7680 && expected.Y == 3584, "aggregate moment oracle");
        foreach (var (name, identity, capacity) in new[]
        {
            ("uncached", AggregateIdentity.Backing, 0),
            ("publication", AggregateIdentity.Snapshot, 1024),
            ("backing", AggregateIdentity.Backing, 1024)
        })
        {
            var reader = new AggregateReader(identity, capacity);
            var before = new AggregateView(writer.Published.Tree!);
            reader.Read(before, address, AggregateKind.Moments, out _);
            writer.SetCell(default, false);
            var after = new AggregateView(writer.Publish().Tree!);
            Check(reader.Read(after, address, AggregateKind.Moments, out var change)
                == (expected with { Occupied = 127, MixedTiles = 127 }), "aggregate changed result");
            writer.SetCell(default, true);
            writer.Publish();
            Check(reader.Read(historical, address, AggregateKind.Moments, out _) == expected, "aggregate historical result");
            Measure($"aggregate-{name}", 128, 32, i =>
            {
                writer.SetCell(default, (i & 1) != 0);
                var view = new AggregateView(writer.Publish().Tree!);
                var result = reader.Read(view, address, AggregateKind.Moments, out _);
                return Mix((ulong)result.Occupied, (ulong)result.X);
            }, new { change.Checks, change.ChildHits, change.Inspected, change.Computations, reader.Storage.Bytes });
        }
    }

    private void CompositionFirstUse()
    {
        const int count = 64;
        LabEdit[] setup = [Occupy(0, 0, 0), .. Enumerable.Range(1, count - 1)
            .Select(i => Occupy((i - 32) * RootWidth, RootWidth, 0))];
        var ray = Ray(-.25, .5, .5, 4);
        long baseline = GC.GetTotalMemory(false);
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        var world = World();
        Apply(world, setup);
        long staged = Stopwatch.GetTimestamp();
        var snapshot = world.Publish();
        long published = Stopwatch.GetTimestamp();
        var point = snapshot.GetCell(default);
        var hit = snapshot.Query(ray, RayQuery.Closest, rayOptions);
        long complete = Stopwatch.GetTimestamp();
        long bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
        Check(point == PointOccupancy.Occupied && snapshot.Tree!.Memory.Roots == count, "first-use occupancy oracle");
        var oracle = new LabReference();
        oracle.Apply(setup);
        CheckRay(oracle.Query(ray, RayQuery.Closest), hit, RayQuery.Closest, "first-use ray oracle");
        _results.Add(new Result("first-use", count, 1, Hex(Mix((ulong)point, Hash(hit))),
            [ToNs(complete - start)], [bytes],
            new { SetupStageNs = ToNs(staged - start), FirstPublishNs = ToNs(published - staged), FirstReadNs = ToNs(complete - published) },
            Memory(snapshot, baseline)));
    }
}
