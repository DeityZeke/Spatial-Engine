using System.Diagnostics;
using System.Numerics;

namespace SpatialLab;

internal struct UniformEditWork
{
    public long BranchesWritten, SlotsWritten, TerminalsWritten, Splits, Collapses, RedundantOverridesRemoved;
    public long MixedReferencesWritten, PackedTerminalsWritten, CompactPayloadBytes;
    public int RootsChanged, DirectoryEntriesCopied, RootsInserted, RootsRetired;
    public RootDirectoryWork Directory;
}

/// <summary>Single-writer experimental occupancy tree. Staged updates replace immutable paths.</summary>
internal sealed class UniformBrickGrid
{
    private readonly Dictionary<GridPoint, Coverage> _pending = [];
    private UniformSnapshot _published;
    private UniformEditWork _work;

    public UniformBrickGrid(DomainLattice lattice, UniformLayout layout)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(lattice.MaxDepth, 2, nameof(lattice));
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)layout, (uint)UniformLayout.Overlay);
        _published = new UniformSnapshot(lattice, layout, new Dictionary<GridPoint, Coverage>(), 0, default);
    }

    public UniformSnapshot Published => Volatile.Read(ref _published);

    public void SetRegion(CellAddress address, CoverageKind kind)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)kind, (uint)CoverageKind.Unavailable);
        var bounds = Published.Lattice.GetFinestBounds(address);
        Change(address.Root, bounds.Min, Published.Lattice.MaxDepth - address.Depth, new Coverage(kind));
    }

    public void SetBrick(GridPoint brick, SpatialBlock64 block)
    {
        BrickCoordinates.ValidateBrick(brick);
        var min = BrickCoordinates.MinCell(brick);
        var key = TreeCoordinates.RootOf(min, Published.Lattice.MaxDepth);
        var terminal = MakeTerminal(block.Mask, 0, ref _work);
        Change(key, min, 2, terminal);
    }

    public void SetCell(GridPoint cell, bool occupied)
    {
        var address = Published.Lattice.ResolveFinest(cell, Published.Lattice.MaxDepth);
        if (UniformSnapshot.Cell(Staged(address.Root), cell, Published.Lattice.MaxDepth) == PointOccupancy.Nonresident)
            throw new InvalidOperationException("Assign authoritative coverage before editing an unavailable cell.");
        Change(address.Root, cell, 0, new Coverage(occupied ? CoverageKind.Full : CoverageKind.Empty));
    }

    internal Coverage Staged(GridPoint key) => _pending.TryGetValue(key, out var pending) ? pending : Published.Root(key);

    internal void SetTerminal(GridPoint root, GridPoint min, UniformWords words) =>
        Change(root, min, 2, MakeTerminal(words.Occupied, words.Unavailable, ref _work));

    private void Change(GridPoint key, GridPoint cell, int targetShift, Coverage replacement)
    {
        var before = Published;
        var previous = Staged(key);
        var updated = Update(previous, cell, before.Lattice.MaxDepth, targetShift, replacement, before.Layout, ref _work);
        if (updated == before.Root(key))
            _pending.Remove(key);
        else if (updated != previous)
            _pending[key] = updated;
    }

    public UniformSnapshot Publish()
    {
        var before = Published;
        if (_pending.Count == 0)
        {
            _work = default;
            return before;
        }

        var next = before.CopyRoots();
        foreach (var (key, root) in _pending)
            if (root.Kind == CoverageKind.Empty)
                next.Remove(key);
            else
                next[key] = root;
        var work = _work;
        work.RootsChanged = _pending.Count;
        work.DirectoryEntriesCopied = before.RootCount;
        var published = new UniformSnapshot(before.Lattice, before.Layout, next, checked(before.Revision + 1), work);
        Volatile.Write(ref _published, published);
        _pending.Clear();
        _work = default;
        return published;
    }

    private static Coverage Update(Coverage before, GridPoint cell, int shift, int targetShift, Coverage replacement,
        UniformLayout layout, ref UniformEditWork work)
    {
        if (shift == targetShift)
        {
            if (before.Data is UniformTerminal old && replacement.Data is UniformTerminal next
                && old.Occupied == next.Occupied && old.Unavailable == next.Unavailable)
                return before;
            return replacement;
        }
        if (before == replacement)
            return before;
        if (shift == 2)
        {
            ulong region = UniformTerminal.Mask(cell, targetShift);
            var (solid, unavailable) = before.Data is UniformTerminal terminal ? (terminal.Occupied, terminal.Unavailable)
                : (before.Kind == CoverageKind.Full ? ulong.MaxValue : 0UL, before.Kind == CoverageKind.Unavailable ? ulong.MaxValue : 0UL);
            ulong nextSolid = (solid & ~region) | (replacement.Kind == CoverageKind.Full ? region : 0);
            ulong nextUnavailable = (unavailable & ~region) | (replacement.Kind == CoverageKind.Unavailable ? region : 0);
            if (nextSolid == solid && nextUnavailable == unavailable)
                return before;
            var updated = MakeTerminal(nextSolid, nextUnavailable, ref work);
            if (before.Data is null)
                work.Splits++;
            else if (updated.Data is null)
                work.Collapses++;
            return updated;
        }

        int childShift = shift - 1;
        int edited = TreeCoordinates.Key(cell, childShift, 1);
        var branch = before.Data as UniformBranch;
        var basis = branch?.Basis ?? before.Kind;
        var initial = new Coverage(basis);
        var beforeChild = branch?.Child(edited) ?? initial;
        var changed = Update(beforeChild, cell, childShift, targetShift, replacement, layout, ref work);
        if (changed == beforeChild)
            return before;
        if (branch is not null && layout == UniformLayout.Overlay && branch.IsExplicit(edited) && changed == initial)
            work.RedundantOverridesRemoved++;

        byte explicitChildren = 0, covered = 0;
        var summary = new CoverageSummary(0, 0, BrickCoordinates.EmptyBounds);
        bool uniform = changed.Kind != CoverageKind.Mixed;
        for (int key = 0; key < 8; key++)
        {
            var child = key == edited ? changed : branch?.Child(key) ?? initial;
            uniform &= child == changed;
            if (layout == UniformLayout.Split || child != initial)
                explicitChildren |= (byte)(1 << key);
            if (child.Kind != CoverageKind.Empty)
            {
                covered |= (byte)(1 << key);
                summary = summary.Include(child.Summarize(childShift), TreeCoordinates.ChildMin(default, key, childShift));
            }
        }
        if (uniform)
        {
            work.Collapses++;
            return changed;
        }

        var children = new Coverage[BitOperations.PopCount(explicitChildren)];
        int nextSlot = 0;
        for (uint bits = explicitChildren; bits != 0; bits &= bits - 1)
        {
            int key = BitOperations.TrailingZeroCount(bits);
            children[nextSlot++] = key == edited ? changed : branch?.Child(key) ?? initial;
        }
        work.BranchesWritten++;
        work.SlotsWritten += children.Length;
        if (branch is null)
            work.Splits++;
        return new Coverage(CoverageKind.Mixed, new UniformBranch(basis, explicitChildren, children, summary, covered));
    }

    internal static Coverage MakeTerminal(ulong occupied, ulong unavailable, ref UniformEditWork work)
    {
        if (occupied == ulong.MaxValue)
            return new Coverage(CoverageKind.Full);
        if (unavailable == ulong.MaxValue)
            return new Coverage(CoverageKind.Unavailable);
        if ((occupied | unavailable) == 0)
            return default;
        work.TerminalsWritten++;
        return new Coverage(CoverageKind.Mixed, new UniformTerminal(occupied, unavailable));
    }
}

internal sealed partial class UniformSnapshot
{
    private readonly Dictionary<GridPoint, Coverage>? _roots;
    internal UniformRootDirectory? PartitionedRoots { get; }

    internal UniformSnapshot(DomainLattice lattice, UniformLayout layout, Dictionary<GridPoint, Coverage> roots, long revision,
        UniformEditWork work, UniformBacking backing = UniformBacking.Slots, bool directPoints = false, UniformResolveTrace? trace = null)
    {
        _roots = roots;
        Lattice = lattice;
        Layout = layout;
        Backing = backing;
        DirectPoints = directPoints;
        Revision = revision;
        Publication = work;
        long reductionStart = trace is null ? 0 : Stopwatch.GetTimestamp();
        var bounds = BrickCoordinates.EmptyBounds;
        BigInteger occupied = 0, unavailable = 0;
        foreach (var (key, root) in roots)
        {
            var summary = root.Summarize(lattice.MaxDepth);
            occupied += (BigInteger)summary.Occupied;
            unavailable += (BigInteger)summary.Unavailable;
            bounds = BrickCoordinates.Union(bounds, CoverageSummary.Translate(summary.Bounds, TreeCoordinates.RootMin(key, lattice.MaxDepth)));
        }
        if (trace is not null)
        {
            trace.SnapshotReductionTicks += Stopwatch.GetTimestamp() - reductionStart;
            trace.DirectoryRootsInspected += roots.Count;
        }
        Bounds = bounds;
        OccupiedCells = occupied;
        UnavailableCells = unavailable;
        RepresentedCells = (BigInteger)Coverage.Volume(lattice.MaxDepth) * roots.Count;
    }

    internal UniformSnapshot(DomainLattice lattice, UniformLayout layout, UniformRootDirectory roots, long revision,
        UniformEditWork work, UniformBacking backing, bool directPoints)
    {
        PartitionedRoots = roots;
        Lattice = lattice;
        Layout = layout;
        Backing = backing;
        DirectPoints = directPoints;
        Revision = revision;
        Publication = work;
        var summary = roots.Summary;
        Bounds = summary.Bounds;
        OccupiedCells = (BigInteger)summary.Occupied;
        UnavailableCells = (BigInteger)summary.Unavailable;
        RepresentedCells = (BigInteger)checked(Coverage.Volume(lattice.MaxDepth) * (uint)summary.Count);
    }

    public DomainLattice Lattice { get; }
    public UniformLayout Layout { get; }
    public UniformBacking Backing { get; }
    public bool DirectPoints { get; }
    public long Revision { get; }
    public UniformEditWork Publication { get; }
    public GridBounds Bounds { get; }
    public BigInteger OccupiedCells { get; }
    public BigInteger UnavailableCells { get; }
    public BigInteger RepresentedCells { get; }
    public int RootCount => _roots?.Count ?? PartitionedRoots!.Summary.Count;
    public RootDirectoryMode DirectoryMode => PartitionedRoots?.Mode ?? RootDirectoryMode.Flat;
    internal int FlatCapacity => _roots?.Capacity ?? 0;
    internal Coverage Root(GridPoint key) => _roots is { } flat ? flat.GetValueOrDefault(key)
        : PartitionedRoots!.TryGet(key, out var value) ? value : default;
    internal bool TryGetRoot(GridPoint key, out Coverage value) => _roots is { } flat ? flat.TryGetValue(key, out value)
        : PartitionedRoots!.TryGet(key, out value);
    internal UniformRootDirectory.Enumerator RootEntries() => _roots is { } flat ? new(flat) : new(PartitionedRoots!);
    internal Dictionary<GridPoint, Coverage> CopyRoots() => new(_roots!);
    public void Account(UniformAccounting accounting)
    {
        if (_roots is { } flat)
            accounting.Account(flat, Layout);
        else
            PartitionedRoots!.Account(accounting, Layout);
    }

    public PointOccupancy GetCell(GridPoint cell)
    {
        BrickCoordinates.ValidateCell(cell);
        int shift = Lattice.MaxDepth;
        return ReadCell(Root(TreeCoordinates.RootOf(cell, shift)), cell, shift);
    }

    internal PointOccupancy ReadCell(Coverage node, GridPoint cell, int shift) => Backing == UniformBacking.Slots
        ? Cell(node, cell, shift) : DirectPoints ? DirectCompactCell(node, cell, shift) : CompactCell(node, cell, shift);

    private static PointOccupancy DirectCompactCell(Coverage node, GridPoint cell, int shift)
    {
        if (node.Kind != CoverageKind.Mixed)
            return UniformCell(node.Kind);
        if (shift == 2)
            return CompactUniformCursor.ReadTerminal(node).Cell(cell);

        var branch = (CompactUniformBranch)node.Data!;
        while (true)
        {
            int key = TreeCoordinates.Key(cell, --shift, 1);
            var kind = branch.State(key);
            if (kind != CoverageKind.Mixed)
                return UniformCell(kind);
            if (shift == 2)
                return branch.PointWords(key).Cell(cell);
            branch = branch.PointBranch(key);
        }
    }

    private static PointOccupancy CompactCell(Coverage node, GridPoint cell, int shift)
    {
        while (shift > 2 && node.Kind == CoverageKind.Mixed)
            node = CompactUniformCursor.Open(node.Data!).Child(TreeCoordinates.Key(cell, --shift, 1));
        return node.Kind == CoverageKind.Mixed ? CompactUniformCursor.ReadTerminal(node).Cell(cell) : UniformCell(node.Kind);
    }

    private static PointOccupancy UniformCell(CoverageKind kind) => kind == CoverageKind.Full ? PointOccupancy.Occupied
        : kind == CoverageKind.Unavailable ? PointOccupancy.Nonresident : PointOccupancy.Empty;

    internal static PointOccupancy Cell(Coverage node, GridPoint cell, int shift)
    {
        while (node.Data is UniformBranch branch)
            node = branch.Child(TreeCoordinates.Key(cell, --shift, 1));
        if (node.Data is UniformTerminal terminal)
        {
            ulong bit = UniformTerminal.Mask(cell, 0);
            return (terminal.Unavailable & bit) != 0 ? PointOccupancy.Nonresident : (terminal.Occupied & bit) != 0
                ? PointOccupancy.Occupied : PointOccupancy.Empty;
        }
        return node.Kind == CoverageKind.Full ? PointOccupancy.Occupied : node.Kind == CoverageKind.Unavailable
            ? PointOccupancy.Nonresident : PointOccupancy.Empty;
    }
}
