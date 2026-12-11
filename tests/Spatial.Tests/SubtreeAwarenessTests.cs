using System.Runtime.CompilerServices;
using SpatialLab;

internal static class SubtreeAwarenessTests
{
    public static void PropagationAndHistory()
    {
        Check.Equal(Unsafe.SizeOf<SiblingNode>(), Unsafe.SizeOf<MixedSiblingNode>());
        var lattice = SubtreeFixture.Lattice();
        foreach (var mode in new[] { TreePageMode.UpperCompressedPages, TreePageMode.ParentCompressed, TreePageMode.ParentCompressedSingle })
        foreach (var awareness in new[] { CompressionAwareness.Track, CompressionAwareness.Handoff })
        {
            bool pages = mode == TreePageMode.UpperCompressedPages;
            var directory = awareness == CompressionAwareness.Track ? RootDirectoryMode.Flat : RootDirectoryMode.Hash256;
            var candidate = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: mode, directory: directory,
                directColumnRoots: !pages, awareness: awareness);
            var control = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: mode, directory: directory, directColumnRoots: !pages);
            var plain = SubtreeFixture.Edits(PrefixDistribution.None);
            GridPoint Shift(GridPoint p) => p with { X = p.X - (1 << SubtreeFixture.Depth) };
            foreach (var edit in plain)
                Put(Shift(edit.Position), true);
            var (ordinary, ordinaryControl) = Publish();
            Check.Equal(0, Inspect(ordinary));
            Check.Equal(false, ordinary.Memory.CompressedPaths != 0);
            var far = Shift(SubtreeFixture.Head(15));
            var retainedSibling = GroupAt(ordinary, far);
            var exception = Shift(SubtreeFixture.Exception(0));
            Put(exception, true);
            var (mixed, mixedControl) = Publish();
            Check.Equal(true, Inspect(mixed) > 0);
            Check.Equal(retainedSibling, GroupAt(mixed, far));
            Check.Equal(PointOccupancy.Empty, ordinary.GetCell(exception));
            Check.Equal(PointOccupancy.Occupied, mixed.GetCell(exception));

            var gap = exception with { X = exception.X + 8 };
            var gapBrick = BrickCoordinates.OfCell(gap);
            foreach (var writer in new[] { candidate, control })
                writer.SetNonresident(gapBrick);
            var (occupiedAndGap, gapControl) = Publish();
            Check.Equal(true, Inspect(occupiedAndGap) > 0);
            Check.Equal(PointOccupancy.Nonresident, occupiedAndGap.GetCell(gap));
            var rays = new[]
            {
                new VoxelRay(new(far.X - .5, far.Y + .5, .5), new(1, 0, 0), 30),
                new VoxelRay(new(exception.X - 1, exception.Y + .5, exception.Z + .5), new(1, 0, 0), 100),
                new VoxelRay(new(gap.X + 1.5, gap.Y + .5, gap.Z + .5), new(-1, 0, 0), 160),
                new VoxelRay(new(far.X + .5, far.Y + .5, .5), new(1, 1, 1), 8),
                new VoxelRay(new(far.X + .5, far.Y + 2.5, .5), new(1, 0, 0), 300)
            };
            var a = new TreeRayTrace(0, 0, expandUniformAny: false);
            var b = new TreeRayTrace(0, 0, expandUniformAny: false);
            var unresolved = TreeRayTraversal.Query(occupiedAndGap, rays[2], RayQuery.Closest);
            Check.Equal(QueryStop.Nonresident, unresolved.Stop);
            Check.Equal<GridPoint?>(exception, unresolved.Candidate?.Cell);
            foreach (var ray in rays)
            foreach (var query in Enum.GetValues<RayQuery>())
            foreach (int cap in new[] { 0, 2, 3, 4, 5, 6, 8, 10, 11, 12 })
            foreach (int budget in new[] { 0, 1, 2, 3, 4, 5, 7, int.MaxValue })
            {
                Check.Equal(TreeRayTraversal.Query(gapControl, ray, query, cap, budget, a),
                    TreeRayTraversal.Query(occupiedAndGap, ray, query, cap, budget, b));
                Check.Equal(a.RootTests, b.RootTests);
                Check.Equal(a.ChildTests, b.ChildTests);
                Check.Equal(a.ReplayedPathSteps, b.ReplayedPathSteps);
                foreach (var point in new[] { far, gap, exception })
                {
                    var address = lattice.ResolveFinest(point, cap);
                    Check.Equal(gapControl.Classify(address, cap, budget), occupiedAndGap.Classify(address, cap, budget));
                }
            }
            TreeRayTraversal.Query(occupiedAndGap, rays[0], RayQuery.Closest, trace: b);
            Check.Equal(pages && awareness == CompressionAwareness.Handoff, b.SubtreeHandoffs > 0);
            foreach (var edit in plain)
            {
                var point = Shift(edit.Position);
                Check.Equal(ordinaryControl.GetCell(point), ordinary.GetCell(point));
                Check.Equal(gapControl.GetCell(point), occupiedAndGap.GetCell(point));
            }
            var side = exception with { X = exception.X + 64 };
            Put(side, true);
            var (split, _) = Publish();
            Inspect(split);
            Put(side, false);
            var (merged, _) = Publish();
            Check.Equal(Inspect(occupiedAndGap), Inspect(merged));
            Put(side, true);
            Put(side, false);
            Check.Equal(true, ReferenceEquals(merged, candidate.Publish()));
            control.Publish();

            Parallel.Invoke(
                () => { for (int i = 0; i < 16; i++) Check.Equal(mixedControl.GetCell(exception), mixed.GetCell(exception)); },
                () =>
                {
                    Put(exception, false);
                    foreach (var writer in new[] { candidate, control })
                        writer.SetBrick(gapBrick, default);
                    var (cleared, _) = Publish();
                    Check.Equal(0, Inspect(cleared));
                    Check.Equal(retainedSibling, GroupAt(cleared, far));
                    foreach (var edit in plain)
                        Put(Shift(edit.Position), false);
                    Check.Equal(0, Publish().Candidate.Memory.Roots);
                });
            Check.Equal(PointOccupancy.Occupied, mixed.GetCell(exception));
            Check.Equal(PointOccupancy.Nonresident, occupiedAndGap.GetCell(gap));

            void Put(GridPoint point, bool occupied)
            {
                candidate.SetCell(point, occupied);
                control.SetCell(point, occupied);
            }
            (TreeSnapshot Candidate, TreeSnapshot Control) Publish() => (candidate.Publish(), control.Publish());
        }
        foreach (var mode in new[] { TreePageMode.ParentCompressedSingle, TreePageMode.UpperCompressedPages })
        {
            var full = new HierarchicalBrickGrid(new(4, 4, 4, 4), TreeLayout.Wide64, pages: mode, awareness: CompressionAwareness.Handoff);
            for (int rank = 0; rank < 64; rank++)
                full.SetBrick(TreeCoordinates.ChildMin(default, rank, 0), new(ulong.MaxValue));
            var view = full.Publish();
            Check.Equal(true, view.TryGetSibling(default, out var root));
            Check.Equal(ulong.MaxValue, root.Cursor.Branch(0).Presence);
            Check.Equal(ulong.MaxValue, root.Cursor.Branch(0).Full);
            Check.Equal(PointOccupancy.Occupied, view.GetCell(new(15, 15, 15)));
            Check.Equal(0, Inspect(view));
        }
        Check.Throws<ArgumentException>(() => new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, awareness: CompressionAwareness.Handoff));
        Check.Throws<ArgumentOutOfRangeException>(() => new HierarchicalBrickGrid(lattice, TreeLayout.Wide64,
            pages: TreePageMode.UpperCompressedPages, awareness: (CompressionAwareness)42));
    }

    public static void Reclamation()
    {
        foreach (var mode in new[] { TreePageMode.UpperCompressedPages, TreePageMode.ParentCompressedSingle })
        foreach (int depth in new[] { 29, 30 })
        {
            var (writer, group) = Retire(mode, depth);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            Check.Equal(false, group.IsAlive);
            GC.KeepAlive(writer);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (HierarchicalBrickGrid, WeakReference) Retire(TreePageMode mode, int depth)
    {
        var writer = new HierarchicalBrickGrid(new(depth, depth, depth, depth), TreeLayout.Wide64, pages: mode,
            awareness: CompressionAwareness.Handoff);
        writer.SetCell(default, true);
        var view = writer.Publish();
        Check.Equal(true, view.TryGetSibling(default, out var root));
        Check.Equal(1, Inspect(view));
        var ray = new VoxelRay(new(-2, .5, .5), new(1, 0, 0), 4);
        Check.Equal<GridPoint?>(new GridPoint(), TreeRayTraversal.Query(view, ray, RayQuery.Closest).Candidate?.Cell);
        var held = new WeakReference(root.Group);
        writer.SetCell(default, false);
        Check.Equal(0, writer.Publish().Memory.Roots);
        Check.Equal(PointOccupancy.Occupied, view.GetCell(default));
        return (writer, held);
    }

    private static int Inspect(TreeSnapshot view)
    {
        var roots = view.PartitionedSiblings?.Entries() ?? view.SiblingRoots!;
        int total = roots.Sum(pair => InspectGroup(pair.Value.Group, view.Pages == TreePageMode.UpperCompressedPages));
        Check.Equal(view.Memory.CompressedPaths, total);
        return total;
    }

    private static int InspectGroup(object group, bool pages)
    {
        int count = group switch
        {
            SiblingNode[] array => array.Sum(InspectRow),
            MixedSiblingNode[] array => array.Sum(row => InspectRow(row.Row)),
            ParentColumns columns => Enumerable.Range(0, columns.Count).Sum(rank => InspectRow(
                columns is PathColumns paths ? paths.ReadSlot(rank) : columns.Read(rank))),
            TreePage or ulong[] or BrickEntry[] or SingleResidentTerminal => 0,
            _ => throw new InvalidOperationException("Unexpected published group.")
        };
        if (pages && group is SiblingNode[] or MixedSiblingNode[])
            Check.Equal(count != 0, group is MixedSiblingNode[]);
        if (group is ParentColumns record)
            Check.Equal(count != 0, record.ContainsCompression);
        return count;

        int InspectRow(SiblingNode row) => (PathPrefix.IsEncoded(row) ? 1 : 0) + InspectGroup(row.Children, pages);
    }

    private static object GroupAt(TreeSnapshot view, GridPoint point)
    {
        var brick = BrickCoordinates.OfCell(point);
        Check.Equal(true, view.TryGetSibling(TreeCoordinates.RootOf(brick, view.BrickDepth), out var root));
        var node = UpperPageGroups.Read(root.Group, 0);
        int key = TreeCoordinates.Key(brick, view.BrickDepth - 2, 2);
        int rank = TreeReadStorage.Rank(node.Presence, 1UL << key);
        return node.Children is ParentColumns columns ? columns.ReadLink(rank) : UpperPageGroups.Read((Array)node.Children, rank).Children;
    }
}
