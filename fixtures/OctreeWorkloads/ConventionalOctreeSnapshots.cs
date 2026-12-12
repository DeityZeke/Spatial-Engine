namespace SpatialLab;

internal sealed partial class ConventionalOccupancy
{
    internal sealed class View
    {
        // The reference uses the conventional node, homogeneous sentinels and ray walker.
        // Only the writer's path copies and directory transaction are new.
        internal sealed class Writer(DomainLattice lattice)
        {
            private readonly Dictionary<GridPoint, Node?> _pending = [];
            private View _published = View.Empty(lattice);
            public View Published => Volatile.Read(ref _published);
            public void Set(VoxelPatch patch)
            {
                var address = lattice.ResolveFinest(patch.Min, lattice.MaxDepth - patch.Shift);
                var min = lattice.GetFinestBounds(address).Min;
                var prior = Published.Root(address.Root);
                var current = _pending.TryGetValue(address.Root, out var staged) ? staged : prior;
                var replacement = patch.State switch
                {
                    PointOccupancy.Empty => default,
                    PointOccupancy.Nonresident => Unavailable.Entry,
                    PointOccupancy.Occupied => Full.Entry,
                    _ => throw new ArgumentOutOfRangeException(nameof(patch))
                };
                int shift = patch.Shift;
                if (shift == 0)
                {
                    var entry = View.At(current, min, lattice.MaxDepth, 2)?.Entry ?? default;
                    if (entry.Nonresident)
                        throw new InvalidOperationException("Load unavailable coverage before editing a cell.");
                    int slot = BrickCoordinates.LocalIndex(min);
                    replacement = BrickEntry.FromBlock(patch.State switch
                    {
                        PointOccupancy.Empty => entry.Block.WithoutOccupied(slot),
                        PointOccupancy.Occupied => entry.Block.WithOccupied(slot),
                        _ => throw new ArgumentException("Use a whole brick for unavailable coverage.", nameof(patch))
                    });
                    shift = 2;
                }
                ArgumentOutOfRangeException.ThrowIfLessThan(shift, 2);
                var next = ReplacePath(current, min, lattice.MaxDepth, shift, replacement);
                if (SameTree(prior, next))
                    _pending.Remove(address.Root);
                else
                    _pending[address.Root] = next;
            }
            public View Publish()
            {
                var before = Published;
                if (_pending.Count == 0)
                    return before;
                var next = before.Apply(_pending);
                _pending.Clear();
                Volatile.Write(ref _published, next);
                return next;
            }
            private static Node? ReplacePath(Node? node, GridPoint position, int shift, int target, BrickEntry entry)
            {
                if (shift == target)
                {
                    if (node is not null && node.Children is null && node.Entry == entry)
                        return node;
                    return entry.Kind == BrickKind.Empty ? null : entry.Nonresident ? Unavailable
                        : entry.Block.IsFull ? Full : new(entry);
                }
                int rank = TreeCoordinates.Key(position, shift - 1, 1);
                var children = node?.Children;
                var child = children is null ? node : children[rank];
                var next = ReplacePath(child, position, shift - 1, target, entry);
                if (ReferenceEquals(child, next))
                    return node;
                var copy = children is null ? new Node?[8] : (Node?[])children.Clone();
                if (children is null && node is not null)
                    Array.Fill(copy, node);
                copy[rank] = next;
                var first = copy[0];
                return (first is null || first == Full || first == Unavailable) && AllSame(copy, first)
                    ? first : new Node { Children = copy };
            }
            private static bool SameTree(Node? a, Node? b)
            {
                if (ReferenceEquals(a, b))
                    return true;
                if (a is null || b is null)
                    return false;
                if (a.Children is not { } left)
                    return b.Children is null && a.Entry == b.Entry;
                if (b.Children is not { } right)
                    return false;
                for (int i = 0; i < 8; i++)
                    if (!SameTree(left[i], right[i]))
                        return false;
                return true;
            }
        }

        private const int Partitions = 256;
        private readonly DomainLattice _lattice;
        private readonly Shard?[] _parts;
        private readonly GridBounds _bounds;
        public long Revision { get; }
        public int RootCount { get; }
        public int CopiedEntries { get; }
        public int TouchedPartitions { get; }

        private View(DomainLattice lattice, Shard?[] parts, long revision, int roots, GridBounds bounds, int copied, int touched)
        {
            _lattice = lattice;
            _parts = parts;
            Revision = revision;
            RootCount = roots;
            _bounds = bounds;
            CopiedEntries = copied;
            TouchedPartitions = touched;
        }

        public static View Empty(DomainLattice lattice) => new(lattice, new Shard?[Partitions], 0, 0, BrickCoordinates.EmptyBounds, 0, 0);
        private static int Part(GridPoint key) => RootPartitioning.Index(key, 0, Partitions - 1);
        private Node? Root(GridPoint key) => _parts[Part(key)]?.Entries.GetValueOrDefault(key);
        internal object? PartitionIdentity(GridPoint key) => _parts[Part(key)];

        private View Apply(Dictionary<GridPoint, Node?> edited)
        {
            var next = (Shard?[])_parts.Clone();
            var copied = new Dictionary<int, Dictionary<GridPoint, Node>>();
            int entriesCopied = 0, count = RootCount;
            var membershipChanged = new HashSet<int>();
            foreach (var (key, value) in edited)
            {
                int index = Part(key);
                if (!copied.TryGetValue(index, out var entries))
                {
                    var previous = _parts[index]?.Entries;
                    entries = previous is null ? [] : new(previous);
                    entriesCopied += previous?.Count ?? 0;
                    copied.Add(index, entries);
                }
                if (value is null)
                {
                    if (entries.Remove(key))
                    {
                        count--;
                        membershipChanged.Add(index);
                    }
                }
                else
                {
                    if (!entries.ContainsKey(key))
                    {
                        count++;
                        membershipChanged.Add(index);
                    }
                    entries[key] = value;
                }
            }
            bool changedExtent = false;
            foreach (var (index, entries) in copied)
            {
                var prior = _parts[index];
                // Segment replacement with unchanged membership can reuse the nominal extent.
                var bounds = prior is not null && !membershipChanged.Contains(index)
                    ? prior.Bounds : BoundsOf(entries.Keys);
                next[index] = entries.Count == 0 ? null : new(entries, bounds);
                changedExtent |= prior is null || prior.Bounds != bounds;
            }

            var extent = _bounds;
            if (changedExtent)
            {
                extent = BrickCoordinates.EmptyBounds;
                foreach (var shard in next)
                    if (shard is not null)
                        extent = BrickCoordinates.Union(extent, shard.Bounds);
            }
            return new(_lattice, next, checked(Revision + 1), count, extent, entriesCopied, copied.Count);
        }

        private GridBounds BoundsOf(Dictionary<GridPoint, Node>.KeyCollection keys)
        {
            var bounds = BrickCoordinates.EmptyBounds;
            int depth = _lattice.MaxDepth;
            foreach (var key in keys)
                bounds = BrickCoordinates.Union(bounds, TreeCoordinates.Box(TreeCoordinates.RootMin(key, depth), 1L << depth));
            return bounds;
        }

        private static Node? At(Node? node, GridPoint cell, int shift, int target)
        {
            while (shift > target && node?.Children is { } slots)
                node = slots[TreeCoordinates.Key(cell, --shift, 1)];
            return node;
        }

        public PointOccupancy GetCell(GridPoint cell)
        {
            int depth = _lattice.MaxDepth;
            var entry = At(Root(TreeCoordinates.RootOf(cell, depth)), cell, depth, 2)?.Entry ?? default;
            return entry.Nonresident ? PointOccupancy.Nonresident : entry.Block.IsOccupied(BrickCoordinates.LocalIndex(cell))
                ? PointOccupancy.Occupied : PointOccupancy.Empty;
        }

        public RegionOccupancy Classify(CellAddress address)
        {
            int shift = _lattice.MaxDepth - address.Depth;
            var min = _lattice.GetFinestBounds(address).Min;
            var node = At(Root(address.Root), min, _lattice.MaxDepth, Math.Max(shift, 2));
            if (shift >= 2)
                return ConventionalOccupancy.Classify(node);
            if (node is null || node.Entry.Nonresident)
                return node is null ? RegionOccupancy.Empty : RegionOccupancy.Unresolved;
            ulong mask = UniformTerminal.Mask(min, shift);
            ulong selected = mask & node.Entry.Block.Mask;
            return selected == 0 ? RegionOccupancy.Empty : selected == mask ? RegionOccupancy.Full : RegionOccupancy.Mixed;
        }

        public BrickRayResult Query(VoxelRay ray, RayQuery query, OctreeRayWork? work = null)
        {
            BrickRayTraversal.ValidateRay(ray);
            if (RootCount == 0 || !CellRayStepper.Clip(ray, _bounds, out var range))
                return new(RayProof.Miss, QueryStop.Complete);
            int depth = _lattice.MaxDepth;
            var stepper = new CellRayStepper(ray, _bounds, depth, range);
            var state = new Cast(ray, query, work);
            while (stepper.MoveNext(out var key, out var interval))
            {
                if (work is not null) work.RootTests++;
                if (Root(key) is { } root && Visit(root, TreeCoordinates.RootMin(key, depth), depth, interval, ref state))
                    return state.Result;
            }
            return state.Gap ? new(RayProof.Unresolved, QueryStop.Nonresident) : new(RayProof.Miss, QueryStop.Complete);
        }

        public long Account(HashSet<object> seen)
        {
            long bytes = 0;
            if (!seen.Add(this))
                return bytes;
            bytes += 104 + 24 + 8 * _parts.Length;
            foreach (var shard in _parts)
            {
                if (shard is null || !seen.Add(shard))
                    continue;
                bytes += 200 + 44L * shard.Entries.Capacity;
                foreach (var root in shard.Entries.Values)
                    Count(root);
            }
            return bytes;

            void Count(Node node)
            {
                if (!seen.Add(node))
                    return;
                bytes += 40;
                if (node.Children is not { } children)
                    return;
                bytes += 88;
                foreach (var child in children)
                    if (child is not null)
                        Count(child);
            }
        }

        private sealed record Shard(Dictionary<GridPoint, Node> Entries, GridBounds Bounds);
    }
}
