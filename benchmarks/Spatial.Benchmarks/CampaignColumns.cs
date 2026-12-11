using System.Numerics;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private readonly record struct MaskGroup(object Backing, int Offset)
    {
        public (ulong Presence, ulong Full) Read(int rank) => Backing switch
        {
            ParentColumns columns => Pair(columns.Read(rank)),
            SiblingNode[] nodes => Pair(nodes[rank]),
            TreePage page => (page.BranchPresence[rank], page.BranchFull[rank]),
            PackedTreeRoot root => (root.Nodes[Offset + rank].Presence, root.Nodes[Offset + rank].Full),
            _ => throw new InvalidOperationException("Missing mask group.")
        };

        public (ulong Presence, ulong Full) ReadFields(int rank) => Backing is ParentColumns columns
            ? (columns.ReadPresence(rank), columns.ReadFull(rank)) : Read(rank);

        private static (ulong, ulong) Pair(SiblingNode node) => (node.Presence, node.Full);

        public int Scan(int count, bool both, bool direct = false)
        {
            if (direct && Backing is ParentColumns prepared)
                return prepared.CountPreparedMasks(both);
            ReadOnlySpan<ulong> presence = Backing switch
            {
                ParentColumns column => column.Presence,
                TreePage page => page.BranchPresence,
                _ => default
            };
            int sum = 0;
            if (presence.IsEmpty)
            {
                for (int i = 0; i < count; i++)
                {
                    var row = Read(i);
                    sum += BitOperations.PopCount(row.Presence);
                    if (both)
                        sum += BitOperations.PopCount(row.Full);
                }
                return sum;
            }
            foreach (ulong mask in presence)
                sum += BitOperations.PopCount(mask);
            if (both)
            {
                ReadOnlySpan<ulong> full = Backing is ParentColumns columns ? columns.Full : ((TreePage)Backing).BranchFull;
                foreach (ulong mask in full)
                    sum += BitOperations.PopCount(mask);
            }
            return sum;
        }
    }

    private void ParentRecordScans()
    {
        int step = backend == ComparedBackend.Octree ? 1 : 2;
        int fanout = 1 << (3 * step), depth = 2 + 2 * step, width = 1 << depth;
        bool fields = ParentColumnWriter.UsesFieldTraversal(pages);
        var lattice = new DomainLattice(depth, depth, depth, depth);
        foreach (int roots in new[] { 1, 256 })
        foreach (int count in new[] { 1, 2, fanout / 2, fanout }.Distinct())
        {
            long baseline = GC.GetTotalMemory(true);
            var writer = World(lattice);
            for (int root = 0; root < roots; root++)
            for (int slot = 0; slot < count; slot++)
            {
                var local = TreeCoordinates.ChildMin(default, slot * 13 % fanout, step);
                var brick = local with { X = local.X + root * (width / 4) };
                writer.SetBrick(brick, new SpatialBlock64(ulong.MaxValue));
                writer.SetBrick(brick with { X = brick.X + 1 }, new SpatialBlock64((slot & 1) == 0 ? 1UL : 5UL));
            }
            var snapshot = writer.Publish();
            var tree = snapshot.Tree!;
            var rows = new MaskGroup[roots];
            for (int root = 0; root < roots; root++)
            {
                var key = new GridPoint(root, 0, 0);
                if (tree.PackedRoots is { } directory && directory.TryGetValue(key, out var packed))
                    rows[root] = new(packed, packed.Nodes[0].ChildBase);
                else
                {
                    Check(tree.TryGetSibling(key, out var sibling), "parent group exists");
                    rows[root] = new(sibling.Cursor.Branch(0).Children, 0);
                }
            }
            var memory = Memory(snapshot, baseline);
            int last = roots - 1;
            int[] slots = Enumerable.Range(0, count).Select(slot => slot * 13 % fanout).Order().ToArray();
            for (int i = 0; i < roots; i++)
                Check(rows[i].Scan(count, true, fields) == 3 * count, "mask columns");
            Measure($"branch-random-r{roots}", count, 32768, i =>
            {
                var group = rows[(int)((uint)i * 2654435761u) & last];
                int rank = (int)((uint)i * 37u % (uint)count);
                var item = fields ? group.ReadFields(rank) : group.Read(rank);
                return item.Presence ^ item.Full;
            }, new { Roots = roots, Children = count, Possible = fanout }, memory);
            Measure($"mask-one-r{roots}", count, 8192, i => (ulong)rows[i & last].Scan(count, both: false, fields),
                new { Roots = roots, Children = count, Possible = fanout });
            Measure($"mask-two-r{roots}", count, 8192, i => (ulong)rows[i & last].Scan(count, both: true, fields),
                new { Roots = roots, Children = count, Possible = fanout });
            foreach (bool shuffled in new[] { false, true })
                Measure($"terminal-{(shuffled ? "random" : "sequence")}-r{roots}", count, 32768, i =>
                {
                    var brick = TreeCoordinates.ChildMin(default, slots[shuffled ? (int)((uint)i * 37u % (uint)count) : i % count], step);
                    var cell = BrickCoordinates.MinCell(brick with { X = brick.X + (i & last) * (width / 4) + 1 });
                    return (ulong)snapshot.GetCell(cell with { X = cell.X + ((i >> 4) & 1) });
                });
        }
    }

    private void ParentRecordWorkloads()
    {
        const int depth = 6, width = 64;
        var lattice = new DomainLattice(depth, depth, depth, depth);
        foreach (string fixture in new[] { "tunnel", "cavity" })
        {
            long baseline = GC.GetTotalMemory(true);
            var writer = World(lattice);
            for (int z = 0; z < 16; z++)
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                writer.SetBrick(new GridPoint(x, y, z), new SpatialBlock64(ulong.MaxValue));
            writer.Publish();
            VoxelRay[] rays = [Ray(-1, .5, .5, width + 2), Ray(-1, 3.5, .5, width + 2), Ray(31.25, .5, .5, 8),
                new(new(-1, .5, .5), new(1, .125, 0), width + 2)];
            foreach (int queries in new[] { 0, 128 })
            {
                var memory = Memory(writer.Published, baseline);
                Measure($"{fixture}-complete", queries, 16, iteration =>
                {
                    bool refill = (iteration & 1) != 0;
                    if (fixture == "tunnel")
                        for (int x = 0; x < width; x++)
                            writer.SetCell(new GridPoint(x, 0, 0), refill);
                    else
                        for (int x = 6; x < 8; x++)
                        for (int y = 0; y < 2; y++)
                        for (int z = 0; z < 2; z++)
                            writer.SetBrick(new GridPoint(x, y, z), new SpatialBlock64(refill ? ulong.MaxValue : 0));
                    var view = writer.Publish();
                    ulong hash = (ulong)view.OccupiedVoxels;
                    for (int i = 0; i < queries; i++)
                        hash = Mix(hash, Hash(view.Query(rays[i & 3], RayQuery.Closest, rayOptions)));
                    return hash;
                }, new { RaysPerPublication = queries }, memory);
            }
            if (fixture == "tunnel" && backend == ComparedBackend.Octree && incremental && !compress
                && (pages == TreePageMode.None || ParentColumnWriter.Enabled(pages)))
            {
                var current = new AggregateView(writer.Published.Tree!);
                var reader = new AggregateReader(AggregateIdentity.Backing, 8192);
                var address = new CellAddress(default, default, 0);
                var original = reader.Read(current, address, AggregateKind.Moments, out _);
                writer.SetCell(default, false);
                var changed = new AggregateView(writer.Publish().Tree!);
                var check = reader.Read(changed, address, AggregateKind.Moments, out var work);
                Check(check.Occupied + 1 == original.Occupied && work.ChildHits > 0, "column aggregate identity");
                Measure("aggregate-shared-child", 1, 4096, i =>
                    (ulong)reader.Read(changed, address, AggregateKind.Moments, out _).Occupied, work: new
                    {
                        work.ChildHits, work.Computations, work.Checks, work.Evictions, reader.Storage.Bytes
                    });
            }
        }
        {
            long baseline = GC.GetTotalMemory(true);
            var sparse = World(lattice);
            const int roots = 4096;
            for (int i = 0; i < roots; i++)
                sparse.SetBrick(new GridPoint((i - roots / 2) * 16L, 0, 0), new SpatialBlock64(1));
            var view = sparse.Publish();
            Measure("sparse-root-point", roots, 32768,
                i => (ulong)view.GetCell(new GridPoint(((i & (roots - 1)) - roots / 2) * 64L, 0, 0)),
                memory: Memory(view, baseline));
        }
        var retained = MakeEditFixture("scattered", 16);
        foreach (int count in new[] { 2, 8 })
            MeasureEdits(retained, count, 0, count, 16, "column-held");
    }
}
