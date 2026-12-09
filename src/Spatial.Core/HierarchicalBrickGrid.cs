namespace SpatialLab;

internal readonly record struct TreePublication(int RebuiltRoots, int BricksRebuilt, int NodesBuilt);

/// <summary>Single writer with per-root rebuilds and atomically published compact arrays.</summary>
internal sealed class HierarchicalBrickGrid
{
    private readonly Dictionary<GridPoint, Dictionary<GridPoint, BrickEntry>> _dirty = [];
    private TreeSnapshot _published;

    public HierarchicalBrickGrid(DomainLattice lattice, TreeLayout layout)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(lattice.MaxDepth, 2, nameof(lattice));
        _published = new TreeSnapshot(lattice, layout, [], 0, default);
    }

    public TreeSnapshot Published => Volatile.Read(ref _published);

    public void SetCell(GridPoint cell, bool occupied)
    {
        BrickCoordinates.ValidateCell(cell);
        var brick = BrickCoordinates.OfCell(cell);
        var previous = ReadStaged(brick);
        if (previous.Nonresident)
            throw new InvalidOperationException("Load the brick before editing a nonresident cell.");

        int index = BrickCoordinates.LocalIndex(cell);
        var next = occupied ? previous.Block.WithOccupied(index) : previous.Block.WithoutOccupied(index);
        Stage(brick, BrickEntry.FromBlock(next), previous);
    }

    public void SetBrick(GridPoint brick, SpatialBlock64 block)
    {
        BrickCoordinates.ValidateBrick(brick);
        Stage(brick, BrickEntry.FromBlock(block), ReadStaged(brick));
    }

    public void SetNonresident(GridPoint brick)
    {
        BrickCoordinates.ValidateBrick(brick);
        Stage(brick, new BrickEntry(BrickKind.Nonresident, default), ReadStaged(brick));
    }

    public TreeSnapshot Publish()
    {
        var before = Published;
        if (_dirty.Count == 0)
            return before;

        var roots = before.CopyRoots();
        int bricks = 0, nodes = 0;
        foreach (var (key, changed) in _dirty)
        {
            if (changed.Count == 0)
            {
                roots.Remove(key);
                continue;
            }

            var root = PackedTreeRoot.Build(changed, before.BrickDepth, before.MaxStep);
            roots[key] = root;
            bricks += changed.Count;
            nodes += root.Nodes.Length;
        }

        var after = new TreeSnapshot(before.Lattice, before.Layout, roots, before.Revision + 1,
            new TreePublication(_dirty.Count, bricks, nodes));
        _dirty.Clear();
        Volatile.Write(ref _published, after);
        return after;
    }

    private BrickEntry ReadStaged(GridPoint brick)
    {
        var before = Published;
        var key = TreeCoordinates.RootOf(brick, before.BrickDepth);
        if (_dirty.TryGetValue(key, out var bricks))
            return bricks.GetValueOrDefault(brick);
        return before.FindBrick(brick);
    }

    private void Stage(GridPoint brick, BrickEntry next, BrickEntry previous)
    {
        if (next == previous)
            return;

        var before = Published;
        var key = TreeCoordinates.RootOf(brick, before.BrickDepth);
        if (!_dirty.TryGetValue(key, out var pending))
        {
            pending = [];
            if (before.TryGetRoot(key, out var root))
                root.CopyBricks(pending, TreeCoordinates.RootMin(key, before.BrickDepth), before.BrickDepth, before.MaxStep);
            _dirty.Add(key, pending);
        }

        if (next.Kind == BrickKind.Empty)
            pending.Remove(brick);
        else
            pending[brick] = next;
    }
}
