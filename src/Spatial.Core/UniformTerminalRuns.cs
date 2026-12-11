using System.Numerics;

namespace SpatialLab;

internal readonly record struct UniformWords(ulong Occupied, ulong Unavailable)
{
    public static UniformWords From(Coverage coverage) => coverage.Data is UniformTerminal terminal
        ? new(terminal.Occupied, terminal.Unavailable)
        : coverage.TerminalSlot != 0 ? ((CompactUniformBranch)coverage.Data!).Terminal(coverage.TerminalSlot - 1)
            : Uniform(coverage.Kind);

    public static UniformWords Uniform(CoverageKind kind) => new(kind == CoverageKind.Full ? ulong.MaxValue : 0,
        kind == CoverageKind.Unavailable ? ulong.MaxValue : 0);

    public CoverageKind Kind => Occupied == ulong.MaxValue ? CoverageKind.Full
        : Unavailable == ulong.MaxValue ? CoverageKind.Unavailable
        : (Occupied | Unavailable) == 0 ? CoverageKind.Empty : CoverageKind.Mixed;

    public CoverageSummary Summarize()
    {
        var bounds = BrickCoordinates.EmptyBounds;
        for (ulong bits = Occupied | Unavailable; bits != 0; bits &= bits - 1)
        {
            int slot = BitOperations.TrailingZeroCount(bits);
            var min = TreeCoordinates.ChildMin(default, slot, 0);
            bounds = BrickCoordinates.Union(bounds, TreeCoordinates.Box(min, 1));
        }
        return new CoverageSummary((uint)BitOperations.PopCount(Occupied), (uint)BitOperations.PopCount(Unavailable), bounds);
    }

    public UniformWords Paint(ulong mask, CoverageKind kind) => new(
        (Occupied & ~mask) | (kind == CoverageKind.Full ? mask : 0),
        (Unavailable & ~mask) | (kind == CoverageKind.Unavailable ? mask : 0));

    public PointOccupancy Cell(GridPoint cell)
    {
        ulong bit = UniformTerminal.Mask(cell, 0);
        return (Unavailable & bit) != 0 ? PointOccupancy.Nonresident
            : (Occupied & bit) != 0 ? PointOccupancy.Occupied : PointOccupancy.Empty;
    }
}

// One active terminal, flushed on a terminal switch, coarse assignment or publication.
// All ancestor work still uses the original writer, making this a control for terminal coalescing.
internal sealed class UniformTerminalRuns(DomainLattice lattice, UniformLayout layout)
{
    private readonly UniformBrickGrid _writer = new(lattice, layout);
    private bool _active;
    private GridPoint _tile, _root;
    private UniformWords _original, _words;
    private long _authored, _runs, _writes;

    public UniformSnapshot Published => _writer.Published;
    public (long Authored, long Runs, long Writes) LastBatch { get; private set; }

    public void SetRegion(CellAddress address, CoverageKind kind)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)kind, (uint)CoverageKind.Unavailable);
        var min = lattice.GetFinestBounds(address).Min;
        int shift = lattice.MaxDepth - address.Depth;
        if (shift > 2)
        {
            Flush();
            _writer.SetRegion(address, kind);
        }
        else
        {
            Prepare(min);
            _words = _words.Paint(UniformTerminal.Mask(min, shift), kind);
        }
        _authored++;
    }

    public void SetCell(GridPoint cell, bool occupied)
    {
        BrickCoordinates.ValidateCell(cell);
        if (GetStagedCell(cell) == PointOccupancy.Nonresident)
            throw new InvalidOperationException("Assign authoritative coverage before editing an unavailable cell.");
        Prepare(cell);
        _words = _words.Paint(UniformTerminal.Mask(cell, 0), occupied ? CoverageKind.Full : CoverageKind.Empty);
        _authored++;
    }

    public void SetBrick(GridPoint brick, SpatialBlock64 block)
    {
        BrickCoordinates.ValidateBrick(brick);
        Prepare(BrickCoordinates.MinCell(brick));
        _words = new(block.Mask, 0);
        _authored++;
    }

    public PointOccupancy GetStagedCell(GridPoint cell)
    {
        BrickCoordinates.ValidateCell(cell);
        if (_active && BrickCoordinates.OfCell(cell) == _tile)
            return _words.Cell(cell);
        var root = TreeCoordinates.RootOf(cell, lattice.MaxDepth);
        return UniformSnapshot.Cell(_writer.Staged(root), cell, lattice.MaxDepth);
    }

    private void Prepare(GridPoint cell)
    {
        var tile = BrickCoordinates.OfCell(cell);
        if (_active && _tile == tile)
            return;
        Flush();
        _tile = tile;
        _root = TreeCoordinates.RootOf(cell, lattice.MaxDepth);
        var coverage = _writer.Staged(_root);
        int shift = lattice.MaxDepth;
        while (coverage.Data is UniformBranch branch)
            coverage = branch.Child(TreeCoordinates.Key(cell, --shift, 1));
        _original = _words = UniformWords.From(coverage);
        _active = true;
    }

    private void Flush()
    {
        if (!_active)
            return;
        if (_words != _original)
        {
            _writer.SetTerminal(_root, BrickCoordinates.MinCell(_tile), _words);
            _writes++;
        }
        _runs++;
        _active = false;
    }

    public UniformSnapshot Publish()
    {
        Flush();
        var next = _writer.Publish();
        LastBatch = (_authored, _runs, _writes);
        _authored = _runs = _writes = 0;
        return next;
    }
}
