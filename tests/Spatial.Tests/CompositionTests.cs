using System.Runtime.CompilerServices;

namespace SpatialLab;

internal static class CompositionTests
{
    private const RayOptions Combined = RayOptions.PreparedSigns | RayOptions.MovingMorton | RayOptions.AxisRows | RayOptions.ChildTables;

    public static void ProofAndHistory()
    {
        foreach (int depth in new[] { 5, 11, 30 })
        {
            var lattice = new DomainLattice(depth, depth, depth, depth);
            long width = 1L << depth;
            var control = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, incremental: true);
            var subject = new[]
            {
                new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.TwoLevels, directory: RootDirectoryMode.Hash256),
                new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.ParentPackedPoints, directory: RootDirectoryMode.Hash256),
                new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.ParentPackedFields, directory: RootDirectoryMode.Hash256),
                new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.ParentHybridSingle, directory: RootDirectoryMode.Hash256),
                new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, directory: RootDirectoryMode.Hash256,
                    compress: true, acceleration: RootAccelerationMode.SpatialMidpoint)
            };
            HierarchicalBrickGrid[] worlds = [control, .. subject];

            var collisionKeys = new List<GridPoint>();
            for (long x = -1; collisionKeys.Count < 12; x--)
            {
                var key = new GridPoint(x, 1, -1);
                if (RootPartitioning.Index(key, RootDirectoryMode.Hash256) == 0)
                    collisionKeys.Add(key);
            }
            var late = new GridPoint(48 * width, 0, 0);
            var local = new GridPoint(-width, 0, 0);
            var unknown = new GridPoint(0, 0, 0);
            var reference = new LabReference();
            LabEdit[] initial =
            [
                new(LabEditKind.Occupy, local), new(LabEditKind.Occupy, local with { Y = 1 }),
                new(LabEditKind.Occupy, late), new(LabEditKind.NonresidentBrick, unknown),
                .. collisionKeys.Take(11).Select(key => new LabEdit(LabEditKind.Occupy, TreeCoordinates.RootMin(key, depth)))
            ];
            Edit(initial);
            var rays = new VoxelRay[]
            {
                new(new(-.5, .5, .5), new(1, 0, 0), late.X + 4),
                new(new(-width - .5, .5, .5), new(1, 0, 0), 4),
                new(new(-width - 1, -1, .5), new(1, 1, 0), 6),
                new(new(late.X + 1, .5, .5), new(-1, 0, 0), 4),
                new(new(-.5, 3.5, .5), new(1, 0, 0), late.X + 4)
            };
            GridPoint[] probes = [local, local with { X = local.X - 1 }, default, late, late with { X = late.X - 1 }];
            var history = new List<(TreeSnapshot Control, TreeSnapshot[] Subjects)>();
            for (int publication = 0; publication < 8; publication++)
            {
                bool restore = publication % 2 != 0;
                if (publication > 0)
                {
                    var changed = TreeCoordinates.RootMin(collisionKeys[^1], depth);
                    Edit(publication == 1
                        ? [new(LabEditKind.Clear, local with { Y = 1 }), new(LabEditKind.Occupy, local with { Y = 2 })]
                        : [new(restore ? LabEditKind.NonresidentBrick : LabEditKind.EmptyBrick, unknown),
                            new(restore ? LabEditKind.Occupy : LabEditKind.Clear, changed)]);
                }
                var expected = control.Publish();
                var results = subject.Select(world => world.Publish()).ToArray();
                foreach (var candidate in results)
                {
                    Check.Equal(expected.Bounds, candidate.Bounds);
                    Check.Equal(expected.Memory.OccupiedVoxels, candidate.Memory.OccupiedVoxels);
                    Check.Equal(expected.Revision, candidate.Revision);
                    if (publication == 0)
                    {
                        var expectedChains = expected.Chains();
                        var actualChains = candidate.Chains();
                        Check.Equal(expectedChains.TerminalBlocks, actualChains.TerminalBlocks);
                        Check.Equal(expectedChains.NonresidentTerminals, actualChains.NonresidentTerminals);
                        Check.Equal(true, expectedChains.PathsByLogicalLength.SequenceEqual(actualChains.PathsByLogicalLength));
                    }
                    foreach (var cell in probes)
                    {
                        Check.Equal(reference.GetCell(cell), candidate.GetCell(cell));
                        foreach (int level in new[] { 0, 1, depth - 2, depth })
                        {
                            var address = lattice.ResolveFinest(cell, level);
                            Check.Equal(reference.Classify(lattice.GetFinestBounds(address)), candidate.Classify(address).Occupancy);
                            Check.Equal(expected.Classify(address, level, 2), candidate.Classify(address, level, 2));
                        }
                    }
                    if (publication >= 2)
                        Check.Equal(1, candidate.Publication.Directory.PartitionsChanged);
                    if (publication > 0)
                    {
                        var previous = history[^1].Subjects[Array.IndexOf(results, candidate)];
                        var far = new GridPoint(48, 0, 0);
                        Check.Equal(true, previous.TryGetSibling(far, out var oldRoot));
                        Check.Equal(true, candidate.TryGetSibling(far, out var newRoot));
                        Check.Equal(true, ReferenceEquals(oldRoot, newRoot));
                        if (publication == 1)
                            Check.Equal(true, ReferenceEquals(previous.Accelerator, candidate.Accelerator));
                    }
                    foreach (var ray in rays)
                    foreach (var query in Enum.GetValues<RayQuery>())
                        Check.Equal(reference.Query(ray, query), TreeRayTraversal.Query(candidate, ray, query, options: Combined));
                }
                history.Add((expected, results));
            }

            Parallel.ForEach(history, pair =>
            {
                var controlTrace = new TreeRayTrace(0, 0);
                var subjectTrace = new TreeRayTrace(0, 0);
                foreach (var candidate in pair.Subjects)
                foreach (var ray in rays)
                foreach (var query in Enum.GetValues<RayQuery>())
                foreach (int cap in new[] { 0, depth - 2, depth })
                foreach (int work in new[] { 0, 3, 27, int.MaxValue })
                {
                    var expected = TreeRayTraversal.Query(pair.Control, ray, query, cap, work, controlTrace);
                    Check.Equal(expected, TreeRayTraversal.Query(candidate, ray, query, cap, work, subjectTrace, Combined));
                    Check.Equal(controlTrace.RootTests, subjectTrace.RootTests);
                    Check.Equal(controlTrace.ChildTests, subjectTrace.ChildTests);
                }
            });

            void Edit(LabEdit[] edits)
            {
                reference.Apply(edits);
                foreach (var world in worlds)
                foreach (var edit in edits)
                    switch (edit.Kind)
                    {
                        case LabEditKind.NonresidentBrick: world.SetNonresident(edit.Position); break;
                        case LabEditKind.EmptyBrick: world.SetBrick(edit.Position, default); break;
                        default: world.SetCell(edit.Position, edit.Kind == LabEditKind.Occupy); break;
                    }
            }
        }
    }

    public static void RetirementAndUnsupported()
    {
        var lattice = new DomainLattice(7, 7, 7, 7);
        foreach (var pages in new[] { TreePageMode.TwoLevels, TreePageMode.ParentPackedPoints, TreePageMode.ParentHybridSingle })
            Check.Throws<ArgumentException>(() => new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: pages, compress: true));
        foreach (bool compress in new[] { false, true })
        {
            var (world, root, index) = Retire(lattice, compress);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            Check.Equal(false, root.IsAlive);
            Check.Equal(false, index.IsAlive);
            Check.Equal(0, world.Published.Memory.Roots);
            GC.KeepAlive(world);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (HierarchicalBrickGrid World, WeakReference Root, WeakReference Index) Retire(DomainLattice lattice, bool compress)
    {
        var world = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, incremental: true,
            pages: compress ? TreePageMode.None : TreePageMode.ParentHybridSingle, directory: RootDirectoryMode.Hash256,
            compress: compress, acceleration: RootAccelerationMode.SpatialMidpoint);
        world.SetCell(default, true);
        var held = world.Publish();
        Check.Equal(true, held.TryGetSibling(default, out var root));
        Span<SpatialRegion> regions = stackalloc SpatialRegion[64];
        var inspected = held.Inspect(new GridBounds(default, new(4, 4, 4)), lattice.MaxDepth, false, false, regions);
        Check.Equal(false, inspected.Truncated);
        Check.Equal(SpatialRegionKind.Terminal, regions[inspected.Count - 1].Kind);
        world.SetCell(default, false);
        world.Publish();
        Check.Equal(PointOccupancy.Occupied, held.GetCell(default));
        return (world, new WeakReference(root), new WeakReference(held.Accelerator));
    }
}
