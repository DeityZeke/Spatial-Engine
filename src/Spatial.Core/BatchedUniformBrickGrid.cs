using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal record struct UniformBatchWork
{
    public long Authored, Redundant, Superseded, RepaintedCells, DirtyBranches, DirtyTerminals;
    public long ChangedFootprints, RestoredTerminals, ReusedChildren, Summaries;
    public int StagedNodes, ScratchGrowths, RootsChanged;
    public long PeakScratchBytes, RetainedScratchBytes;
    public UniformEditWork Writes;
}

// Standalone diagnostic pass. Resolve is inclusive of the three recorded subphases.
internal sealed class UniformResolveTrace
{
    public long ResolveTicks, TerminalTicks, CondenseTicks, SummaryTicks, ReconstructTicks, DirectoryTicks;
    public long DirectoryCopyTicks, RootReplaceTicks, SnapshotReductionTicks, SnapshotConstructionTicks, DirectoryRootsInspected;
}

/// <summary>Single-writer ordered staging. Only immutable coverage reaches the snapshot.</summary>
internal sealed class BatchedUniformBrickGrid
{
    // Very large batches use temporary capacity. Keep only small arenas between publications.
    private const int RetainedNodes = 1024;
    private const int RetainedRoots = 256;
    private static readonly Dictionary<GridPoint, int> EmptyRoots = [];
    private Dictionary<GridPoint, int> _roots = EmptyRoots;
    private Node[] _nodes = [];
    private int _used;
    private readonly bool _reuseScratch;
    private readonly bool _maskSummaries;
    private UniformSnapshot _published;
    private UniformBatchWork _work;

    [InlineArray(8)]
    private struct ChildIndices { private int _first; }

    [InlineArray(8)]
    private struct ChildValues { private Coverage _first; }

    private struct Node
    {
        public Coverage Seed;
        public ChildIndices Children;
        public UniformWords Words;
        public ulong Edited;
        public long LiveEdits;
        public byte ChildMask;
    }

    public BatchedUniformBrickGrid(DomainLattice lattice, UniformLayout layout, bool reuseScratch = true, bool maskSummaries = false,
        UniformBacking backing = UniformBacking.Slots, bool directPoints = false, RootDirectoryMode directory = RootDirectoryMode.Flat)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(lattice.MaxDepth, 2, nameof(lattice));
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)layout, (uint)UniformLayout.Overlay);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)backing, (uint)UniformBacking.PackedTerminals);
        if (directPoints && backing == UniformBacking.Slots)
            throw new ArgumentException("Direct compact points require compact native backing.", nameof(directPoints));
        _published = directory switch
        {
            RootDirectoryMode.Flat => new(lattice, layout, new Dictionary<GridPoint, Coverage>(), 0, default, backing, directPoints),
            RootDirectoryMode.Hash64 or RootDirectoryMode.Hash256 => new(lattice, layout, new UniformRootDirectory(directory), 0, default, backing, directPoints),
            _ => throw new ArgumentOutOfRangeException(nameof(directory), "Grouped native authority supports Flat, Hash64 and Hash256.")
        };
        _reuseScratch = reuseScratch;
        _maskSummaries = maskSummaries;
    }

    public UniformSnapshot Published => Volatile.Read(ref _published);
    public UniformBatchWork LastBatch { get; private set; }
    public UniformResolveTrace? Trace { get; set; }
    public long ScratchBytes => (long)_nodes.Length * Unsafe.SizeOf<Node>() + 44L * _roots.Capacity;
    public UniformBatchWork Pending => _work with { StagedNodes = _used, PeakScratchBytes = ScratchBytes };

    internal void Discard()
    {
        ReleaseScratch();
        _work = default;
    }

    public void SetRegion(CellAddress address, CoverageKind kind)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)kind, (uint)CoverageKind.Unavailable);
        var lattice = Published.Lattice;
        var cell = lattice.GetFinestBounds(address).Min;
        Stage(address.Root, cell, lattice.MaxDepth - address.Depth, kind);
    }

    public void SetBrick(GridPoint brick, SpatialBlock64 block)
    {
        BrickCoordinates.ValidateBrick(brick);
        var cell = BrickCoordinates.MinCell(brick);
        var root = TreeCoordinates.RootOf(cell, Published.Lattice.MaxDepth);
        Stage(root, cell, 2, CoverageKind.Mixed, block.Mask);
    }

    public void SetCell(GridPoint cell, bool occupied)
    {
        BrickCoordinates.ValidateCell(cell);
        int shift = Published.Lattice.MaxDepth;
        var root = TreeCoordinates.RootOf(cell, shift);
        if (StagedCell(root, cell, shift) == PointOccupancy.Nonresident)
            throw new InvalidOperationException("Assign authoritative coverage before editing an unavailable cell.");
        Stage(root, cell, 0, occupied ? CoverageKind.Full : CoverageKind.Empty);
    }

    public PointOccupancy GetStagedCell(GridPoint cell)
    {
        BrickCoordinates.ValidateCell(cell);
        int shift = Published.Lattice.MaxDepth;
        return StagedCell(TreeCoordinates.RootOf(cell, shift), cell, shift);
    }

    private PointOccupancy StagedCell(GridPoint root, GridPoint cell, int shift)
    {
        if (!_roots.TryGetValue(root, out int index))
            return Published.ReadCell(Published.Root(root), cell, shift);
        while (shift > 2)
        {
            ref readonly var node = ref _nodes[index];
            int key = TreeCoordinates.Key(cell, --shift, 1);
            if ((node.ChildMask & (1 << key)) == 0)
                return Published.ReadCell(Child(node.Seed, key), cell, shift);
            index = node.Children[key];
        }
        return _nodes[index].Words.Cell(cell);
    }

    private static Coverage Child(Coverage coverage, int key) =>
        new UniformBranchView(coverage).Child(key);

    private int Allocate(Coverage seed, int shift)
    {
        int index = _used++;
        _nodes[index] = new Node { Seed = seed, Words = shift == 2 ? UniformWords.From(seed) : default };
        return index;
    }

    private void Stage(GridPoint root, GridPoint cell, int targetShift, CoverageKind kind, ulong occupied = 0)
    {
        var before = Published;
        int shift = before.Lattice.MaxDepth;
        bool hasRoot = _roots.TryGetValue(root, out int index);
        var original = hasRoot ? default : before.Root(root);
        if (!hasRoot && original.Data is null && original.Kind == kind)
        {
            _work.Authored++;
            _work.Redundant++;
            return;
        }
        // Reserve a full additional path before changing reachable staging state.
        int maximum = checked(_used + shift - Math.Max(targetShift, 2) + 1);
        if (maximum > _nodes.Length)
        {
            int capacity = (int)Math.Min(Array.MaxLength, Math.Max(8L, Math.Max(maximum, 2L * _nodes.Length)));
            if (capacity < maximum)
                throw new OutOfMemoryException();
            Array.Resize(ref _nodes, capacity);
            _work.ScratchGrowths++;
        }
        if (!hasRoot)
        {
            if (ReferenceEquals(_roots, EmptyRoots))
                _roots = [];
            _roots.EnsureCapacity(checked(_roots.Count + 1));
            index = Allocate(original, shift);
            _roots.Add(root, index);
        }
        _work.Authored++;
        Rewrite(index, shift, cell, targetShift, kind, occupied);
    }

    private long Rewrite(int index, int shift, GridPoint cell, int targetShift, CoverageKind kind, ulong occupied)
    {
        ref var node = ref _nodes[index];
        if (shift == 2)
        {
            ulong mask = UniformTerminal.Mask(cell, targetShift);
            var next = kind == CoverageKind.Mixed ? new UniformWords(occupied, 0) : node.Words.Paint(mask, kind);
            if (node.Words == next)
            {
                _work.Redundant++;
                return 0;
            }
            _work.RepaintedCells += BitOperations.PopCount(node.Edited & mask);
            node.Edited |= mask;
            node.Words = next;
            if (targetShift == 2)
            {
                long replaced = node.LiveEdits;
                _work.Superseded += replaced;
                node.LiveEdits = 1;
                return 1 - replaced;
            }
            node.LiveEdits++;
            return 1;
        }
        if (kind != CoverageKind.Mixed && node.ChildMask == 0 && node.Seed.Kind == kind)
        {
            _work.Redundant++;
            return 0;
        }
        if (shift == targetShift)
        {
            long replaced = node.LiveEdits;
            _work.Superseded += replaced;
            node = new Node { Seed = new Coverage(kind), LiveEdits = 1 };
            return 1 - replaced;
        }
        int nextShift = shift - 1;
        int key = TreeCoordinates.Key(cell, nextShift, 1);
        byte bit = (byte)(1 << key);
        if ((node.ChildMask & bit) == 0)
        {
            var child = Child(node.Seed, key);
            if (kind != CoverageKind.Mixed && child.Kind == kind)
            {
                _work.Redundant++;
                return 0;
            }
            node.Children[key] = Allocate(child, nextShift);
            node.ChildMask |= bit;
        }
        long delta = Rewrite(node.Children[key], nextShift, cell, targetShift, kind, occupied);
        node.LiveEdits += delta;
        return delta;
    }

    public UniformSnapshot Publish()
    {
        var before = Published;
        var trace = Trace;
        Dictionary<GridPoint, Coverage>? next = null;
        UniformRootDirectory.Edit? partitions = null;
        var partitioned = before.PartitionedRoots;
        int depth = before.Lattice.MaxDepth;
        UniformBatchWork work = _work;
        foreach (var (key, pending) in _roots)
        {
            var old = before.Root(key);
            long start = trace is null ? 0 : Stopwatch.GetTimestamp();
            var resolved = before.Backing == UniformBacking.Slots
                ? Resolve<SlotUniformCursor>(pending, old, depth, before.Layout, false, ref work, trace)
                : Resolve<CompactUniformCursor>(pending, old, depth, before.Layout,
                    before.Backing == UniformBacking.PackedTerminals, ref work, trace);
            if (trace is not null)
                trace.ResolveTicks += Stopwatch.GetTimestamp() - start;
            if (resolved == old)
                continue;

            work.RootsChanged++;
            if (old.Kind == CoverageKind.Empty)
                work.Writes.RootsInserted++;
            if (resolved.Kind == CoverageKind.Empty)
                work.Writes.RootsRetired++;
            if (partitioned is not null)
            {
                (partitions ??= new(partitioned, depth, trace)).Replace(key, old, resolved);
                continue;
            }

            start = trace is null ? 0 : Stopwatch.GetTimestamp();
            if (next is null)
            {
                next = before.CopyRoots();
                if (trace is not null)
                {
                    trace.DirectoryCopyTicks += Stopwatch.GetTimestamp() - start;
                    start = Stopwatch.GetTimestamp();
                }
            }
            if (resolved.Kind == CoverageKind.Empty)
                next.Remove(key);
            else
                next[key] = resolved;
            if (trace is not null)
                trace.RootReplaceTicks += Stopwatch.GetTimestamp() - start;
        }

        if (work.RootsChanged != 0)
        {
            UniformRootDirectory? directory = null;
            work.Writes.RootsChanged = work.RootsChanged;
            if (partitions is not null)
            {
                directory = partitions.Complete(out var directoryWork);
                work.Writes.Directory = directoryWork;
                work.Writes.DirectoryEntriesCopied = directoryWork.EntriesCopied;
            }
            else
                work.Writes.DirectoryEntriesCopied = before.RootCount;

            long start = trace is null ? 0 : Stopwatch.GetTimestamp();
            long revision = checked(before.Revision + 1);
            before = directory is null
                ? new(before.Lattice, before.Layout, next!, revision, work.Writes, before.Backing, before.DirectPoints, trace)
                : new(before.Lattice, before.Layout, directory, revision, work.Writes, before.Backing, before.DirectPoints);
            Volatile.Write(ref _published, before);
            if (trace is not null)
                trace.SnapshotConstructionTicks += Stopwatch.GetTimestamp() - start;
        }
        if (trace is not null)
            trace.DirectoryTicks = trace.DirectoryCopyTicks + trace.RootReplaceTicks + trace.SnapshotConstructionTicks +
                (partitioned is null ? 0 : trace.SnapshotReductionTicks);
        work.StagedNodes = _used;
        work.PeakScratchBytes = ScratchBytes;
        ReleaseScratch();
        work.RetainedScratchBytes = ScratchBytes;
        LastBatch = work;
        _work = default;
        return before;
    }

    private void ReleaseScratch()
    {
        if (!_reuseScratch || _nodes.Length > RetainedNodes)
            _nodes = [];
        else
            Array.Clear(_nodes, 0, _used);
        if (!_reuseScratch || _roots.Capacity > RetainedRoots)
            _roots = EmptyRoots;
        else if (_roots.Count != 0)
            _roots.Clear();
        _used = 0;
    }

    private Coverage Resolve<TCursor>(int index, Coverage original, int shift, UniformLayout layout, bool packed,
        ref UniformBatchWork work, UniformResolveTrace? trace) where TCursor : struct, IUniformCursor<TCursor>
    {
        ref readonly var node = ref _nodes[index];
        if (shift == 2)
            return ResolveTerminal<TCursor>(in node, original, packed: false, ref work, trace);
        if (node.ChildMask == 0)
        {
            if (node.Seed != original)
            {
                work.ChangedFootprints++;
                if (original.Data is not null)
                    work.Writes.Collapses++;
            }
            return node.Seed;
        }

        work.DirtyBranches++;
        int childShift = shift - 1;
        var originalBranch = TCursor.Match(original.Data);
        var sourceBranch = TCursor.Match(node.Seed.Data);
        var basis = new Coverage(sourceBranch.Exists ? sourceBranch.Basis : node.Seed.Kind);
        ChildValues children = default;
        bool packedParent = typeof(TCursor) == typeof(CompactUniformCursor) && packed && childShift == 2;
        Span<UniformWords> words = packedParent ? stackalloc UniformWords[8] : default;
        bool sameCoverage = true;
        for (int key = 0; key < 8; key++)
        {
            var old = originalBranch.Exists ? originalBranch.Child(key) : original;
            bool dirty = (node.ChildMask & (1 << key)) != 0;
            Coverage next;
            if (packedParent && dirty)
            {
                ref readonly var staged = ref _nodes[node.Children[key]];
                next = ResolveTerminal<TCursor>(in staged, old, packed: true, ref work, trace);
                words[key] = staged.Words;
            }
            else
            {
                next = dirty ? Resolve<TCursor>(node.Children[key], old, childShift, layout, packed, ref work, trace)
                    : sourceBranch.Exists ? sourceBranch.Child(key) : basis;
                if (packedParent)
                    words[key] = UniformWords.From(next);
            }
            children[key] = next;
            sameCoverage &= next == old;
            if (next.Data is not null && next == old)
                work.ReusedChildren++;
        }
        if (sameCoverage)
            return original;

        long phaseStart = trace is null ? 0 : Stopwatch.GetTimestamp();
        byte explicitChildren = 0, covered = 0;
        var first = children[0];
        bool uniform = first.Kind != CoverageKind.Mixed;
        for (int key = 0; key < 8; key++)
        {
            var child = children[key];
            uniform &= child == first;
            if (layout == UniformLayout.Split || child != basis)
                explicitChildren |= (byte)(1 << key);
            if (child.Kind != CoverageKind.Empty)
                covered |= (byte)(1 << key);
        }
        if (trace is not null)
            trace.CondenseTicks += Stopwatch.GetTimestamp() - phaseStart;
        if (uniform)
        {
            work.Writes.Collapses++;
            return first;
        }
        if (originalBranch.Exists && layout == UniformLayout.Overlay)
            work.Writes.RedundantOverridesRemoved += BitOperations.PopCount((uint)(originalBranch.Explicit & ~explicitChildren));

        phaseStart = trace is null ? 0 : Stopwatch.GetTimestamp();
        var summary = new CoverageSummary(0, 0, BrickCoordinates.EmptyBounds);
        for (uint bits = covered; bits != 0; bits &= bits - 1)
        {
            int key = BitOperations.TrailingZeroCount(bits);
            var child = children[key];
            var reduction = packedParent && child.Kind == CoverageKind.Mixed
                ? _maskSummaries ? MaskSummary(words[key]) : words[key].Summarize()
                : _maskSummaries && child.Data is UniformTerminal terminal ? MaskSummary(terminal) : child.Summarize(childShift);
            summary = summary.Include(reduction, TreeCoordinates.ChildMin(default, key, childShift));
        }
        work.Summaries++;
        if (trace is not null)
            trace.SummaryTicks += Stopwatch.GetTimestamp() - phaseStart;

        phaseStart = trace is null ? 0 : Stopwatch.GetTimestamp();
        work.Writes.BranchesWritten++;
        work.Writes.SlotsWritten += BitOperations.PopCount(explicitChildren);
        if (!originalBranch.Exists)
            work.Writes.Splits++;
        CoverageData branch;
        if (typeof(TCursor) == typeof(SlotUniformCursor))
        {
            var slots = new Coverage[BitOperations.PopCount(explicitChildren)];
            int slot = 0;
            for (uint bits = explicitChildren; bits != 0; bits &= bits - 1)
                slots[slot++] = children[BitOperations.TrailingZeroCount(bits)];
            branch = new UniformBranch(basis.Kind, explicitChildren, slots, summary, covered);
        }
        else
            branch = CompactUniformBranch.Create(basis.Kind, explicitChildren, covered, children, words, summary, ref work.Writes);
        if (trace is not null)
            trace.ReconstructTicks += Stopwatch.GetTimestamp() - phaseStart;
        return new Coverage(CoverageKind.Mixed, branch);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Coverage ResolveTerminal<TCursor>(in Node node, Coverage original, bool packed,
        ref UniformBatchWork work, UniformResolveTrace? trace) where TCursor : struct, IUniformCursor<TCursor>
    {
        packed &= typeof(TCursor) != typeof(SlotUniformCursor);
        work.DirtyTerminals++;
        var before = original.Kind == CoverageKind.Mixed ? TCursor.ReadTerminal(original) : UniformWords.Uniform(original.Kind);
        if (node.Words == before)
        {
            if (node.Edited != 0)
                work.RestoredTerminals++;
            return original;
        }
        work.ChangedFootprints++;
        long start = trace is null ? 0 : Stopwatch.GetTimestamp();
        // For a packed parent the changed mixed state lives in the resolver's word span until publication.
        var terminal = packed ? new Coverage(node.Words.Kind)
            : UniformBrickGrid.MakeTerminal(node.Words.Occupied, node.Words.Unavailable, ref work.Writes);
        if (packed && terminal.Kind == CoverageKind.Mixed)
            work.Writes.TerminalsWritten++;
        if (trace is not null)
            trace.TerminalTicks += Stopwatch.GetTimestamp() - start;
        if (terminal.Kind != CoverageKind.Mixed && original.Kind == CoverageKind.Mixed)
            work.Writes.Collapses++;
        else if (terminal.Kind == CoverageKind.Mixed && original.Kind != CoverageKind.Mixed)
            work.Writes.Splits++;
        return terminal;
    }

    // The three axes interleave their low and high coordinate bits in the terminal mask.
    // Select the occupied half of each axis, then select its outer plane.
    internal static CoverageSummary MaskSummary(UniformTerminal terminal) => MaskSummary(new UniformWords(terminal.Occupied, terminal.Unavailable));

    private static CoverageSummary MaskSummary(UniformWords terminal)
    {
        ulong bits = terminal.Occupied | terminal.Unavailable;
        var x = Axis(bits, 0xAAAAAAAAAAAAAAAAUL, 0xFF00FF00FF00FF00UL);
        var y = Axis(bits, 0xCCCCCCCCCCCCCCCCUL, 0xFFFF0000FFFF0000UL);
        var z = Axis(bits, 0xF0F0F0F0F0F0F0F0UL, 0xFFFFFFFF00000000UL);
        return new((uint)BitOperations.PopCount(terminal.Occupied), (uint)BitOperations.PopCount(terminal.Unavailable),
            new GridBounds(new(x.Min, y.Min, z.Min), new(x.Max, y.Max, z.Max)));

        static (int Min, int Max) Axis(ulong bits, ulong lowBit, ulong highBit)
        {
            ulong lower = bits & ~highBit, upper = bits & highBit;
            int min = lower != 0 ? 0 : 2;
            int max = upper != 0 ? 2 : 0;
            if (((lower != 0 ? lower : bits) & ~lowBit) == 0)
                min++;
            if (((upper != 0 ? upper : bits) & lowBit) != 0)
                max++;
            return (min, max + 1);
        }
    }
}
