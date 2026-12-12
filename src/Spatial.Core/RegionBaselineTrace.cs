using System.Numerics;

namespace SpatialLab;

// Cold replay of the R1.7H ordinary field reader, used only to attribute repeated backing visits.
internal sealed class RegionBaselineTrace
{
    private readonly HashSet<(object Group, int Rank, bool Terminal)> _seen = [];
    public long RootProbes { get; internal set; }
    public long Branches { get; private set; }
    public long Terminals { get; private set; }
    public long Repeated { get; private set; }
    public int Unique => _seen.Count;

    internal void Visit(object group, int rank, bool terminal)
    {
        if (terminal) Terminals++; else Branches++;
        if (!_seen.Add((group, rank, terminal)))
            Repeated++;
    }
}

internal sealed partial class TreeSnapshot
{
    public void TraceBinEvidence(GridPoint min, int shift, RegionBaselineTrace trace)
    {
        var footprint = TreeCoordinates.Box(min, 1L << shift);
        if (shift != 0 && !BrickCoordinates.Overlaps(Bounds, footprint))
            return;
        trace.RootProbes++;
        var key = TreeCoordinates.RootOf(min, Lattice.MaxDepth);
        if (!TryGetSibling(key, out var root) || (shift != 0 && !BrickCoordinates.Overlaps(root.Bounds, footprint)))
            return;
        var rootMin = TreeCoordinates.RootMin(key, Lattice.MaxDepth);
        Visit(new(root.Group), 0, rootMin, Lattice.MaxDepth, shift != 0 && root.Full);

        void Visit(ParentFieldCursor cursor, int rank, GridPoint point, int remaining, bool full)
        {
            if (full)
                return;
            bool terminal = remaining == 2;
            trace.Visit(cursor.Group, rank, terminal);
            if (terminal)
                return;
            int step = Math.Min(remaining - 2, MaxStep);
            int next = remaining - step;
            var branch = cursor.Branch(rank);
            if (shift <= next)
            {
                int child = TreeCoordinates.Key(min, next, step);
                ulong bit = 1UL << child;
                if ((branch.Presence & bit) != 0)
                    Enter(child, bit);
                return;
            }
            ulong candidates = branch.Presence;
            while (candidates != 0)
            {
                int child = BitOperations.TrailingZeroCount(candidates);
                ulong bit = 1UL << child;
                candidates &= candidates - 1;
                if (BrickCoordinates.Overlaps(footprint, TreeCoordinates.Box(TreeCoordinates.ChildMin(point, child, next), 1L << next)))
                    Enter(child, bit);
            }

            void Enter(int child, ulong bit)
            {
                var storage = cursor.Child(branch, TreeReadStorage.Rank(branch.Presence, bit), out int slot);
                Visit(storage, slot, TreeCoordinates.ChildMin(point, child, next), next, shift != 0 && (branch.Full & bit) != 0);
            }
        }
    }
}
