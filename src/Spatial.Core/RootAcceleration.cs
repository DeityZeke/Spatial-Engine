using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal enum RootAccelerationMode { None, Median, SpatialMidpoint }

internal readonly record struct RootMembershipChange(GridPoint Key, bool Present);

internal readonly record struct RootIndexNode(GridBounds Bounds, int Right, int SplitAxis)
{
    public bool Leaf => Right < 0;
}

// The directory remains authoritative. Each leaf stores just the nominal bounds of a member root.
internal sealed class RootAcceleration
{
    private readonly RootIndexNode[] _nodes;

    private RootAcceleration(RootIndexNode[] nodes, long revision)
    {
        _nodes = nodes;
        Revision = revision;
    }

    public long Revision { get; }
    public ReadOnlySpan<RootIndexNode> Nodes => _nodes;
    public int Roots => (_nodes.Length + 1) / 2;
    public static int DescriptorBytes => Unsafe.SizeOf<RootIndexNode>();
    public long Bytes => (long)_nodes.Length * DescriptorBytes;

    public void Account(SnapshotAccounting accounting) => accounting.RootIndex(_nodes);

    public static RootAcceleration? Update(RootAccelerationMode mode, RootAcceleration? before,
        List<RootMembershipChange>? changes, int shift, long revision, TreePublicationTrace? trace)
    {
        if (changes is null)
            return before;

        long start = trace is null ? 0 : Stopwatch.GetTimestamp();
        long allocated = trace is null ? 0 : GC.GetAllocatedBytesForCurrentThread();
        var keys = new HashSet<GridPoint>(before?.Roots ?? changes.Count);
        if (before is not null)
            foreach (var node in before.Nodes)
                if (node.Leaf)
                    keys.Add(Key(node.Bounds.Min, shift));
        foreach (var change in changes)
        {
            if (change.Present)
                keys.Add(change.Key);
            else
                keys.Remove(change.Key);
        }

        RootAcceleration? result = null;
        if (keys.Count > 0)
        {
            var positions = new GridPoint[keys.Count];
            keys.CopyTo(positions);
            var nodes = new RootIndexNode[checked(2 * keys.Count - 1)];
            Build(positions, nodes, 0, shift, mode);
            result = new RootAcceleration(nodes, revision);
        }

        if (trace is not null)
        {
            trace.RootIndexTicks += Stopwatch.GetTimestamp() - start;
            trace.RootIndexAllocatedBytes += GC.GetAllocatedBytesForCurrentThread() - allocated;
            trace.RootIndexNodesBuilt += result?._nodes.Length ?? 0;
            trace.RootMembershipChanges += changes.Count;
        }
        return result;
    }

    private static void Build(Span<GridPoint> keys, RootIndexNode[] nodes, int index, int shift, RootAccelerationMode mode)
    {
        var min = keys[0];
        var max = min;
        foreach (var key in keys[1..])
        {
            min = new(Math.Min(min.X, key.X), Math.Min(min.Y, key.Y), Math.Min(min.Z, key.Z));
            max = new(Math.Max(max.X, key.X), Math.Max(max.Y, key.Y), Math.Max(max.Z, key.Z));
        }
        var bounds = new GridBounds(TreeCoordinates.RootMin(min, shift), TreeCoordinates.RootMin(new(max.X + 1, max.Y + 1, max.Z + 1), shift));
        if (keys.Length == 1)
        {
            nodes[index] = new(bounds, -1, 0);
            return;
        }

        int axis = Longest(min, max);
        long first = Component(min, axis), last = Component(max, axis);
        long plane = first + (last - first + 1) / 2;
        int split = mode == RootAccelerationMode.Median ? SplitMedian(keys, axis, plane) : Partition(keys, axis, plane);
        int right = index + 2 * split;
        nodes[index] = new(bounds, right, axis);
        Build(keys[..split], nodes, index + 1, shift, mode);
        Build(keys[split..], nodes, right, shift, mode);
    }

    private static int SplitMedian(Span<GridPoint> keys, int axis, long midpoint)
    {
        keys.Sort(AxisOrder[axis]);
        int middle = keys.Length / 2;
        long value = Component(keys[middle], axis);
        int lower = middle, upper = middle + 1;
        while (lower > 0 && Component(keys[lower - 1], axis) == value)
            lower--;
        while (upper < keys.Length && Component(keys[upper], axis) == value)
            upper++;
        int split = lower == 0 || (upper < keys.Length && upper - middle < middle - lower) ? upper : lower;
        // Fall back to a spatial split if a large tie run would make subdivision too deep.
        if (split < keys.Length / 8 || keys.Length - split < keys.Length / 8)
            return Partition(keys, axis, midpoint);
        return split;
    }

    private static int Partition(Span<GridPoint> keys, int axis, long plane)
    {
        int left = 0, right = keys.Length - 1;
        while (left <= right)
        {
            if (Component(keys[left], axis) < plane)
                left++;
            else
            {
                (keys[left], keys[right]) = (keys[right], keys[left]);
                right--;
            }
        }
        return left;
    }

    private static readonly Comparison<GridPoint>[] AxisOrder =
        [static (a, b) => a.X.CompareTo(b.X), static (a, b) => a.Y.CompareTo(b.Y), static (a, b) => a.Z.CompareTo(b.Z)];

    public static GridPoint Key(GridPoint min, int shift) => new(min.X >> shift, min.Y >> shift, min.Z >> shift);
    public static long Component(GridPoint p, int axis) => axis == 0 ? p.X : axis == 1 ? p.Y : p.Z;
    public static double Component(DomainPoint p, int axis) => axis == 0 ? p.X : axis == 1 ? p.Y : p.Z;

    private static int Longest(GridPoint min, GridPoint max)
    {
        long x = max.X - min.X, y = max.Y - min.Y, z = max.Z - min.Z;
        return x >= y && x >= z ? 0 : y >= z ? 1 : 2;
    }
}
