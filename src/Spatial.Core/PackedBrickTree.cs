using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal enum TreeLayout { Octree, Wide64 }

internal readonly record struct TreeNode(ulong Presence, ulong Full, int ChildBase) : ITreeBranch;

internal readonly record struct TreeMemory(
    int Roots, int Nodes, int ResidentBricks, int NonresidentBricks, long OccupiedVoxels,
    long NodeBytes, long TerminalBytes, int Groups = 0, int Pages = 0, int PageBranches = 0, int CompactTerminals = 0, int AvailabilityBytes = 0,
    int OmittedNodes = 0, int CompressedPaths = 0, int PathLogicalLevels = 0);

internal sealed class PackedTreeRoot : ITreeRoot<PackedCursor>
{
    public readonly TreeNode[] Nodes;
    public readonly BrickEntry[] Terminals;
    public GridBounds Bounds { get; }
    public bool Full { get; }
    public TreeMemory Memory { get; }
    public PackedCursor Cursor => new(this);

    private PackedTreeRoot(TreeNode[] nodes, BrickEntry[] terminals, GridBounds bounds, bool full,
        int resident, long occupied)
    {
        Nodes = nodes;
        Terminals = terminals;
        Bounds = bounds;
        Full = full;
        Memory = new TreeMemory(1, nodes.Length, resident, terminals.Length - resident, occupied,
            nodes.LongLength * Unsafe.SizeOf<TreeNode>(), terminals.LongLength * Unsafe.SizeOf<BrickEntry>());
    }

    public static PackedTreeRoot Build(Dictionary<GridPoint, BrickEntry> bricks, int brickDepth, int maxStep)
    {
        var entries = new BuildEntry[bricks.Count];
        var bounds = BrickCoordinates.EmptyBounds;
        int used = 0, resident = 0;
        long occupied = 0;
        long mask = (1L << brickDepth) - 1;
        foreach (var (brick, value) in bricks)
        {
            UInt128 key = MortonKey(brick, mask);
            entries[used++] = new BuildEntry(key, value);
            bounds = BrickCoordinates.Union(bounds, BrickCoordinates.BoundsOf(brick));
            if (!value.Nonresident)
            {
                resident++;
                occupied += value.Block.Count;
            }
        }

        Array.Sort(entries, static (a, b) => a.Key.CompareTo(b.Key));
        var terminals = new BrickEntry[entries.Length];
        for (int i = 0; i < entries.Length; i++)
            terminals[i] = entries[i].Entry;

        if (brickDepth == 0)
            return new PackedTreeRoot([], terminals, bounds, IsFull(terminals[0]), resident, occupied);

        var nodes = new List<TreeNode> { default };
        bool full = BuildNode(entries, nodes, 0, 0, entries.Length, brickDepth, maxStep);
        return new PackedTreeRoot(nodes.ToArray(), terminals, bounds, full, resident, occupied);
    }

    public void CopyBricks(Dictionary<GridPoint, BrickEntry> target, GridPoint min, int brickDepth, int maxStep)
    {
        CopyRegion(target, min, brickDepth, maxStep, 0);
    }

    private void CopyRegion(Dictionary<GridPoint, BrickEntry> target, GridPoint min, int remaining, int maxStep, int index)
    {
        if (remaining == 0)
        {
            target.Add(min, Terminals[index]);
            return;
        }

        var node = Nodes[index];
        int shift = remaining - Math.Min(maxStep, remaining);
        ulong bits = node.Presence;
        int child = node.ChildBase;
        while (bits != 0)
        {
            int key = BitOperations.TrailingZeroCount(bits);
            CopyRegion(target, TreeCoordinates.ChildMin(min, key, shift), shift, maxStep, child++);
            bits &= bits - 1;
        }
    }

    private static bool BuildNode(BuildEntry[] entries, List<TreeNode> nodes, int index,
        int start, int end, int remaining, int maxStep)
    {
        int step = Math.Min(remaining, maxStep);
        int shift = remaining - step;
        int fanout = 1 << (3 * step);
        ulong presence = 0, full = 0;
        int first = shift == 0 ? start : nodes.Count;
        if (shift != 0)
        {
            int count = 0;
            for (int i = start; i < end; i++)
            {
                int key = KeyAt(entries[i].Key, shift, fanout);
                ulong bit = 1UL << key;
                if ((presence & bit) == 0)
                {
                    presence |= bit;
                    count++;
                }
            }

            for (int i = 0; i < count; i++)
                nodes.Add(default);
        }

        int nextChild = first;
        for (int i = start; i < end;)
        {
            int key = KeyAt(entries[i].Key, shift, fanout);
            int next = i + 1;
            while (next < end && KeyAt(entries[next].Key, shift, fanout) == key)
                next++;

            ulong bit = 1UL << key;
            presence |= bit;
            bool childFull = shift == 0
                ? IsFull(entries[i].Entry)
                : BuildNode(entries, nodes, nextChild, i, next, shift, maxStep);
            if (childFull)
                full |= bit;

            nextChild++;
            i = next;
        }

        nodes[index] = new TreeNode(presence, full, first);
        return full == (ulong.MaxValue >> (64 - fanout));
    }

    private static bool IsFull(BrickEntry entry) => entry.Kind == BrickKind.Resident && entry.Block.IsFull;

    private static int KeyAt(UInt128 key, int shift, int fanout) =>
        (int)(key >> (shift * 3) & (uint)(fanout - 1));

    internal static UInt128 MortonKey(GridPoint brick, long mask)
    {
        UInt128 key = 0;
        long x = brick.X & mask, y = brick.Y & mask, z = brick.Z & mask;
        for (int shift = 0; (x | y | z) != 0; shift += 3)
        {
            key |= (UInt128)((x & 1) | ((y & 1) << 1) | ((z & 1) << 2)) << shift;
            x >>= 1;
            y >>= 1;
            z >>= 1;
        }
        return key;
    }

    private readonly record struct BuildEntry(UInt128 Key, BrickEntry Entry);
}

internal static class TreeCoordinates
{
    public static GridPoint RootOf(GridPoint brick, int brickDepth) =>
        new(brick.X >> brickDepth, brick.Y >> brickDepth, brick.Z >> brickDepth);

    public static GridPoint RootMin(GridPoint root, int shift) =>
        new(root.X << shift, root.Y << shift, root.Z << shift);

    public static GridPoint ChildMin(GridPoint min, int index, int shift)
    {
        int x = (index & 1) | ((index >> 2) & 2);
        int y = ((index >> 1) & 1) | ((index >> 3) & 2);
        int z = ((index >> 2) & 1) | ((index >> 4) & 2);
        return new GridPoint(min.X + ((long)x << shift), min.Y + ((long)y << shift), min.Z + ((long)z << shift));
    }

    public static int Key(GridPoint position, int shift, int step)
    {
        int mask = (1 << step) - 1;
        return Morton((int)(position.X >> shift) & mask, (int)(position.Y >> shift) & mask,
            (int)(position.Z >> shift) & mask);
    }

    public static int Morton(int x, int y, int z) =>
        (x & 1) | ((y & 1) << 1) | ((z & 1) << 2) | ((x & 2) << 2) | ((y & 2) << 3) | ((z & 2) << 4);

    public static int ChildIndex(TreeNode node, ulong bit) => node.ChildBase + BitOperations.PopCount(node.Presence & (bit - 1));

    public static GridBounds Box(GridPoint min, long width) =>
        new(min, new GridPoint(min.X + width, min.Y + width, min.Z + width));
}
